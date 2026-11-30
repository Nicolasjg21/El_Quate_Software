using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;
using ElQuateDePatty.Context;
using ElQuateDePatty.Models;
using ElQuateDePatty.Repositories.Interfaces;
using ElQuateDePatty.Services;
using Microsoft.EntityFrameworkCore;

namespace ElQuateDePatty.Repositories
{
    public class CombosRepository : ICombosRepository
    {
        private const string cuentaAbierta = "Abierta";
        private const string mesaLibre = "Libre";
        private const string mesaOcupada = "Ocupada";
        private const string mesaCerrando = "Cerrando";
        private const string mesaInactiva = "Inactiva";

        private static readonly JsonSerializerOptions opcionesAuditoria = new()
        {
            Encoder = JavaScriptEncoder.Create(UnicodeRanges.All)
        };

        private readonly ElQuateDePattyContext context;

        public CombosRepository(ElQuateDePattyContext context)
        {
            this.context = context;
        }

        public async Task<List<Combos>> Listar(bool soloActivos)
        {
            var consulta = context.combos
                .AsNoTracking()
                .Include(c => c.grupos)
                    .ThenInclude(g => g.opciones)
                        .ThenInclude(o => o.producto)
                .AsQueryable();

            if (soloActivos)
                consulta = consulta.Where(c => c.estado);

            return await consulta.OrderBy(c => c.nombreCombo).ToListAsync();
        }

        public async Task<Combos?> Obtener(int idCombo)
        {
            return await context.combos
                .Include(c => c.grupos)
                    .ThenInclude(g => g.opciones)
                        .ThenInclude(o => o.producto)
                .FirstOrDefaultAsync(c => c.idCombo == idCombo);
        }

        public async Task<Dictionary<int, decimal>> PreciosProductosActivos(IEnumerable<int> idsProducto)
        {
            var ids = idsProducto.Distinct().ToList();
            return await context.productos
                .AsNoTracking()
                .Where(p => ids.Contains(p.idProducto) && p.estado)
                .ToDictionaryAsync(p => p.idProducto, p => p.precioVenta);
        }

        public async Task<bool> NombreEnUso(string nombreCombo, int exceptoIdCombo)
        {
            var nombre = nombreCombo.Trim().ToLower();
            return await context.combos.AnyAsync(c => c.idCombo != exceptoIdCombo && c.nombreCombo.ToLower() == nombre);
        }

        public async Task<bool> CrearConAuditoria(Combos combo, Auditorias auditoria)
        {
            context.combos.Add(combo);
            context.auditorias.Add(auditoria);
            return await context.SaveChangesAsync() > 0;
        }

        public async Task<bool> ActualizarConAuditoria(Combos combo, Auditorias auditoria)
        {
            // Solo el combo: Update() marcaría también sus grupos, opciones y productos como modificados.
            var entrada = context.Entry(combo);
            if (entrada.State == EntityState.Detached)
                entrada.State = EntityState.Modified;

            context.auditorias.Add(auditoria);
            return await context.SaveChangesAsync() > 0;
        }

        public async Task<bool> ReemplazarComposicionConAuditoria(Combos combo, List<ComboGrupos> nuevosGrupos, Auditorias auditoria)
        {
            var estrategia = context.Database.CreateExecutionStrategy();

            return await estrategia.ExecuteAsync<bool>(async () =>
            {
                var relacional = context.Database.IsRelational();
                await using var transaccion = relacional ? await context.Database.BeginTransactionAsync() : null;

                // Primero se borran los grupos actuales (el índice único nombre-por-combo no permite
                // insertar uno con el mismo nombre antes de borrar el anterior).
                var actuales = combo.grupos.ToList();
                context.comboOpciones.RemoveRange(actuales.SelectMany(g => g.opciones).ToList());
                context.comboGrupos.RemoveRange(actuales);

                var entrada = context.Entry(combo);
                if (entrada.State == EntityState.Detached)
                    entrada.State = EntityState.Modified;

                await context.SaveChangesAsync();

                foreach (var g in nuevosGrupos)
                {
                    g.idGrupo = 0;
                    g.idCombo = combo.idCombo;
                    foreach (var o in g.opciones)
                        o.idGrupo = 0;
                    context.comboGrupos.Add(g);
                }

                context.auditorias.Add(auditoria);
                await context.SaveChangesAsync();

                if (transaccion != null)
                    await transaccion.CommitAsync();

                return true;
            });
        }

        public async Task<List<PedidoCombos>> VendidosPorCuenta(int idCuenta)
        {
            return await context.pedidoCombos
                .AsNoTracking()
                .Where(pc => pc.pedido.idCuenta == idCuenta)
                .OrderBy(pc => pc.idPedidoCombo)
                .ToListAsync();
        }

        public async Task<ResultadoVentaCombo> AgregarCombo(int idPedido, int idCombo, IReadOnlyList<EleccionGrupo> elecciones, int idUsuario)
        {
            var estrategia = context.Database.CreateExecutionStrategy();

            return await estrategia.ExecuteAsync<ResultadoVentaCombo>(async () =>
            {
                // Si la estrategia de reintentos repite la operación, se parte de cero.
                context.ChangeTracker.Clear();

                var relacional = context.Database.IsRelational();
                await using var transaccion = relacional ? await context.Database.BeginTransactionAsync() : null;

                var pedido = await context.pedidos
                    .Include(p => p.cuenta)
                        .ThenInclude(c => c.mesa)
                    .FirstOrDefaultAsync(p => p.idPedido == idPedido);

                if (pedido == null)
                    return Falla(EstadoVentaCombo.PedidoNoExiste, "El pedido de la mesa no existe.");

                var cuenta = pedido.cuenta;
                var mesa = cuenta.mesa;

                if (!Es(cuenta.estado, cuentaAbierta))
                    return Falla(EstadoVentaCombo.CuentaNoAbierta, "La cuenta de la mesa no está abierta.");
                if (mesa != null && Es(mesa.estado, mesaCerrando))
                    return Falla(EstadoVentaCombo.CuentaNoAbierta, "La cuenta está cerrada para cobro. Reábrala para agregar productos.");

                var combo = await context.combos
                    .AsNoTracking()
                    .Include(c => c.grupos)
                        .ThenInclude(g => g.opciones)
                            .ThenInclude(o => o.producto)
                    .FirstOrDefaultAsync(c => c.idCombo == idCombo);

                if (combo == null || !combo.estado)
                    return Falla(EstadoVentaCombo.ComboNoDisponible, "El combo no existe o está desactivado.");

                var (error, elegidos) = ReglasCombo.ValidarEleccion(combo, elecciones);
                if (error != null)
                    return Falla(EstadoVentaCombo.EleccionInvalida, error);

                var productos = combo.grupos
                    .SelectMany(g => g.opciones)
                    .Select(o => o.producto)
                    .GroupBy(p => p.idProducto)
                    .ToDictionary(g => g.Key, g => g.First());

                var inactivo = elegidos.FirstOrDefault(e => !productos[e.idProducto].estado);
                if (inactivo != null)
                    return Falla(EstadoVentaCombo.ComboNoDisponible,
                        $"El producto {productos[inactivo.idProducto].nombreProducto} está inactivo.");

                var ahora = DateTime.Now;
                var numeroMesa = mesa?.numeroMesa ?? 0;
                var stock = new Dictionary<int, int>();

                // Bloqueos en orden ascendente de producto: dos ventas simultáneas no se cruzan.
                foreach (var item in elegidos.OrderBy(e => e.idProducto))
                {
                    var (anterior, promedio) = await ReservarYLeerStock(item.idProducto, relacional);

                    if (anterior < item.cantidad)
                        return Falla(EstadoVentaCombo.SinStock,
                            $"No hay stock suficiente de {productos[item.idProducto].nombreProducto}: quedan {anterior} y el combo necesita {item.cantidad}.");

                    var (costoUnitario, costoPromedio) = CostoPromedio.Calcular(anterior, promedio, "SALIDA", item.cantidad, null);

                    context.kardex.Add(new Kardex
                    {
                        idProducto = item.idProducto,
                        tipoMovimiento = "SALIDA",
                        cantidad = item.cantidad,
                        stockAnterior = anterior,
                        stockNuevo = anterior - item.cantidad,
                        fecha = ahora,
                        idUsuario = idUsuario,
                        motivo = $"Venta combo {combo.nombreCombo} · Mesa {numeroMesa}",
                        costoUnitario = costoUnitario,
                        costoPromedio = costoPromedio
                    });

                    stock[item.idProducto] = anterior - item.cantidad;
                }

                var pedidoCombo = new PedidoCombos
                {
                    idPedido = pedido.idPedido,
                    idCombo = combo.idCombo,
                    nombreCombo = combo.nombreCombo,
                    precioCombo = combo.precioVenta,
                    fecha = ahora
                };
                context.pedidoCombos.Add(pedidoCombo);

                var componentes = elegidos
                    .Select(e => new ComponenteCombo(e.idProducto, e.cantidad, productos[e.idProducto].precioVenta))
                    .ToList();

                var lineas = RepartoCombo.Repartir(combo.precioVenta, componentes)
                    .Select(l => new DetallePedidos
                    {
                        idPedido = pedido.idPedido,
                        idProducto = l.idProducto,
                        cantidad = l.cantidad,
                        precioUnitario = l.precioUnitario,
                        pedidoCombo = pedidoCombo
                    })
                    .ToList();
                context.detallePedidos.AddRange(lineas);

                var estadoMesaAnterior = mesa?.estado;
                var ocuparMesa = mesa != null && Es(mesa.estado, mesaLibre);
                if (ocuparMesa)
                    mesa!.estado = mesaOcupada;

                await context.SaveChangesAsync();

                var totalCuenta = await TotalCuenta(cuenta.idCuenta);
                cuenta.total = totalCuenta;

                context.auditorias.Add(Auditoria("PedidoCombos", "INSERT", idUsuario, ahora, null, new
                {
                    pedidoCombo.idPedidoCombo,
                    cuenta.idCuenta,
                    numeroMesa,
                    pedidoCombo.nombreCombo,
                    pedidoCombo.precioCombo,
                    componentes = lineas.Select(l => new { l.idProducto, l.cantidad, l.precioUnitario })
                }));

                if (ocuparMesa)
                    context.auditorias.Add(Auditoria("Mesas", "UPDATE", idUsuario, ahora,
                        new { numeroMesa, estado = estadoMesaAnterior },
                        new { numeroMesa, estado = mesaOcupada }));

                await context.SaveChangesAsync();

                if (transaccion != null)
                    await transaccion.CommitAsync();

                return new ResultadoVentaCombo(EstadoVentaCombo.Hecho, null, pedidoCombo, lineas, stock, totalCuenta);
            });
        }

        public async Task<ResultadoVentaCombo> QuitarCombo(int idPedidoCombo, int idUsuario)
        {
            var estrategia = context.Database.CreateExecutionStrategy();

            return await estrategia.ExecuteAsync<ResultadoVentaCombo>(async () =>
            {
                context.ChangeTracker.Clear();

                var relacional = context.Database.IsRelational();
                await using var transaccion = relacional ? await context.Database.BeginTransactionAsync() : null;

                var pedidoCombo = await context.pedidoCombos
                    .Include(pc => pc.lineas)
                    .Include(pc => pc.pedido)
                        .ThenInclude(p => p.cuenta)
                            .ThenInclude(c => c.mesa)
                    .FirstOrDefaultAsync(pc => pc.idPedidoCombo == idPedidoCombo);

                if (pedidoCombo == null)
                    return Falla(EstadoVentaCombo.ComboVendidoNoExiste, "El combo ya no está en la cuenta.");

                var cuenta = pedidoCombo.pedido.cuenta;
                var mesa = cuenta.mesa;

                if (!Es(cuenta.estado, cuentaAbierta))
                    return Falla(EstadoVentaCombo.CuentaNoAbierta, "La cuenta de la mesa no está abierta.");
                if (mesa != null && Es(mesa.estado, mesaCerrando))
                    return Falla(EstadoVentaCombo.CuentaNoAbierta, "La cuenta está cerrada para cobro. Reábrala para quitar productos.");

                var ahora = DateTime.Now;
                var numeroMesa = mesa?.numeroMesa ?? 0;
                var stock = new Dictionary<int, int>();

                var devoluciones = pedidoCombo.lineas
                    .GroupBy(l => l.idProducto)
                    .Select(g => new { idProducto = g.Key, cantidad = g.Sum(l => l.cantidad) })
                    .OrderBy(d => d.idProducto)
                    .ToList();

                foreach (var d in devoluciones)
                {
                    var (anterior, promedio) = await ReservarYLeerStock(d.idProducto, relacional);

                    // Una devolución entra al costo promedio vigente y no lo cambia.
                    var (costoUnitario, costoPromedio) = CostoPromedio.Calcular(anterior, promedio, "ENTRADA", d.cantidad, null);

                    context.kardex.Add(new Kardex
                    {
                        idProducto = d.idProducto,
                        tipoMovimiento = "ENTRADA",
                        cantidad = d.cantidad,
                        stockAnterior = anterior,
                        stockNuevo = anterior + d.cantidad,
                        fecha = ahora,
                        idUsuario = idUsuario,
                        motivo = $"Devolución combo {pedidoCombo.nombreCombo} · Mesa {numeroMesa}",
                        costoUnitario = costoUnitario,
                        costoPromedio = costoPromedio
                    });

                    stock[d.idProducto] = anterior + d.cantidad;
                }

                var antes = new
                {
                    pedidoCombo.idPedidoCombo,
                    cuenta.idCuenta,
                    numeroMesa,
                    pedidoCombo.nombreCombo,
                    pedidoCombo.precioCombo,
                    componentes = pedidoCombo.lineas.Select(l => new { l.idProducto, l.cantidad, l.precioUnitario }).ToList()
                };

                context.detallePedidos.RemoveRange(pedidoCombo.lineas);
                context.pedidoCombos.Remove(pedidoCombo);
                await context.SaveChangesAsync();

                var totalCuenta = await TotalCuenta(cuenta.idCuenta);
                cuenta.total = totalCuenta;

                // Igual que con los productos sueltos: una mesa que se queda sin productos vuelve a Libre.
                var quedanLineas = await context.detallePedidos.AnyAsync(l => l.pedido.idCuenta == cuenta.idCuenta);
                var estadoMesaAnterior = mesa?.estado;
                var liberarMesa = !quedanLineas && mesa != null && !Es(mesa.estado, mesaLibre) && !Es(mesa.estado, mesaInactiva);
                if (liberarMesa)
                    mesa!.estado = mesaLibre;

                context.auditorias.Add(Auditoria("PedidoCombos", "DELETE", idUsuario, ahora, antes, null));

                if (liberarMesa)
                    context.auditorias.Add(Auditoria("Mesas", "UPDATE", idUsuario, ahora,
                        new { numeroMesa, estado = estadoMesaAnterior },
                        new { numeroMesa, estado = mesaLibre }));

                await context.SaveChangesAsync();

                if (transaccion != null)
                    await transaccion.CommitAsync();

                return new ResultadoVentaCombo(EstadoVentaCombo.Hecho, null, null, null, stock, totalCuenta);
            });
        }

        /// <summary>
        /// Reserva el stock del producto hasta el final de la transacción (el mismo recurso que usa
        /// KardexRepository, así que una venta suelta y un combo del mismo producto se atienden por turnos)
        /// y devuelve el stock y el costo promedio vigentes (último movimiento).
        /// </summary>
        private async Task<(int stock, decimal promedio)> ReservarYLeerStock(int idProducto, bool relacional)
        {
            if (relacional)
            {
                var recurso = "stock-producto-" + idProducto;
                await context.Database.ExecuteSqlInterpolatedAsync($@"
                    DECLARE @resultado int;
                    EXEC @resultado = sp_getapplock
                        @Resource = {recurso}, @LockMode = 'Exclusive',
                        @LockOwner = 'Transaction', @LockTimeout = 10000;
                    IF @resultado < 0
                        THROW 50001, 'No fue posible reservar el stock del producto. Intente de nuevo.', 1;");
            }

            var ultimo = await context.kardex
                .AsNoTracking()
                .Where(k => k.idProducto == idProducto)
                .OrderByDescending(k => k.fecha)
                .ThenByDescending(k => k.idMovimiento)
                .Select(k => new { k.stockNuevo, k.costoPromedio })
                .FirstOrDefaultAsync();

            return (ultimo?.stockNuevo ?? 0, ultimo?.costoPromedio ?? 0m);
        }

        /// <summary>Total de la cuenta: suma de todas sus líneas (sueltas y de combos).</summary>
        private async Task<decimal> TotalCuenta(int idCuenta)
        {
            return await context.detallePedidos
                .Where(l => l.pedido.idCuenta == idCuenta)
                .SumAsync(l => l.cantidad * l.precioUnitario);
        }

        /// <summary>
        /// Resultado sin cambios: descarta lo que se alcanzó a preparar (por ejemplo, movimientos de Kardex
        /// de otros componentes) para que nada quede pendiente en el contexto. En SQL Server, además, la
        /// transacción sin confirmar se deshace al salir.
        /// </summary>
        private ResultadoVentaCombo Falla(EstadoVentaCombo estado, string mensaje)
        {
            context.ChangeTracker.Clear();
            return new ResultadoVentaCombo(estado, mensaje);
        }

        private static bool Es(string? valor, string esperado) =>
            string.Equals(valor?.Trim(), esperado, StringComparison.OrdinalIgnoreCase);

        private static Auditorias Auditoria(string tabla, string accion, int idUsuario, DateTime fecha, object? antes, object? despues)
        {
            return new Auditorias
            {
                tabla = tabla,
                accion = accion,
                idUsuario = idUsuario,
                fecha = fecha,
                datosAnteriores = antes == null ? null : JsonSerializer.Serialize(antes, opcionesAuditoria),
                datosNuevos = despues == null ? null : JsonSerializer.Serialize(despues, opcionesAuditoria)
            };
        }
    }
}

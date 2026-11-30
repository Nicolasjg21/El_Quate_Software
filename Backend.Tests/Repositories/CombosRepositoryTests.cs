using Backend.Tests.Ayudas;
using ElQuateDePatty.Context;
using ElQuateDePatty.Models;
using ElQuateDePatty.Repositories;
using ElQuateDePatty.Services;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Backend.Tests.Repositories;

/// <summary>
/// Venta y devolución de combos (CombosRepository) contra el "bar de prueba" (ver EscenarioBar), con:
/// <list type="bullet">
/// <item>Combo 1 "Cubetazo 3 Águila" ($13.000): 3 × Águila (producto 1, $5.000, stock 16).</item>
/// <item>Combo 2 "Cervezas + Aguardiente" ($68.000): 2 cervezas a elegir entre Águila y Club (se pueden
/// mezclar) + 1 Aguardiente (producto 2, $60.000, stock 2). Club (producto 3, $6.000) recibe 10 unidades.</item>
/// <item>Combo 3 "Combo inactivo" (desactivado).</item>
/// <item>Mesa 4 libre con la cuenta 4 abierta y el pedido 4 vacío.</item>
/// </list>
/// La cuenta 1 (mesa 1, pedido 1) ya tiene 2 Águila sueltas ($10.000). La cuenta 2 está cerrada.
/// La base en memoria no tiene transacciones: el bloqueo por producto se verifica en SQL Server.
/// </summary>
public class CombosRepositoryTests
{
    private const int mesero = 2;

    private static ElQuateDePattyContext Escenario()
    {
        var ctx = EscenarioBar.Crear();

        ctx.kardex.Add(new Kardex
        {
            idMovimiento = 5, idProducto = 3, tipoMovimiento = "ENTRADA", cantidad = 10, stockAnterior = 0, stockNuevo = 10,
            fecha = EscenarioBar.Dia5, idUsuario = 1, motivo = "Compra", costoUnitario = 4000m, costoPromedio = 4000m
        });

        ctx.combos.AddRange(
            new Combos
            {
                idCombo = 1, nombreCombo = "Cubetazo 3 Águila", precioVenta = 13000m, estado = true,
                grupos = new List<ComboGrupos>
                {
                    new() { idGrupo = 1, nombreGrupo = "Cervezas", cantidad = 3, orden = 1,
                            opciones = new List<ComboOpciones> { new() { idGrupo = 1, idProducto = 1 } } }
                }
            },
            new Combos
            {
                idCombo = 2, nombreCombo = "Cervezas + Aguardiente", precioVenta = 68000m, estado = true,
                grupos = new List<ComboGrupos>
                {
                    new() { idGrupo = 2, nombreGrupo = "Cervezas", cantidad = 2, permiteMezcla = true, orden = 1,
                            opciones = new List<ComboOpciones> { new() { idGrupo = 2, idProducto = 1 }, new() { idGrupo = 2, idProducto = 3 } } },
                    new() { idGrupo = 3, nombreGrupo = "Licor", cantidad = 1, orden = 2,
                            opciones = new List<ComboOpciones> { new() { idGrupo = 3, idProducto = 2 } } }
                }
            },
            new Combos
            {
                idCombo = 3, nombreCombo = "Combo inactivo", precioVenta = 5000m, estado = false,
                grupos = new List<ComboGrupos>
                {
                    new() { idGrupo = 4, nombreGrupo = "Cervezas", cantidad = 1, orden = 1,
                            opciones = new List<ComboOpciones> { new() { idGrupo = 4, idProducto = 1 } } }
                }
            });

        ctx.mesas.Add(new Mesas { idMesa = 4, numeroMesa = 4, estado = "Libre" });
        ctx.cuentas.Add(new Cuentas { idCuenta = 4, idMesa = 4, estado = "Abierta", fechaApertura = EscenarioBar.Dia5, total = 0m });
        ctx.pedidos.Add(new Pedidos { idPedido = 4, idCuenta = 4, idUsuario = 2, fecha = EscenarioBar.Dia5, estadoPedido = "En curso" });

        ctx.SaveChanges();
        ctx.ChangeTracker.Clear();
        return ctx;
    }

    private static EleccionGrupo G(int idGrupo, params (int idProducto, int cantidad)[] items) =>
        new(idGrupo, items.Select(i => new EleccionItem(i.idProducto, i.cantidad)).ToList());

    private static async Task<int> Stock(ElQuateDePattyContext ctx, int idProducto) =>
        await ctx.kardex.AsNoTracking().Where(k => k.idProducto == idProducto)
            .OrderByDescending(k => k.fecha).ThenByDescending(k => k.idMovimiento)
            .Select(k => k.stockNuevo).FirstOrDefaultAsync();

    // ---------- Agregar ----------

    [Fact]
    public async Task AgregarCombo_DescuentaElStockYRegistraLasLineasConElPrecioRepartido()
    {
        using var ctx = Escenario();

        var r = await new CombosRepository(ctx).AgregarCombo(1, 1, new[] { G(1, (1, 3)) }, mesero);

        r.estado.Should().Be(EstadoVentaCombo.Hecho);
        (await Stock(ctx, 1)).Should().Be(13);
        r.stock![1].Should().Be(13);

        var lineas = await ctx.detallePedidos.AsNoTracking().Where(d => d.idPedidoCombo == r.pedidoCombo!.idPedidoCombo).ToListAsync();
        lineas.Sum(l => l.cantidad).Should().Be(3);
        lineas.Sum(l => l.cantidad * l.precioUnitario).Should().Be(13000m);
        lineas.Should().OnlyContain(l => l.idPedido == 1 && l.idProducto == 1);
    }

    [Fact]
    public async Task AgregarCombo_CopiaNombreYPrecioYActualizaElTotalDeLaCuenta()
    {
        using var ctx = Escenario();

        var r = await new CombosRepository(ctx).AgregarCombo(1, 1, new[] { G(1, (1, 3)) }, mesero);

        var vendido = await ctx.pedidoCombos.AsNoTracking().SingleAsync();
        vendido.nombreCombo.Should().Be("Cubetazo 3 Águila");
        vendido.precioCombo.Should().Be(13000m);
        vendido.idPedido.Should().Be(1);

        // 2 Águila sueltas ($10.000) + el combo ($13.000)
        r.totalCuenta.Should().Be(23000m);
        (await ctx.cuentas.AsNoTracking().SingleAsync(c => c.idCuenta == 1)).total.Should().Be(23000m);
    }

    [Fact]
    public async Task AgregarCombo_RegistraLaSalidaEnElKardexConElUsuario()
    {
        using var ctx = Escenario();

        await new CombosRepository(ctx).AgregarCombo(1, 1, new[] { G(1, (1, 3)) }, mesero);

        var mov = await ctx.kardex.AsNoTracking().OrderByDescending(k => k.idMovimiento).FirstAsync();
        mov.tipoMovimiento.Should().Be("SALIDA");
        mov.cantidad.Should().Be(3);
        mov.stockAnterior.Should().Be(16);
        mov.stockNuevo.Should().Be(13);
        mov.idUsuario.Should().Be(mesero);
        mov.costoPromedio.Should().Be(3000m);
        mov.motivo.Should().Contain("Cubetazo 3 Águila");
    }

    [Fact]
    public async Task AgregarCombo_EnMesaLibre_LaOcupaYLoAudita()
    {
        using var ctx = Escenario();

        var r = await new CombosRepository(ctx).AgregarCombo(4, 1, new[] { G(1, (1, 3)) }, mesero);

        r.estado.Should().Be(EstadoVentaCombo.Hecho);
        (await ctx.mesas.AsNoTracking().SingleAsync(m => m.idMesa == 4)).estado.Should().Be("Ocupada");
        var auditorias = await ctx.auditorias.AsNoTracking().OrderBy(a => a.idAuditoria).ToListAsync();
        auditorias.Select(a => $"{a.tabla}/{a.accion}").Should().Equal("PedidoCombos/INSERT", "Mesas/UPDATE");
        auditorias.Should().OnlyContain(a => a.idUsuario == mesero);
        auditorias[0].datosNuevos.Should().Contain("Cubetazo 3 Águila");
    }

    [Fact]
    public async Task AgregarCombo_ConMezcla_DescuentaCadaProductoElegido()
    {
        using var ctx = Escenario();

        var r = await new CombosRepository(ctx).AgregarCombo(1, 2, new[] { G(2, (1, 1), (3, 1)), G(3, (2, 1)) }, mesero);

        r.estado.Should().Be(EstadoVentaCombo.Hecho);
        (await Stock(ctx, 1)).Should().Be(15);
        (await Stock(ctx, 3)).Should().Be(9);
        (await Stock(ctx, 2)).Should().Be(1);
        r.lineas!.Sum(l => l.cantidad * l.precioUnitario).Should().Be(68000m);
    }

    [Fact]
    public async Task AgregarCombo_FaltaStockDeUnComponente_NoVendeNada()
    {
        using var ctx = Escenario();
        var movimientos = await ctx.kardex.CountAsync();
        var lineas = await ctx.detallePedidos.CountAsync();

        // Hay 2 Aguardiente y cada combo lleva 1: los dos primeros se venden y el tercero ya no tiene licor.
        var repo = new CombosRepository(ctx);
        (await repo.AgregarCombo(1, 2, new[] { G(2, (3, 2)), G(3, (2, 1)) }, mesero)).estado.Should().Be(EstadoVentaCombo.Hecho);
        (await repo.AgregarCombo(1, 2, new[] { G(2, (3, 2)), G(3, (2, 1)) }, mesero)).estado.Should().Be(EstadoVentaCombo.Hecho);
        var antesDelFallo = await ctx.kardex.CountAsync();

        var r = await repo.AgregarCombo(1, 2, new[] { G(2, (3, 2)), G(3, (2, 1)) }, mesero);

        r.estado.Should().Be(EstadoVentaCombo.SinStock);
        r.mensaje.Should().Contain("Aguardiente");
        (await ctx.kardex.CountAsync()).Should().Be(antesDelFallo, "no se descuenta ningún componente");
        (await ctx.pedidoCombos.CountAsync()).Should().Be(2);
        (await Stock(ctx, 3)).Should().Be(6, "la Club no se descontó en el intento fallido");
        movimientos.Should().BeLessThan(antesDelFallo);
        lineas.Should().BeLessThan(await ctx.detallePedidos.CountAsync());
    }

    [Fact]
    public async Task AgregarCombo_EleccionInvalida_NoVende()
    {
        using var ctx = Escenario();

        var r = await new CombosRepository(ctx).AgregarCombo(1, 1, new[] { G(1, (1, 2)) }, mesero);

        r.estado.Should().Be(EstadoVentaCombo.EleccionInvalida);
        (await ctx.pedidoCombos.CountAsync()).Should().Be(0);
        (await Stock(ctx, 1)).Should().Be(16);
    }

    [Fact]
    public async Task AgregarCombo_CuentaCerrada_NoVende()
    {
        using var ctx = Escenario();

        (await new CombosRepository(ctx).AgregarCombo(2, 1, new[] { G(1, (1, 3)) }, mesero)).estado
            .Should().Be(EstadoVentaCombo.CuentaNoAbierta);
    }

    [Fact]
    public async Task AgregarCombo_MesaEnCerrando_NoVende()
    {
        using var ctx = Escenario();
        ctx.mesas.Single(m => m.idMesa == 1).estado = "Cerrando";
        ctx.SaveChanges();
        ctx.ChangeTracker.Clear();

        (await new CombosRepository(ctx).AgregarCombo(1, 1, new[] { G(1, (1, 3)) }, mesero)).estado
            .Should().Be(EstadoVentaCombo.CuentaNoAbierta);
    }

    [Fact]
    public async Task AgregarCombo_ComboInactivo_NoVende()
    {
        using var ctx = Escenario();

        (await new CombosRepository(ctx).AgregarCombo(1, 3, new[] { G(4, (1, 1)) }, mesero)).estado
            .Should().Be(EstadoVentaCombo.ComboNoDisponible);
    }

    [Fact]
    public async Task AgregarCombo_PedidoInexistente_NoExiste()
    {
        using var ctx = Escenario();

        (await new CombosRepository(ctx).AgregarCombo(99, 1, new[] { G(1, (1, 3)) }, mesero)).estado
            .Should().Be(EstadoVentaCombo.PedidoNoExiste);
    }

    // ---------- Quitar ----------

    [Fact]
    public async Task QuitarCombo_DevuelveElStockYBorraSusLineas()
    {
        using var ctx = Escenario();
        var repo = new CombosRepository(ctx);
        var vendido = await repo.AgregarCombo(1, 1, new[] { G(1, (1, 3)) }, mesero);

        var r = await repo.QuitarCombo(vendido.pedidoCombo!.idPedidoCombo, mesero);

        r.estado.Should().Be(EstadoVentaCombo.Hecho);
        (await Stock(ctx, 1)).Should().Be(16);
        (await ctx.pedidoCombos.CountAsync()).Should().Be(0);
        (await ctx.detallePedidos.CountAsync(d => d.idPedidoCombo != null)).Should().Be(0);
        r.totalCuenta.Should().Be(10000m, "quedan las 2 Águila sueltas");

        var mov = await ctx.kardex.AsNoTracking().OrderByDescending(k => k.idMovimiento).FirstAsync();
        mov.tipoMovimiento.Should().Be("ENTRADA");
        mov.cantidad.Should().Be(3);
        mov.costoPromedio.Should().Be(3000m, "una devolución no cambia el costo promedio");
    }

    [Fact]
    public async Task QuitarCombo_MesaQueQuedaSinProductos_VuelveALibre()
    {
        using var ctx = Escenario();
        var repo = new CombosRepository(ctx);
        var vendido = await repo.AgregarCombo(4, 1, new[] { G(1, (1, 3)) }, mesero);

        await repo.QuitarCombo(vendido.pedidoCombo!.idPedidoCombo, mesero);

        (await ctx.mesas.AsNoTracking().SingleAsync(m => m.idMesa == 4)).estado.Should().Be("Libre");
        (await ctx.cuentas.AsNoTracking().SingleAsync(c => c.idCuenta == 4)).total.Should().Be(0m);
    }

    [Fact]
    public async Task QuitarCombo_MesaConOtrosProductos_SigueOcupada()
    {
        using var ctx = Escenario();
        ctx.mesas.Single(m => m.idMesa == 1).estado = "Ocupada";
        ctx.SaveChanges();
        ctx.ChangeTracker.Clear();
        var repo = new CombosRepository(ctx);
        var vendido = await repo.AgregarCombo(1, 1, new[] { G(1, (1, 3)) }, mesero);

        await repo.QuitarCombo(vendido.pedidoCombo!.idPedidoCombo, mesero);

        (await ctx.mesas.AsNoTracking().SingleAsync(m => m.idMesa == 1)).estado.Should().Be("Ocupada");
    }

    [Fact]
    public async Task QuitarCombo_Inexistente_NoExiste()
    {
        using var ctx = Escenario();

        (await new CombosRepository(ctx).QuitarCombo(99, mesero)).estado.Should().Be(EstadoVentaCombo.ComboVendidoNoExiste);
    }

    // ---------- Consultas ----------

    [Fact]
    public async Task Listar_SoloActivos_NoIncluyeLosDesactivados()
    {
        using var ctx = Escenario();

        var activos = await new CombosRepository(ctx).Listar(true);
        var todos = await new CombosRepository(ctx).Listar(false);

        activos.Select(c => c.idCombo).Should().BeEquivalentTo(new[] { 1, 2 });
        todos.Should().HaveCount(3);
        todos.Single(c => c.idCombo == 2).grupos.SelectMany(g => g.opciones).Should().OnlyContain(o => o.producto != null);
    }

    [Fact]
    public async Task VendidosPorCuenta_DevuelveLosCombosDeEsaCuenta()
    {
        using var ctx = Escenario();
        var repo = new CombosRepository(ctx);
        await repo.AgregarCombo(1, 1, new[] { G(1, (1, 3)) }, mesero);
        await repo.AgregarCombo(4, 1, new[] { G(1, (1, 3)) }, mesero);

        var vendidos = await repo.VendidosPorCuenta(1);

        vendidos.Should().ContainSingle().Which.nombreCombo.Should().Be("Cubetazo 3 Águila");
    }

    [Fact]
    public async Task NombreEnUso_NoDistingueMayusculasYExcluyeElPropio()
    {
        using var ctx = Escenario();
        var repo = new CombosRepository(ctx);

        (await repo.NombreEnUso("cubetazo 3 águila", 0)).Should().BeTrue();
        (await repo.NombreEnUso("Cubetazo 3 Águila", 1)).Should().BeFalse();
    }

    // ---------- Reemplazar la composición ----------

    [Fact]
    public async Task ReemplazarComposicion_CambiaGruposYOpcionesSinTocarLasVentas()
    {
        using var ctx = Escenario();
        var repo = new CombosRepository(ctx);
        await repo.AgregarCombo(1, 1, new[] { G(1, (1, 3)) }, mesero);
        ctx.ChangeTracker.Clear();

        var combo = (await repo.Obtener(1))!;
        combo.nombreCombo = "Cubetazo 3 surtido";
        var nuevos = new List<ComboGrupos>
        {
            new() { nombreGrupo = "Cervezas", cantidad = 3, permiteMezcla = true, orden = 1,
                    opciones = new List<ComboOpciones> { new() { idProducto = 1 }, new() { idProducto = 3 } } }
        };

        await repo.ReemplazarComposicionConAuditoria(combo, nuevos,
            new Auditorias { tabla = "Combos", accion = "UPDATE", idUsuario = 1, fecha = DateTime.Now });

        ctx.ChangeTracker.Clear();
        var guardado = await ctx.combos.AsNoTracking().Include(c => c.grupos).ThenInclude(g => g.opciones).SingleAsync(c => c.idCombo == 1);
        guardado.nombreCombo.Should().Be("Cubetazo 3 surtido");
        guardado.grupos.Should().ContainSingle().Which.permiteMezcla.Should().BeTrue();
        guardado.grupos.Single().opciones.Select(o => o.idProducto).Should().BeEquivalentTo(new[] { 1, 3 });
        (await ctx.comboGrupos.CountAsync(g => g.idCombo == 1)).Should().Be(1);

        // La venta anterior conserva su nombre y precio
        (await ctx.pedidoCombos.AsNoTracking().SingleAsync()).nombreCombo.Should().Be("Cubetazo 3 Águila");
        (await ctx.auditorias.CountAsync(a => a.tabla == "Combos")).Should().Be(1);
    }

    [Fact]
    public async Task ReemplazarComposicion_LuegoSePuedeVenderSurtido()
    {
        using var ctx = Escenario();
        var repo = new CombosRepository(ctx);
        var combo = (await repo.Obtener(1))!;
        var nuevos = new List<ComboGrupos>
        {
            new() { nombreGrupo = "Cervezas", cantidad = 3, permiteMezcla = true, orden = 1,
                    opciones = new List<ComboOpciones> { new() { idProducto = 1 }, new() { idProducto = 3 } } }
        };
        await repo.ReemplazarComposicionConAuditoria(combo, nuevos,
            new Auditorias { tabla = "Combos", accion = "UPDATE", idUsuario = 1, fecha = DateTime.Now });
        var idGrupo = (await ctx.comboGrupos.AsNoTracking().SingleAsync(g => g.idCombo == 1)).idGrupo;

        var r = await repo.AgregarCombo(1, 1, new[] { G(idGrupo, (1, 2), (3, 1)) }, mesero);

        r.estado.Should().Be(EstadoVentaCombo.Hecho);
        (await Stock(ctx, 1)).Should().Be(14);
        (await Stock(ctx, 3)).Should().Be(9);
    }
}

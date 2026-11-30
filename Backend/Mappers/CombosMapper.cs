using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;
using ElQuateDePatty.DTOs.Combos;
using ElQuateDePatty.Models;
using ElQuateDePatty.Services;

namespace ElQuateDePatty.Mappers
{
    public static class CombosMapper
    {
        private static readonly JsonSerializerOptions opcionesAuditoria = new()
        {
            Encoder = JavaScriptEncoder.Create(UnicodeRanges.All)
        };

        /// <summary>Precio de carta de cada producto de las opciones (para calcular el precio por separado).</summary>
        public static Dictionary<int, decimal> PreciosOpciones(this Combos combo)
        {
            return combo.grupos
                .SelectMany(g => g.opciones)
                .Where(o => o.producto != null)
                .GroupBy(o => o.idProducto)
                .ToDictionary(g => g.Key, g => g.First().producto.precioVenta);
        }

        public static ComboRespuestaDTO ToRespuestaDTO(this Combos combo)
        {
            return new ComboRespuestaDTO
            {
                idCombo = combo.idCombo,
                nombreCombo = combo.nombreCombo,
                precioVenta = combo.precioVenta,
                estado = combo.estado,
                precioSuelto = ReglasCombo.PrecioSuelto(combo, combo.PreciosOpciones()),
                grupos = combo.grupos
                    .OrderBy(g => g.orden).ThenBy(g => g.idGrupo)
                    .Select(g => new ComboGrupoRespuestaDTO
                    {
                        idGrupo = g.idGrupo,
                        nombreGrupo = g.nombreGrupo,
                        cantidad = g.cantidad,
                        permiteMezcla = g.permiteMezcla,
                        orden = g.orden,
                        opciones = g.opciones
                            .Select(o => new ComboOpcionRespuestaDTO
                            {
                                idProducto = o.idProducto,
                                nombreProducto = o.producto?.nombreProducto ?? $"Producto #{o.idProducto}",
                                precioVenta = o.producto?.precioVenta ?? 0m,
                                activo = o.producto?.estado ?? false
                            })
                            .OrderBy(o => o.precioVenta).ThenBy(o => o.nombreProducto)
                            .ToList()
                    })
                    .ToList()
            };
        }

        public static List<ComboRespuestaDTO> ToRespuestaDTO(this IEnumerable<Combos> combos)
        {
            return combos.Select(c => c.ToRespuestaDTO()).ToList();
        }

        /// <summary>Combo nuevo a partir del DTO (grupos en el orden recibido).</summary>
        public static Combos ToEntity(this ComboCrearDTO dto)
        {
            return new Combos
            {
                nombreCombo = dto.nombreCombo.Trim(),
                precioVenta = dto.precioVenta,
                estado = true,
                grupos = dto.grupos.Select((g, i) => new ComboGrupos
                {
                    nombreGrupo = g.nombreGrupo.Trim(),
                    cantidad = g.cantidad,
                    permiteMezcla = g.permiteMezcla,
                    orden = i + 1,
                    opciones = g.opciones.Select(id => new ComboOpciones { idProducto = id }).ToList()
                }).ToList()
            };
        }

        public static PedidoComboRespuestaDTO ToRespuestaDTO(this PedidoCombos pc)
        {
            return new PedidoComboRespuestaDTO
            {
                idPedidoCombo = pc.idPedidoCombo,
                idPedido = pc.idPedido,
                idCombo = pc.idCombo,
                nombreCombo = pc.nombreCombo,
                precioCombo = pc.precioCombo,
                fecha = pc.fecha
            };
        }

        public static List<PedidoComboRespuestaDTO> ToRespuestaDTO(this IEnumerable<PedidoCombos> vendidos)
        {
            return vendidos.Select(v => v.ToRespuestaDTO()).ToList();
        }

        public static VentaComboRespuestaDTO ToRespuestaDTO(this ResultadoVentaCombo r)
        {
            return new VentaComboRespuestaDTO
            {
                combo = r.pedidoCombo?.ToRespuestaDTO(),
                lineas = (r.lineas ?? new List<DetallePedidos>()).Select(l => l.ToRespuestaDTO()).ToList(),
                stock = (r.stock ?? new Dictionary<int, int>())
                    .Select(s => new StockProductoDTO { idProducto = s.Key, stock = s.Value })
                    .ToList(),
                totalCuenta = r.totalCuenta
            };
        }

        public static IReadOnlyList<EleccionGrupo> ToEleccion(this AgregarComboDTO dto)
        {
            return (dto.elecciones ?? new List<EleccionGrupoDTO>())
                .Select(e => new EleccionGrupo(e.idGrupo,
                    (e.items ?? new List<EleccionItemDTO>()).Select(i => new EleccionItem(i.idProducto, i.cantidad)).ToList()))
                .ToList();
        }

        /// <summary>Datos del combo para la auditoría (sin ids de productos repetidos ni datos sensibles).</summary>
        public static string ToAuditoria(this Combos combo)
        {
            return JsonSerializer.Serialize(new
            {
                combo.idCombo,
                combo.nombreCombo,
                combo.precioVenta,
                combo.estado,
                grupos = combo.grupos.Select(g => new { g.nombreGrupo, g.cantidad, g.permiteMezcla, opciones = g.opciones.Select(o => o.idProducto) })
            }, opcionesAuditoria);
        }
    }
}

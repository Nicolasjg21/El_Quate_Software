using ElQuateDePatty.Models;

namespace ElQuateDePatty.Services
{
    /// <summary>Productos elegidos en un grupo del combo.</summary>
    public sealed record EleccionGrupo(int idGrupo, IReadOnlyList<EleccionItem> items);

    /// <summary>Un producto elegido y cuántas unidades.</summary>
    public sealed record EleccionItem(int idProducto, int cantidad);

    /// <summary>Reglas de los combos, sin acceso a la base (se prueban por separado).</summary>
    public static class ReglasCombo
    {
        /// <summary>
        /// Precio de referencia: lo que costaría el combo comprando por separado la opción más barata
        /// de cada grupo. Un combo nunca puede valer más que esto.
        /// </summary>
        /// <param name="preciosCarta">Precio de venta de cada producto de las opciones.</param>
        public static decimal PrecioSuelto(Combos combo, IReadOnlyDictionary<int, decimal> preciosCarta)
        {
            decimal total = 0;
            foreach (var g in combo.grupos)
            {
                var precios = g.opciones.Select(o => preciosCarta.TryGetValue(o.idProducto, out var p) ? p : 0m).ToList();
                total += g.cantidad * (precios.Count > 0 ? precios.Min() : 0m);
            }
            return total;
        }

        /// <summary>Valida la estructura de un combo (al crearlo). Devuelve null si es válida o el motivo.</summary>
        public static string? ValidarEstructura(Combos combo, IReadOnlyDictionary<int, decimal> preciosCarta)
        {
            if (string.IsNullOrWhiteSpace(combo.nombreCombo))
                return "El combo debe tener nombre.";
            if (combo.precioVenta <= 0 || combo.precioVenta != Math.Truncate(combo.precioVenta))
                return "El precio del combo debe ser un número entero de pesos mayor que cero.";
            if (combo.grupos.Count == 0)
                return "El combo debe tener al menos un grupo de productos.";

            var nombres = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var g in combo.grupos)
            {
                if (string.IsNullOrWhiteSpace(g.nombreGrupo) || !nombres.Add(g.nombreGrupo.Trim()))
                    return "Cada grupo debe tener un nombre distinto.";
                if (g.cantidad < 1)
                    return $"El grupo \"{g.nombreGrupo}\" debe llevar al menos una unidad.";
                if (g.permiteMezcla && g.cantidad < 2)
                    return $"El grupo \"{g.nombreGrupo}\" solo puede permitir mezcla si lleva más de una unidad.";
                if (g.opciones.Count == 0)
                    return $"El grupo \"{g.nombreGrupo}\" debe tener al menos un producto para elegir.";
                if (g.opciones.Select(o => o.idProducto).Distinct().Count() != g.opciones.Count)
                    return $"El grupo \"{g.nombreGrupo}\" repite un producto.";
                if (g.opciones.Any(o => !preciosCarta.ContainsKey(o.idProducto)))
                    return $"El grupo \"{g.nombreGrupo}\" tiene un producto que no existe o está inactivo.";
            }

            return ValidarPrecio(combo, preciosCarta);
        }

        /// <summary>El precio no puede superar lo que cuesta por separado (opción más barata de cada grupo).</summary>
        public static string? ValidarPrecio(Combos combo, IReadOnlyDictionary<int, decimal> preciosCarta)
        {
            var suelto = PrecioSuelto(combo, preciosCarta);
            return combo.precioVenta > suelto
                ? $"El combo no puede costar más que sus productos por separado: con la opción más barata de cada grupo suman ${suelto:N0}."
                : null;
        }

        /// <summary>
        /// Valida lo que eligió el cliente y devuelve los productos a descontar (uno por producto,
        /// con su cantidad total). Reglas:
        /// <list type="bullet">
        /// <item>Cada grupo del combo aparece exactamente una vez; no hay grupos ajenos.</item>
        /// <item>Solo productos de las opciones del grupo, con cantidades positivas que suman la cantidad del grupo.</item>
        /// <item>Sin mezcla, todas las unidades del grupo son del mismo producto.</item>
        /// </list>
        /// </summary>
        public static (string? error, List<EleccionItem> productos) ValidarEleccion(Combos combo, IReadOnlyList<EleccionGrupo>? elecciones)
        {
            var vacio = new List<EleccionItem>();
            elecciones ??= Array.Empty<EleccionGrupo>();

            var grupos = combo.grupos.ToDictionary(g => g.idGrupo);
            if (elecciones.Select(e => e.idGrupo).Distinct().Count() != elecciones.Count)
                return ("Un grupo del combo aparece más de una vez.", vacio);
            if (elecciones.Any(e => !grupos.ContainsKey(e.idGrupo)))
                return ("La elección incluye un grupo que no es de este combo.", vacio);

            var total = new Dictionary<int, int>();
            foreach (var g in combo.grupos.OrderBy(g => g.orden).ThenBy(g => g.idGrupo))
            {
                var eleccion = elecciones.FirstOrDefault(e => e.idGrupo == g.idGrupo);
                if (eleccion == null || eleccion.items == null || eleccion.items.Count == 0)
                    return ($"Falta elegir \"{g.nombreGrupo}\".", vacio);

                var opciones = g.opciones.Select(o => o.idProducto).ToHashSet();
                if (eleccion.items.Any(i => i.cantidad <= 0))
                    return ($"En \"{g.nombreGrupo}\" cada producto elegido debe tener al menos una unidad.", vacio);
                if (eleccion.items.Any(i => !opciones.Contains(i.idProducto)))
                    return ($"En \"{g.nombreGrupo}\" se eligió un producto que no está entre sus opciones.", vacio);

                var suma = eleccion.items.Sum(i => i.cantidad);
                if (suma != g.cantidad)
                    return ($"En \"{g.nombreGrupo}\" se deben elegir {g.cantidad} unidad(es) y se eligieron {suma}.", vacio);

                if (!g.permiteMezcla && eleccion.items.Select(i => i.idProducto).Distinct().Count() > 1)
                    return ($"En \"{g.nombreGrupo}\" todas las unidades deben ser del mismo producto.", vacio);

                foreach (var i in eleccion.items)
                    total[i.idProducto] = (total.TryGetValue(i.idProducto, out var n) ? n : 0) + i.cantidad;
            }

            return (null, total.Select(t => new EleccionItem(t.Key, t.Value)).ToList());
        }
    }
}

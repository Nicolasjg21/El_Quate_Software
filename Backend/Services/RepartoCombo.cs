namespace ElQuateDePatty.Services
{
    /// <summary>Unidad o línea de un combo: producto, cantidad y precio unitario.</summary>
    public sealed record ComponenteCombo(int idProducto, int cantidad, decimal precioUnitario);

    /// <summary>
    /// Reparte el precio de un combo entre sus unidades, para que las líneas del pedido sumen
    /// exactamente el precio del combo (y el cobro y el INC funcionen igual que con productos sueltos).
    /// <list type="number">
    /// <item>Cada unidad recibe una parte proporcional a su precio de carta, en pesos enteros (hacia abajo).</item>
    /// <item>Los pesos que faltan por el redondeo se asignan, de a uno, a las unidades con mayor fracción
    /// descartada (método del mayor resto); en empate, a la que aparece primero.</item>
    /// <item>Las unidades del mismo producto con el mismo precio se agrupan en una línea; si dos unidades
    /// del mismo producto quedan con precios distintos por un peso, van en líneas separadas.</item>
    /// </list>
    /// </summary>
    public static class RepartoCombo
    {
        /// <param name="precioCombo">Precio del combo en pesos enteros.</param>
        /// <param name="componentes">Productos elegidos con su cantidad y su precio de carta.</param>
        public static List<ComponenteCombo> Repartir(decimal precioCombo, IReadOnlyList<ComponenteCombo> componentes)
        {
            if (precioCombo < 0 || precioCombo != Math.Truncate(precioCombo))
                throw new ArgumentException("El precio del combo debe ser un número entero de pesos no negativo.", nameof(precioCombo));

            // Una entrada por unidad, en el orden recibido.
            var unidades = new List<(int idProducto, decimal precioCarta)>();
            foreach (var c in componentes)
            {
                if (c.cantidad <= 0)
                    throw new ArgumentException("Cada componente debe tener al menos una unidad.", nameof(componentes));
                for (var i = 0; i < c.cantidad; i++)
                    unidades.Add((c.idProducto, Math.Max(0m, c.precioUnitario)));
            }

            if (unidades.Count == 0)
                return new List<ComponenteCombo>();

            var suma = unidades.Sum(u => u.precioCarta);
            var partes = new decimal[unidades.Count];
            var restos = new decimal[unidades.Count];

            for (var i = 0; i < unidades.Count; i++)
            {
                // Sin precios de carta (todos en cero), el precio se reparte por igual.
                var exacta = suma > 0
                    ? precioCombo * unidades[i].precioCarta / suma
                    : precioCombo / unidades.Count;
                partes[i] = Math.Floor(exacta);
                restos[i] = exacta - partes[i];
            }

            var faltante = (int)(precioCombo - partes.Sum());
            var orden = Enumerable.Range(0, unidades.Count)
                .OrderByDescending(i => restos[i])
                .ThenBy(i => i)
                .Take(faltante);
            foreach (var i in orden)
                partes[i] += 1;

            // Agrupa unidades consecutivas o no del mismo producto y precio, en orden de aparición.
            var lineas = new List<ComponenteCombo>();
            for (var i = 0; i < unidades.Count; i++)
            {
                var indice = lineas.FindIndex(l => l.idProducto == unidades[i].idProducto && l.precioUnitario == partes[i]);
                if (indice >= 0)
                    lineas[indice] = lineas[indice] with { cantidad = lineas[indice].cantidad + 1 };
                else
                    lineas.Add(new ComponenteCombo(unidades[i].idProducto, 1, partes[i]));
            }

            return lineas;
        }
    }
}

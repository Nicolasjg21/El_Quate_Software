namespace ElQuateDePatty.Services
{
    /// <summary>Costo promedio ponderado móvil del inventario.</summary>
    public static class CostoPromedio
    {
        public static (decimal costoUnitario, decimal costoPromedio) Calcular(
            int stockAnterior, decimal promedioAnterior, string tipoMovimiento, int cantidad, decimal? costoCompra)
        {
            if (tipoMovimiento == "ENTRADA" && costoCompra.HasValue && cantidad > 0)
            {
                var stockPrevio = Math.Max(stockAnterior, 0);
                var costo = costoCompra.Value;

                var promedio = stockPrevio == 0
                    ? costo
                    : (stockPrevio * promedioAnterior + cantidad * costo) / (stockPrevio + cantidad);

                return (Redondear(costo), Redondear(promedio));
            }

            return (promedioAnterior, promedioAnterior);
        }

        private static decimal Redondear(decimal valor)
        {
            return Math.Round(valor, 2, MidpointRounding.AwayFromZero);
        }
    }
}

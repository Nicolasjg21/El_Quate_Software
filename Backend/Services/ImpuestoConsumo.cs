namespace ElQuateDePatty.Services
{
    /// <summary>Impuesto Nacional al Consumo (INC) de bares y restaurantes: 8 % incluido en el precio de carta.</summary>
    public static class ImpuestoConsumo
    {
        /// <summary>Tarifa del INC: 8 %.</summary>
        public const decimal Tasa = 0.08m;

        /// <summary>Separa un total con el INC incluido en su base gravable y el impuesto.</summary>
        public static (decimal baseGravable, decimal impuesto) Desglosar(decimal total)
        {
            var baseGravable = Math.Round(total / (1 + Tasa), 0, MidpointRounding.AwayFromZero);
            return (baseGravable, total - baseGravable);
        }
    }
}

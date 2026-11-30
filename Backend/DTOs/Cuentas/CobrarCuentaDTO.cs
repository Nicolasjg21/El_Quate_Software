using System.ComponentModel.DataAnnotations;

namespace ElQuateDePatty.DTOs.Cuentas
{
    /// <summary>Solicitud de cobro de una cuenta.</summary>
    public class CobrarCuentaDTO
    {
        [Range(1, int.MaxValue, ErrorMessage = "El campo idCuenta debe ser mayor que cero.")]
        public int idCuenta { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "El campo idMetodo debe ser mayor que cero.")]
        public int idMetodo { get; set; }

        /// <summary>Total que vio quien cobra.</summary>
        [Range(typeof(decimal), "0", "99999999.99", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true, ErrorMessage = "El campo totalEsperado debe estar entre 0 y 99999999.99.")]
        public decimal? totalEsperado { get; set; }
    }
}

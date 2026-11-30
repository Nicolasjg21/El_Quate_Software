using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace ElQuateDePatty.Models
{
    /// <summary>
    /// Combo o paquete: se vende como una unidad, pero no tiene stock propio. Al venderlo se descuentan
    /// del inventario los productos elegidos en cada uno de sus grupos.
    /// </summary>
    public class Combos
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int idCombo { get; set; }

        [Required]
        [StringLength(150)]
        public string nombreCombo { get; set; } = string.Empty;

        [Required]
        [Precision(10, 2)]
        public decimal precioVenta { get; set; }

        /// <summary>Un combo con ventas no se borra: se desactiva.</summary>
        public bool estado { get; set; } = true;

        public ICollection<ComboGrupos> grupos { get; set; } = new List<ComboGrupos>();
    }
}

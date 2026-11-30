using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace ElQuateDePatty.Models
{
    /// <summary>
    /// Un combo vendido en un pedido. Nombre y precio se copian al vender, para que cambiar
    /// el combo después no altere el historial. Sus líneas en DetallePedidos llevan idPedidoCombo.
    /// </summary>
    public class PedidoCombos
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int idPedidoCombo { get; set; }

        [Required]
        public int idPedido { get; set; }

        [Required]
        public int idCombo { get; set; }

        [Required]
        [StringLength(150)]
        public string nombreCombo { get; set; } = string.Empty;

        [Required]
        [Precision(10, 2)]
        public decimal precioCombo { get; set; }

        public DateTime fecha { get; set; }

        public Pedidos pedido { get; set; } = null!;

        public Combos combo { get; set; } = null!;

        public ICollection<DetallePedidos> lineas { get; set; } = new List<DetallePedidos>();
    }
}

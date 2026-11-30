using System.ComponentModel.DataAnnotations;

namespace ElQuateDePatty.DTOs.Combos
{
    /// <summary>Alta de un combo con sus grupos. Las reglas de negocio se validan en el servidor (ReglasCombo).</summary>
    public class ComboCrearDTO
    {
        [Required(ErrorMessage = "El campo nombreCombo es obligatorio.")]
        [StringLength(150, ErrorMessage = "El campo nombreCombo no puede superar 150 caracteres.")]
        public string nombreCombo { get; set; } = string.Empty;

        [Range(typeof(decimal), "1", "99999999", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true, ErrorMessage = "El campo precioVenta debe estar entre 1 y 99999999.")]
        public decimal precioVenta { get; set; }

        [Required(ErrorMessage = "El combo debe tener al menos un grupo.")]
        [MinLength(1, ErrorMessage = "El combo debe tener al menos un grupo.")]
        public List<ComboGrupoCrearDTO> grupos { get; set; } = new();
    }

    public class ComboGrupoCrearDTO
    {
        [Required(ErrorMessage = "El campo nombreGrupo es obligatorio.")]
        [StringLength(60, ErrorMessage = "El campo nombreGrupo no puede superar 60 caracteres.")]
        public string nombreGrupo { get; set; } = string.Empty;

        [Range(1, 100, ErrorMessage = "El campo cantidad debe estar entre 1 y 100.")]
        public int cantidad { get; set; }

        public bool permiteMezcla { get; set; }

        [Required(ErrorMessage = "Cada grupo debe tener al menos un producto.")]
        [MinLength(1, ErrorMessage = "Cada grupo debe tener al menos un producto.")]
        public List<int> opciones { get; set; } = new();
    }

    /// <summary>
    /// Edición de un combo. Sin grupos, cambia solo nombre y precio. Con grupos, reemplaza toda la
    /// composición (grupos, cantidades, mezcla y opciones). Las ventas anteriores no se alteran: guardan
    /// su nombre, precio y productos.
    /// </summary>
    public class ComboActualizarDTO
    {
        [Range(1, int.MaxValue, ErrorMessage = "El campo idCombo debe ser mayor que cero.")]
        public int idCombo { get; set; }

        [Required(ErrorMessage = "El campo nombreCombo es obligatorio.")]
        [StringLength(150, ErrorMessage = "El campo nombreCombo no puede superar 150 caracteres.")]
        public string nombreCombo { get; set; } = string.Empty;

        [Range(typeof(decimal), "1", "99999999", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true, ErrorMessage = "El campo precioVenta debe estar entre 1 y 99999999.")]
        public decimal precioVenta { get; set; }

        /// <summary>Opcional: nueva composición completa del combo.</summary>
        public List<ComboGrupoCrearDTO>? grupos { get; set; }
    }

    public class ComboEstadoDTO
    {
        [Range(1, int.MaxValue, ErrorMessage = "El campo idCombo debe ser mayor que cero.")]
        public int idCombo { get; set; }

        public bool estado { get; set; }
    }

    /// <summary>Vender un combo en el pedido de una mesa, con lo que eligió el cliente en cada grupo.</summary>
    public class AgregarComboDTO
    {
        [Range(1, int.MaxValue, ErrorMessage = "El campo idPedido debe ser mayor que cero.")]
        public int idPedido { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "El campo idCombo debe ser mayor que cero.")]
        public int idCombo { get; set; }

        [Required(ErrorMessage = "Debe indicar qué se eligió en cada grupo.")]
        public List<EleccionGrupoDTO> elecciones { get; set; } = new();
    }

    public class EleccionGrupoDTO
    {
        [Range(1, int.MaxValue, ErrorMessage = "El campo idGrupo debe ser mayor que cero.")]
        public int idGrupo { get; set; }

        [Required(ErrorMessage = "Debe elegir al menos un producto en cada grupo.")]
        public List<EleccionItemDTO> items { get; set; } = new();
    }

    public class EleccionItemDTO
    {
        [Range(1, int.MaxValue, ErrorMessage = "El campo idProducto debe ser mayor que cero.")]
        public int idProducto { get; set; }

        [Range(1, 100, ErrorMessage = "El campo cantidad debe estar entre 1 y 100.")]
        public int cantidad { get; set; }
    }

    public class QuitarComboDTO
    {
        [Range(1, int.MaxValue, ErrorMessage = "El campo idPedidoCombo debe ser mayor que cero.")]
        public int idPedidoCombo { get; set; }
    }
}

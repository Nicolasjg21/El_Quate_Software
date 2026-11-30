namespace ElQuateDePatty.DTOs.Combos
{
    /// <summary>Combo con sus grupos y las opciones de cada grupo.</summary>
    public class ComboRespuestaDTO
    {
        public int idCombo { get; set; }

        public string nombreCombo { get; set; } = string.Empty;

        public decimal precioVenta { get; set; }

        public bool estado { get; set; }

        /// <summary>Lo que costaría por separado con la opción más barata de cada grupo.</summary>
        public decimal precioSuelto { get; set; }

        public List<ComboGrupoRespuestaDTO> grupos { get; set; } = new();
    }

    public class ComboGrupoRespuestaDTO
    {
        public int idGrupo { get; set; }

        public string nombreGrupo { get; set; } = string.Empty;

        public int cantidad { get; set; }

        public bool permiteMezcla { get; set; }

        public int orden { get; set; }

        public List<ComboOpcionRespuestaDTO> opciones { get; set; } = new();
    }

    public class ComboOpcionRespuestaDTO
    {
        public int idProducto { get; set; }

        public string nombreProducto { get; set; } = string.Empty;

        public decimal precioVenta { get; set; }

        public bool activo { get; set; }
    }

    /// <summary>Combo vendido en una cuenta.</summary>
    public class PedidoComboRespuestaDTO
    {
        public int idPedidoCombo { get; set; }

        public int idPedido { get; set; }

        public int idCombo { get; set; }

        public string nombreCombo { get; set; } = string.Empty;

        public decimal precioCombo { get; set; }

        public DateTime fecha { get; set; }
    }

    /// <summary>Resultado de agregar o quitar un combo de una mesa.</summary>
    public class VentaComboRespuestaDTO
    {
        public PedidoComboRespuestaDTO? combo { get; set; }

        /// <summary>Líneas creadas (al agregar). Suman exactamente el precio del combo.</summary>
        public List<DetallePedidos.DetallePedidoRespuestaDTO> lineas { get; set; } = new();

        /// <summary>Stock resultante de cada producto movido.</summary>
        public List<StockProductoDTO> stock { get; set; } = new();

        /// <summary>Total de la cuenta después del cambio.</summary>
        public decimal totalCuenta { get; set; }
    }

    public class StockProductoDTO
    {
        public int idProducto { get; set; }

        public int stock { get; set; }
    }
}

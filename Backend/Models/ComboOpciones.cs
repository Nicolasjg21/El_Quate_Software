namespace ElQuateDePatty.Models
{
    /// <summary>Producto que se puede elegir en un grupo de un combo.</summary>
    public class ComboOpciones
    {
        public int idGrupo { get; set; }

        public int idProducto { get; set; }

        public ComboGrupos grupo { get; set; } = null!;

        public Productos producto { get; set; } = null!;
    }
}

using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ElQuateDePatty.Models
{
    /// <summary>Parte de un combo: cuántas unidades lleva y entre qué productos se elige.</summary>
    public class ComboGrupos
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int idGrupo { get; set; }

        [Required]
        public int idCombo { get; set; }

        [Required]
        [StringLength(60)]
        public string nombreGrupo { get; set; } = string.Empty;

        /// <summary>Unidades que lleva el grupo (al menos 1).</summary>
        public int cantidad { get; set; }

        /// <summary>true: las unidades del grupo pueden ser de productos distintos. false: todas las unidades son del mismo producto.</summary>
        public bool permiteMezcla { get; set; }

        /// <summary>Orden en que se muestra el grupo.</summary>
        public int orden { get; set; }

        public Combos combo { get; set; } = null!;

        public ICollection<ComboOpciones> opciones { get; set; } = new List<ComboOpciones>();
    }
}

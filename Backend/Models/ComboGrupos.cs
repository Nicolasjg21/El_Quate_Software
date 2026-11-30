using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ElQuateDePatty.Models
{
    /// <summary>
    /// Parte de un combo: cuántas unidades lleva y entre qué productos se elige
    /// (por ejemplo, "Cervezas": 6 unidades de Club Colombia Dorada o Roja).
    /// </summary>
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

        /// <summary>
        /// true: las unidades del grupo pueden ser de productos distintos (3 Dorada + 3 Roja).
        /// false: todas las unidades son del mismo producto. Solo tiene sentido si cantidad &gt; 1.
        /// </summary>
        public bool permiteMezcla { get; set; }

        /// <summary>Orden en que se muestra el grupo.</summary>
        public int orden { get; set; }

        public Combos combo { get; set; } = null!;

        public ICollection<ComboOpciones> opciones { get; set; } = new List<ComboOpciones>();
    }
}

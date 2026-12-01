
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CIDES.Models
{
    public class GradoSeccion
    {
        [Key]
        public int IdGradoSeccion { get; set; }

        [Required]
        public string Grado { get; set; } = string.Empty;

        [Required]
        public string Seccion { get; set; } = string.Empty;

        [Required]
        public int IdInstitucion { get; set; }

        [ForeignKey("IdInstitucion")]
        public Institucion? Institucion { get; set; }

        public bool Estado { get; set; } = true;
    }
}

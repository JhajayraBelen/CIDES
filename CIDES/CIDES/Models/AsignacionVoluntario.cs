using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CIDES.Models
{
    public class AsignacionVoluntario
    {
        [Key]
        public int IdAsignacion { get; set; }

        [Required]
        public int IdVoluntario { get; set; }

        [ForeignKey("IdVoluntario")]
        public Voluntario? Voluntario { get; set; }

        [Required]
        public int IdInstitucion { get; set; }

        [ForeignKey("IdInstitucion")]
        public Institucion? Institucion { get; set; }

        public int? IdGradoSeccion { get; set; }

        [ForeignKey("IdGradoSeccion")]
        public GradoSeccion? GradoSeccion { get; set; }

        public bool Estado { get; set; } = true;
    }
}
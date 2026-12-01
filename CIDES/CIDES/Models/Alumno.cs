using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CIDES.Models
{
    public class Alumno
    {
        [Key]
        public int IdAlumno { get; set; }

        [Required]
        public string DNI { get; set; } = string.Empty;

        [Required]
        public string Nombres { get; set; } = string.Empty;

        [Required]
        public string Apellidos { get; set; } = string.Empty;

        [Required]
        public int IdGradoSeccion { get; set; }

        [ForeignKey("IdGradoSeccion")]
        public GradoSeccion? GradoSeccion { get; set; }

        public bool Estado { get; set; } = true;
    }
}
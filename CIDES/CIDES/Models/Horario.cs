using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CIDES.Models
{
    public class Horario
    {
        [Key]
        public int IdHorario { get; set; }

        [Required]
        public int IdAsignacion { get; set; }

        [ForeignKey("IdAsignacion")]
        public AsignacionVoluntario? Asignacion { get; set; }

        [Required]
        public string DiaSemana { get; set; } = string.Empty;

        [Required]
        public TimeSpan HoraInicio { get; set; }

        [Required]
        public TimeSpan HoraFin { get; set; }

        public bool Estado { get; set; } = true;
    }
}
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CIDES.Models
{
    public class Asistencia
    {
        [Key]
        public int IdAsistencia { get; set; }

        [Required]
        public int IdHorario { get; set; }

        [ForeignKey("IdHorario")]
        public Horario? Horario { get; set; }

        public DateTime Fecha { get; set; } = DateTime.Today;

        public DateTime? HoraEntrada { get; set; }

        public DateTime? HoraSalida { get; set; }

        public bool Estado { get; set; } = true;
    }
}
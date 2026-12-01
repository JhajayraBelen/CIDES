using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CIDES.Models
{
    public class Asistencia
    {
        public const string TipoAsistencia = "Asistencia";
        public const string TipoFalta = "Falta";
        public const string TipoJustificado = "Justificado";

        [Key]
        public int IdAsistencia { get; set; }

        [Required]
        public int IdHorario { get; set; }

        [ForeignKey("IdHorario")]
        public Horario? Horario { get; set; }

        public DateTime Fecha { get; set; } = DateTime.Today;

        public DateTime? HoraEntrada { get; set; }

        public DateTime? HoraSalida { get; set; }

        /// <summary>Asistencia, Falta o Justificado.</summary>
        [Required]
        [StringLength(20)]
        public string TipoRegistro { get; set; } = TipoAsistencia;

        public bool Estado { get; set; } = true;

        /// <summary>
        /// Experto en información: la asistencia calcula sus propias horas
        /// porque conoce la hora de entrada y de salida (RF12).
        /// </summary>
        [NotMapped]
        public double HorasCumplidas =>
            TipoRegistro == TipoAsistencia &&
            HoraEntrada.HasValue && HoraSalida.HasValue &&
            HoraSalida.Value > HoraEntrada.Value
                ? (HoraSalida.Value - HoraEntrada.Value).TotalHours
                : 0;

        /// <summary>Tiene entrada pero aún no salida: cálculo pendiente de cierre.</summary>
        [NotMapped]
        public bool PendienteDeCierre =>
            TipoRegistro == TipoAsistencia &&
            HoraEntrada.HasValue && !HoraSalida.HasValue;
    }
}

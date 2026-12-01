using System.ComponentModel.DataAnnotations;

namespace CIDES.ViewModels
{
    public class HorarioVM
    {
        [Range(1, int.MaxValue,
            ErrorMessage = "Seleccione una asignación.")]
        public int IdAsignacion { get; set; }

        [Required(ErrorMessage = "Seleccione el día.")]
        [RegularExpression(
            @"^(Lunes|Martes|Miércoles|Jueves|Viernes|Sábado|Domingo)$",
            ErrorMessage = "Seleccione un día válido.")]
        public string DiaSemana { get; set; } = string.Empty;

        [Required(ErrorMessage = "Ingrese la hora de inicio.")]
        public TimeSpan HoraInicio { get; set; }

        [Required(ErrorMessage = "Ingrese la hora de fin.")]
        public TimeSpan HoraFin { get; set; }
    }
}
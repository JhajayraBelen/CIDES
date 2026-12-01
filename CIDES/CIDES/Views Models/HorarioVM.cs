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

        // ---- Utilidades del horario semanal ----

        public static readonly string[] DiasSemana =
        {
            "Lunes", "Martes", "Miércoles", "Jueves", "Viernes", "Sábado", "Domingo"
        };

        public static int OrdenDia(string? dia)
        {
            int i = Array.IndexOf(DiasSemana, dia?.Trim());
            return i < 0 ? 99 : i;
        }

        public static string Hora(TimeSpan t) => t.ToString(@"hh\:mm");

        /// <summary>Ej.: "08:00 – 10:00".</summary>
        public static string Rango(TimeSpan inicio, TimeSpan fin) => $"{Hora(inicio)} – {Hora(fin)}";

        /// <summary>Clase de color estable para un voluntario (bloques de horario).</summary>
        public static string ColorVoluntario(int idVoluntario) => $"c-{Math.Abs(idVoluntario) % 6}";
    }

}
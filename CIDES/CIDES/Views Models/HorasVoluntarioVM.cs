namespace CIDES.ViewModels
{
    public class HorasVoluntarioVM
    {
        public int IdVoluntario { get; set; }
        public string Nombres { get; set; } = string.Empty;
        public string Apellidos { get; set; } = string.Empty;
        public string DNI { get; set; } = string.Empty;
        public string Rol { get; set; } = string.Empty;
        public string Institucion { get; set; } = string.Empty;
        public int TotalAsistencias { get; set; }
        public int PendientesCierre { get; set; }
        public int Justificadas { get; set; }
        public int Faltas { get; set; }
        public double TotalHoras { get; set; }

        /// <summary>Ej.: 2.75 → "2 h 45 min"; 116 → "116 h".</summary>
        public static string Formato(double horas)
        {
            if (horas <= 0) return "0 h";
            var total = TimeSpan.FromHours(horas);
            int h = (int)total.TotalHours;
            int m = total.Minutes;
            return m == 0 ? $"{h} h" : $"{h} h {m:00} min";
        }
    }

}

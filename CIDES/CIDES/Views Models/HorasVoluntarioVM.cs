namespace CIDES.ViewModels
{
    public class HorasVoluntarioVM
    {
        public int IdVoluntario { get; set; }

        public string Nombres { get; set; } = string.Empty;

        public string Apellidos { get; set; } = string.Empty;

        public int TotalAsistencias { get; set; }

        public double TotalHoras { get; set; }
    }
}
namespace CIDES.ViewModels
{
    /// <summary>Filtros comunes de reportes (HU13: fechas, colegio o voluntario).</summary>
    public class FiltroReporte
    {
        public DateTime? Desde { get; set; }
        public DateTime? Hasta { get; set; }
        public int? IdInstitucion { get; set; }
        public int? IdVoluntario { get; set; }
        public int? IdGradoSeccion { get; set; }
    }

    public class ReportesVM
    {
        public FiltroReporte Filtro { get; set; } = new();
        public List<OpcionItem> Instituciones { get; set; } = new();
        public List<OpcionItem> Voluntarios { get; set; } = new();
        public List<HorasVoluntarioVM> Horas { get; set; } = new();
        public bool MostrarHoras { get; set; }
    }
}

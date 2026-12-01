namespace CIDES.ViewModels
{
    public class DashboardVM
    {
        /// <summary>true = vista de la junta directiva (P08); false = jefa (P02).</summary>
        public bool EsJunta { get; set; }

        // Indicadores
        public int InstitucionesActivas { get; set; }
        public int VoluntariosActivos { get; set; }
        public int CartasSinEnviar { get; set; }
        public int CRASPPendientes { get; set; }
        public int CRASPPorRevisar { get; set; }
        public int VoluntariosSinHorario { get; set; }
        public int InasistenciasSemana { get; set; }

        // Asistencia de la semana
        public DateTime InicioSemana { get; set; }
        public int AsistenciasRegistradas { get; set; }
        public double HorasSemana { get; set; }

        public List<CartaPendienteItem> CartasPendientes { get; set; } = new();
        public List<TareaPendienteItem> Tareas { get; set; } = new();
        public List<AsistenciaInstitucionItem> AsistenciaPorInstitucion { get; set; } = new();
    }

    public class CartaPendienteItem
    {
        public int IdCarta { get; set; }
        public string Institucion { get; set; } = string.Empty;
        public string Voluntario { get; set; } = string.Empty;
        public string Estado { get; set; } = string.Empty;
    }

    public class TareaPendienteItem
    {
        public string Titulo { get; set; } = string.Empty;
        public string Detalle { get; set; } = string.Empty;
        public string TextoEnlace { get; set; } = string.Empty;
        public string Url { get; set; } = string.Empty;
    }

    public class AsistenciaInstitucionItem
    {
        public string Institucion { get; set; } = string.Empty;
        public double Horas { get; set; }
        public int Faltas { get; set; }
    }
}

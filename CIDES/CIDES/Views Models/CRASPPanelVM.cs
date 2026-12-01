using CIDES.Models;

namespace CIDES.ViewModels
{
    /// <summary>P06 · Seguimiento de CRASP.</summary>
    public class CRASPPanelVM
    {
        public string? Estado { get; set; }
        public string? Buscar { get; set; }
        public int Pendientes { get; set; }
        public int Entregados { get; set; }
        public int Firmados { get; set; }
        public int VoluntariosSinCRASP { get; set; }
        public List<CRASPFilaItem> Filas { get; set; } = new();
    }

    public class CRASPFilaItem
    {
        public CRASP Registro { get; set; } = null!;
        public string Institucion { get; set; } = string.Empty;
    }
}

using CIDES.Models;

namespace CIDES.ViewModels
{
    /// <summary>P04 · Horario semanal por institución.</summary>
    public class HorariosPanelVM
    {
        public int? IdInstitucion { get; set; }
        public int? IdVoluntario { get; set; }
        public List<OpcionItem> Instituciones { get; set; } = new();
        public List<OpcionItem> Voluntarios { get; set; } = new();

        public List<string> Dias { get; set; } = new();
        public List<FranjaHoraria> Franjas { get; set; } = new();
        public List<Horario> Horarios { get; set; } = new();
    }

    public class FranjaHoraria
    {
        public TimeSpan Inicio { get; set; }
        public TimeSpan Fin { get; set; }
    }
}

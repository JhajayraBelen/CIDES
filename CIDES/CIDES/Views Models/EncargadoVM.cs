using CIDES.ViewModels;
using CIDES.Models;

namespace CIDES.ViewModels
{
    /// <summary>P10 · Inicio del encargado.</summary>
    public class EncargadoInicioVM
    {
        public Institucion Institucion { get; set; } = null!;
        public int GestoresPonentes { get; set; }
        public int SeccionesAtendidas { get; set; }
        public double HorasSemana { get; set; }
        public List<SesionProgramada> SesionesHoy { get; set; } = new();
    }

    /// <summary>P11 · Mi institución (solo consulta).</summary>
    public class MiInstitucionVM
    {
        public Institucion Institucion { get; set; } = null!;
        public List<GradoSeccion> Secciones { get; set; } = new();
        public GradoSeccion? SeccionSeleccionada { get; set; }
        public List<Alumno> Alumnos { get; set; } = new();
        public List<PersonalHorarioItem> Personal { get; set; } = new();
    }

    public class PersonalHorarioItem
    {
        public int IdVoluntario { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public string Rol { get; set; } = string.Empty;
        public string Dias { get; set; } = string.Empty;
        public string Rango { get; set; } = string.Empty;
        public string Seccion { get; set; } = string.Empty;
    }
}

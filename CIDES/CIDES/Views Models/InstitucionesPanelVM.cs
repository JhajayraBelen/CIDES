using CIDES.Models;

namespace CIDES.ViewModels
{
    /// <summary>P03 · Instituciones educativas y alumnos.</summary>
    public class InstitucionesPanelVM
    {
        public string? Buscar { get; set; }
        public List<InstitucionResumenItem> Instituciones { get; set; } = new();

        public Institucion? Seleccionada { get; set; }
        public string? Encargado { get; set; }
        public List<GradoSeccion> Secciones { get; set; } = new();
        public GradoSeccion? SeccionSeleccionada { get; set; }
        public List<Alumno> Alumnos { get; set; } = new();
    }

    public class InstitucionResumenItem
    {
        public Institucion Institucion { get; set; } = null!;
        public int Secciones { get; set; }
        public int Alumnos { get; set; }
    }
}

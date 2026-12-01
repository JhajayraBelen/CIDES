using System.ComponentModel.DataAnnotations;

namespace CIDES.ViewModels
{
    public class AsignacionVM
    {
        [Range(1, int.MaxValue,
            ErrorMessage = "Seleccione un voluntario.")]
        public int IdVoluntario { get; set; }

        [Range(1, int.MaxValue,
            ErrorMessage = "Seleccione una institución.")]
        public int IdInstitucion { get; set; }

        public int? IdGradoSeccion { get; set; }
    }
}
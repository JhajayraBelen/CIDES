using System.ComponentModel.DataAnnotations;

namespace CIDES.ViewModels
{
    public class AsistenciaVM
    {
        [Range(1, int.MaxValue,
            ErrorMessage = "Seleccione un horario.")]
        public int IdHorario { get; set; }
    }
}
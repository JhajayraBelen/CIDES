
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace CIDES.ViewModels
{
    public class ImportarAlumnosVM
    {
        [Required(ErrorMessage = "Seleccione un grado y sección.")]
        [Range(1, int.MaxValue,
            ErrorMessage = "Seleccione un grado y sección válido.")]
        public int IdGradoSeccion { get; set; }

        [Required(ErrorMessage = "Seleccione un archivo Excel.")]
        public IFormFile? Archivo { get; set; }
    }
}

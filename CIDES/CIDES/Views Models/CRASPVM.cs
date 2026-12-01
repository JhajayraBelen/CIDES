using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace CIDES.ViewModels
{
    public class CRASPVM
    {
        public int IdCRASP { get; set; }

        [Required(ErrorMessage = "Seleccione un voluntario.")]
        [Display(Name = "Voluntario")]
        public int IdVoluntario { get; set; }

        [Display(Name = "Documento CRASP")]
        public IFormFile? Archivo { get; set; }

        [ValidateNever]
        public string? NombreVoluntario { get; set; }

        [ValidateNever]
        public string EstadoCRASP { get; set; } = "Pendiente";

        [ValidateNever]
        public DateTime FechaRegistro { get; set; }
    }
}
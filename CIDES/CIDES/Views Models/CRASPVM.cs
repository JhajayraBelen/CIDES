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

        /// <summary>Etiqueta de color según el estado del CRASP.</summary>
        public static string TagEstado(string? estado) => estado switch
        {
            "Pendiente" => "tag tag-warn",
            "Entregado" => "tag tag-info",
            "Firmado" => "tag tag-ok",
            _ => "tag"
        };
    }

}
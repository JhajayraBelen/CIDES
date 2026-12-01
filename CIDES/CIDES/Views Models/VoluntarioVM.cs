
using System.ComponentModel.DataAnnotations;

namespace CIDES.ViewModels
{
    public class VoluntarioVM
    {
        [Required(ErrorMessage = "Ingrese el DNI.")]
        [RegularExpression(@"^\d{8}$",
            ErrorMessage = "El DNI debe contener exactamente 8 dígitos.")]
        public string DNI { get; set; } = string.Empty;

        [Required(ErrorMessage = "Ingrese los nombres.")]
        [RegularExpression(@"^[a-zA-ZáéíóúÁÉÍÓÚñÑüÜ\s]+$",
            ErrorMessage = "Los nombres solo deben contener letras.")]
        [StringLength(100, ErrorMessage = "Máximo 100 caracteres.")]
        public string Nombres { get; set; } = string.Empty;

        [Required(ErrorMessage = "Ingrese los apellidos.")]
        [RegularExpression(@"^[a-zA-ZáéíóúÁÉÍÓÚñÑüÜ\s]+$",
            ErrorMessage = "Los apellidos solo deben contener letras.")]
        [StringLength(100, ErrorMessage = "Máximo 100 caracteres.")]
        public string Apellidos { get; set; } = string.Empty;

        [Required(ErrorMessage = "Seleccione un rol.")]
        [RegularExpression(@"^(Encargado|Gestor|Ponente)$",
            ErrorMessage = "Seleccione un rol válido.")]
        public string Rol { get; set; } = string.Empty;

        [Required(ErrorMessage = "Ingrese el teléfono.")]
        [RegularExpression(@"^9\d{8}$",
            ErrorMessage = "El teléfono debe tener 9 dígitos y comenzar con 9.")]
        public string Telefono { get; set; } = string.Empty;

        /// <summary>Etiqueta para el tipo de voluntario (Gestor, Ponente, Encargado).</summary>
        public static string TagTipo(string? tipo) => tipo switch
        {
            "Gestor" => "tag tag-ok",
            "Ponente" => "tag tag-info",
            _ => "tag tag-neutral"
        };
    }

}

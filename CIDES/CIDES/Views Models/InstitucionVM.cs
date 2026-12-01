
using System.ComponentModel.DataAnnotations;

namespace CIDES.ViewModels
{
    public class InstitucionVM
    {
        [Required(ErrorMessage = "Ingrese el nombre de la institución.")]
        [StringLength(150, MinimumLength = 3)]
        [RegularExpression(@"^[a-zA-ZáéíóúÁÉÍÓÚñÑüÜ0-9\s.,&-]+$",
            ErrorMessage = "El nombre contiene caracteres no permitidos.")]
        public string Nombre { get; set; } = string.Empty;

        [Required(ErrorMessage = "Ingrese la dirección.")]
        [StringLength(200, MinimumLength = 5)]
        public string Direccion { get; set; } = string.Empty;

        [Required(ErrorMessage = "Ingrese el nombre del director.")]
        [StringLength(100, MinimumLength = 3)]
        [RegularExpression(@"^[a-zA-ZáéíóúÁÉÍÓÚñÑüÜ\s]+$",
            ErrorMessage = "El director solo debe contener letras.")]
        public string Director { get; set; } = string.Empty;

        [Required(ErrorMessage = "Ingrese el teléfono.")]
        [RegularExpression(@"^9\d{8}$",
            ErrorMessage = "Ingrese un celular válido de 9 dígitos que empiece con 9.")]
        public string Telefono { get; set; } = string.Empty;

        [Required(ErrorMessage = "Ingrese el correo.")]
        [EmailAddress(ErrorMessage = "Ingrese un correo válido.")]
        [StringLength(150)]
        public string Correo { get; set; } = string.Empty;
    }
}


using System.ComponentModel.DataAnnotations;

namespace CIDES.ViewModels
{
    public class UsuarioVM
    {
        [Required(ErrorMessage = "Ingrese sus nombres.")]
        [RegularExpression(@"^[a-zA-ZáéíóúÁÉÍÓÚñÑüÜ\s]+$",
            ErrorMessage = "Los nombres solo deben contener letras.")]
        public string Nombres { get; set; } = string.Empty;

        [Required(ErrorMessage = "Ingrese sus apellidos.")]
        [RegularExpression(@"^[a-zA-ZáéíóúÁÉÍÓÚñÑüÜ\s]+$",
            ErrorMessage = "Los apellidos solo deben contener letras.")]
        public string Apellidos { get; set; } = string.Empty;

        [Required(ErrorMessage = "Ingrese su correo.")]
        [RegularExpression(@"^[a-zA-Z0-9]+$",
            ErrorMessage = "El correo solo permite letras y números antes del dominio.")]
        public string Correo { get; set; } = string.Empty;

        [Required(ErrorMessage = "Ingrese una contraseña.")]
        [StringLength(100, MinimumLength = 8,
            ErrorMessage = "La contraseña debe tener mínimo 8 caracteres.")]
        [RegularExpression(@"^(?=.*[A-Za-z])(?=.*\d).+$",
            ErrorMessage = "La contraseña debe contener al menos una letra y un número.")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        [Required(ErrorMessage = "Seleccione un rol.")]
        public string Rol { get; set; } = string.Empty;
    }
}

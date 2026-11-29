using System.ComponentModel.DataAnnotations;

namespace CIDES.ViewModels
{
    public class LoginVM
    {
        [Required(ErrorMessage = "Ingrese su correo")]
        [EmailAddress]
        public string Correo { get; set; } = string.Empty;

        [Required(ErrorMessage = "Ingrese su contraseña")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;
    }
}
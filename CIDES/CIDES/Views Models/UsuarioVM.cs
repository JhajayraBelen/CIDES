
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
        [RegularExpression(@"^[a-zA-Z0-9_]+$",
            ErrorMessage = "El correo solo permite letras, números y guion bajo (_).")]
        public string Correo { get; set; } = string.Empty;

        [Required(ErrorMessage = "Ingrese una contraseña.")]
        [StringLength(100, MinimumLength = 8,
            ErrorMessage = "La contraseña debe tener mínimo 8 caracteres.")]
        [RegularExpression(@"^(?=.*[A-Za-z])(?=.*\d)(?=.*[^A-Za-z0-9]).+$",
            ErrorMessage = "La contraseña debe contener al menos una letra, un número y un carácter especial.")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        [Required(ErrorMessage = "Seleccione un rol.")]
        public string Rol { get; set; } = string.Empty;

        public int? IdVoluntario { get; set; }

        public int? IdInstitucion { get; set; }

        /// <summary>Nombre del rol tal como se muestra en la interfaz.</summary>
        public static string RolVisible(string? rol) => rol switch
        {
            "Administrador" => "Jefa",
            "Coordinador" => "Junta directiva",
            "Encargado" => "Encargado",
            "Ponente" => "Ponente",
            _ => rol ?? ""
        };

        /// <summary>Descripción del rol en el encabezado.</summary>
        public static string RolEncabezado(string? rol) => rol switch
        {
            "Administrador" => "Jefa",
            "Coordinador" => "Junta directiva",
            "Encargado" => "Encargado de institución",
            "Ponente" => "Gestor / ponente",
            _ => rol ?? ""
        };

        public static string TagRol(string? rol) => rol switch
        {
            "Administrador" => "tag tag-ok",
            "Coordinador" => "tag tag-info",
            "Encargado" => "tag tag-neutral",
            "Ponente" => "tag tag-warn",
            _ => "tag"
        };
    }

}

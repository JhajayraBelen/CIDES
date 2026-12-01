using System.ComponentModel.DataAnnotations;

namespace CIDES.ViewModels
{
    public class AlumnoVM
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

        [Range(1, int.MaxValue,
            ErrorMessage = "Seleccione un grado y sección.")]
        public int IdGradoSeccion { get; set; }
    }
}
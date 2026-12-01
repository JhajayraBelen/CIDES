
using System.ComponentModel.DataAnnotations;

namespace CIDES.ViewModels
{
    public class GradoSeccionVM
    {
        [Required(ErrorMessage = "Seleccione el grado.")]
        [RegularExpression(@"^(1°|2°|3°|4°|5°)$",
            ErrorMessage = "Seleccione un grado válido.")]
        public string Grado { get; set; } = string.Empty;

        [Required(ErrorMessage = "Ingrese la sección.")]
        [RegularExpression(@"^[a-zA-ZáéíóúÁÉÍÓÚñÑ]+$",
            ErrorMessage = "La sección solo debe contener letras.")]
        [StringLength(10)]
        public string Seccion { get; set; } = string.Empty;

        [Required(ErrorMessage = "Seleccione una institución.")]
        public int IdInstitucion { get; set; }

        /// <summary>Texto de una sección. Ej.: "1° A".</summary>
        public static string Texto(CIDES.Models.GradoSeccion? g) =>
            g == null ? "—" : $"{g.Grado} {g.Seccion}";
    }

}

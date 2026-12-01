
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CIDES.Models
{
    public class Voluntario
    {
        [Key]
        public int IdVoluntario { get; set; }

        [Required]
        public string DNI { get; set; } = string.Empty;

        [Required]
        public string Nombres { get; set; } = string.Empty;

        [Required]
        public string Apellidos { get; set; } = string.Empty;

        [Required]
        public string Rol { get; set; } = string.Empty;

        [Required]
        public string Telefono { get; set; } = string.Empty;

        public bool Estado { get; set; } = true;
        public int? IdUsuario { get; set; }

        [ForeignKey("IdUsuario")]
        public Usuario? Usuario { get; set; }
    }
}

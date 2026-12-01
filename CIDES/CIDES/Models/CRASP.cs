using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CIDES.Models
{
    public class CRASP
    {
        [Key]
        public int IdCRASP { get; set; }

        [Required]
        public int IdVoluntario { get; set; }

        [ForeignKey("IdVoluntario")]
        public Voluntario? Voluntario { get; set; }

        [Required]
        [StringLength(20)]
        public string EstadoCRASP { get; set; } = "Pendiente";

        public DateTime FechaRegistro { get; set; } = DateTime.Today;

        public DateTime? FechaEntrega { get; set; }

        public DateTime? FechaFirma { get; set; }

        [StringLength(500)]
        public string? RutaArchivo { get; set; }

        public bool Estado { get; set; } = true;
    }
}
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CIDES.Models
{
    public class CartaPresentacion
    {
        [Key]
        public int IdCarta { get; set; }

        [Required]
        public int IdAsignacion { get; set; }

        [ForeignKey("IdAsignacion")]
        public AsignacionVoluntario? Asignacion { get; set; }

        public DateTime FechaGeneracion { get; set; } = DateTime.Now;

        [Required]
        public string Estado { get; set; } = "Generada";

        public DateTime? FechaEnvio { get; set; }

        public DateTime? FechaRecepcion { get; set; }
    }
}
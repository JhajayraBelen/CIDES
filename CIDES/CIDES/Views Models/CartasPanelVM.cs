using CIDES.Models;
using CIDES.Services;

namespace CIDES.ViewModels
{
    /// <summary>P05 · Cartas de presentación.</summary>
    public class CartasPanelVM
    {
        public string Ciclo { get; set; } = string.Empty;
        public bool VerTodas { get; set; }
        public List<CartaPresentacion> Cartas { get; set; } = new();
        public CartaPresentacion? Seleccionada { get; set; }
        public DatosCarta? Datos { get; set; }
        public List<OpcionItem> AsignacionesDisponibles { get; set; } = new();

        /// <summary>Etiqueta de color según el estado de la carta.</summary>
        public static string TagEstado(string? estado) => estado switch
        {
            "Generada" => "tag tag-warn",
            "Enviada" => "tag tag-info",
            "Recibida" => "tag tag-ok",
            _ => "tag"
        };

        /// <summary>Ciclo académico: enero–julio = I, agosto–diciembre = II.</summary>
        public static string CicloDe(DateTime fecha) =>
            $"{fecha.Year}-{(fecha.Month <= 7 ? "I" : "II")}";

        public static DateTime InicioCiclo(DateTime fecha) =>
            fecha.Month <= 7 ? new DateTime(fecha.Year, 1, 1) : new DateTime(fecha.Year, 8, 1);

        private static readonly string[] Meses =
        {
            "enero", "febrero", "marzo", "abril", "mayo", "junio", "julio",
            "agosto", "septiembre", "octubre", "noviembre", "diciembre"
        };

        /// <summary>Ej.: "1 de diciembre de 2026".</summary>
        public static string FechaLarga(DateTime fecha) =>
            $"{fecha.Day} de {Meses[fecha.Month - 1]} de {fecha.Year}";
    }

}

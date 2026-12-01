namespace CIDES.Services
{
    // ===================== Reportes (patrón Strategy) =====================

    /// <summary>Datos tabulares de un reporte, independientes del formato.</summary>
    public class ReporteTabla
    {
        public string Titulo { get; set; } = string.Empty;
        public string Subtitulo { get; set; } = string.Empty;
        public string NombreArchivo { get; set; } = "Reporte";
        public string[] Columnas { get; set; } = Array.Empty<string>();
        public List<string[]> Filas { get; set; } = new();
    }

    /// <summary>
    /// Estrategia de exportación (RF13). Para un formato nuevo basta con
    /// crear otra clase que implemente esta interfaz (principio abierto/cerrado).
    /// </summary>
    public interface IExportadorReporte
    {
        /// <summary>"excel" o "pdf".</summary>
        string Formato { get; }
        string ContentType { get; }
        string Extension { get; }
        byte[] Exportar(ReporteTabla tabla);
    }

    // ===================== Cartas de presentación =====================

    public class DatosCarta
    {
        public DateTime Fecha { get; set; }
        public string Ciudad { get; set; } = "Cajamarca";
        public string Ciclo { get; set; } = string.Empty;
        public string Director { get; set; } = string.Empty;
        public string Institucion { get; set; } = string.Empty;
        public string Direccion { get; set; } = string.Empty;
        public string Voluntario { get; set; } = string.Empty;
        public string DNI { get; set; } = string.Empty;
        public string Rol { get; set; } = string.Empty;
        public string? Seccion { get; set; }
        public string NombreJefa { get; set; } = string.Empty;
    }

    /// <summary>Genera el PDF de la carta (RF09). Separado del registro en BD (SRP).</summary>
    public interface IGeneradorCartaPdf
    {
        byte[] Generar(DatosCarta datos);
    }

    // ===================== Importación de alumnos =====================

    public class FilaAlumnoExcel
    {
        public int Fila { get; set; }
        public string DNI { get; set; } = string.Empty;
        public string Nombres { get; set; } = string.Empty;
        public string Apellidos { get; set; } = string.Empty;
    }

    public class LecturaExcelAlumnos
    {
        public string? ErrorFormato { get; set; }
        public List<FilaAlumnoExcel> Filas { get; set; } = new();
    }

    /// <summary>Lee la plantilla Excel de alumnos (RF05).</summary>
    public interface IImportadorAlumnos
    {
        LecturaExcelAlumnos Leer(Stream archivo);
        byte[] Plantilla();
    }
}

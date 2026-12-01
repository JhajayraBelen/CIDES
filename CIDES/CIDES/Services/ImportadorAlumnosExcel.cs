using ClosedXML.Excel;

namespace CIDES.Services
{
    
    public class ImportadorAlumnosExcel : IImportadorAlumnos
    {
        public LecturaExcelAlumnos Leer(Stream archivo)
        {
            var resultado = new LecturaExcelAlumnos();

            using var workbook = new XLWorkbook(archivo);
            var hoja = workbook.Worksheet(1);

            string dniHeader = hoja.Cell(1, 1).GetString().Trim();
            string nombresHeader = hoja.Cell(1, 2).GetString().Trim();
            string apellidosHeader = hoja.Cell(1, 3).GetString().Trim();

            if (!dniHeader.Equals("DNI", StringComparison.OrdinalIgnoreCase) ||
                !nombresHeader.Equals("Nombres", StringComparison.OrdinalIgnoreCase) ||
                !apellidosHeader.Equals("Apellidos", StringComparison.OrdinalIgnoreCase))
            {
                resultado.ErrorFormato = "Los encabezados deben ser: DNI, Nombres y Apellidos.";
                return resultado;
            }

            var ultimaFila = hoja.LastRowUsed()?.RowNumber() ?? 1;

            if (ultimaFila < 2)
            {
                resultado.ErrorFormato = "El archivo no contiene alumnos.";
                return resultado;
            }

            for (int fila = 2; fila <= ultimaFila; fila++)
            {
                resultado.Filas.Add(new FilaAlumnoExcel
                {
                    Fila = fila,
                    DNI = hoja.Cell(fila, 1).GetFormattedString().Trim(),
                    Nombres = hoja.Cell(fila, 2).GetString().Trim(),
                    Apellidos = hoja.Cell(fila, 3).GetString().Trim()
                });
            }

            return resultado;
        }

        public byte[] Plantilla()
        {
            using var libro = new XLWorkbook();
            var hoja = libro.Worksheets.Add("Alumnos");

            hoja.Cell(1, 1).Value = "DNI";
            hoja.Cell(1, 2).Value = "Nombres";
            hoja.Cell(1, 3).Value = "Apellidos";

            // Ejemplo de llenado (fila 2); el DNI va como texto para conservar ceros iniciales
            hoja.Column(1).Style.NumberFormat.Format = "@";
            hoja.Cell(2, 1).Value = "01234567";
            hoja.Cell(2, 2).Value = "Ana María";
            hoja.Cell(2, 3).Value = "Quispe Rojas";

            var encabezado = hoja.Range(1, 1, 1, 3);
            encabezado.Style.Font.Bold = true;
            encabezado.Style.Fill.BackgroundColor = XLColor.FromHtml("#E4F0E7");

            hoja.Column(1).Width = 14;
            hoja.Column(2).Width = 28;
            hoja.Column(3).Width = 28;

            using var memoria = new MemoryStream();
            libro.SaveAs(memoria);
            return memoria.ToArray();
        }
    }
}

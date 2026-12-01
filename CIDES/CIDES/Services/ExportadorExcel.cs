using ClosedXML.Excel;

namespace CIDES.Services
{
    /// <summary>Estrategia de exportación a Excel (.xlsx) con ClosedXML.</summary>
    public class ExportadorExcel : IExportadorReporte
    {
        public string Formato => "excel";
        public string ContentType => "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
        public string Extension => ".xlsx";

        public byte[] Exportar(ReporteTabla tabla)
        {
            using var libro = new XLWorkbook();
            var nombreHoja = new string(tabla.Titulo
                .Where(ch => !":\\/?*[]".Contains(ch)).ToArray());
            if (nombreHoja.Length > 31) nombreHoja = nombreHoja[..31];
            var hoja = libro.Worksheets.Add(string.IsNullOrWhiteSpace(nombreHoja) ? "Reporte" : nombreHoja);

            int fila = 1;

            hoja.Cell(fila, 1).Value = tabla.Titulo;
            hoja.Cell(fila, 1).Style.Font.Bold = true;
            hoja.Cell(fila, 1).Style.Font.FontSize = 14;
            fila++;

            if (!string.IsNullOrWhiteSpace(tabla.Subtitulo))
            {
                hoja.Cell(fila, 1).Value = tabla.Subtitulo;
                hoja.Cell(fila, 1).Style.Font.FontColor = XLColor.Gray;
                fila++;
            }

            fila++;
            int filaEncabezado = fila;

            for (int c = 0; c < tabla.Columnas.Length; c++)
                hoja.Cell(fila, c + 1).Value = tabla.Columnas[c];

            var encabezado = hoja.Range(fila, 1, fila, Math.Max(1, tabla.Columnas.Length));
            encabezado.Style.Font.Bold = true;
            encabezado.Style.Fill.BackgroundColor = XLColor.FromHtml("#E4F0E7");

            foreach (var registro in tabla.Filas)
            {
                fila++;
                for (int c = 0; c < registro.Length; c++)
                {
                    // Texto explícito: conserva DNI con ceros iniciales
                    hoja.Cell(fila, c + 1).SetValue(registro[c] ?? "");
                }
            }

            hoja.SheetView.FreezeRows(filaEncabezado);
            hoja.Columns().AdjustToContents();

            using var memoria = new MemoryStream();
            libro.SaveAs(memoria);
            return memoria.ToArray();
        }
    }
}

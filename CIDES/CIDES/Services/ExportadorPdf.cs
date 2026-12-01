using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace CIDES.Services
{
    /// <summary>Estrategia de exportación a PDF con QuestPDF.</summary>
    public class ExportadorPdf : IExportadorReporte
    {
        public string Formato => "pdf";
        public string ContentType => "application/pdf";
        public string Extension => ".pdf";

        public byte[] Exportar(ReporteTabla tabla)
        {
            QuestPDF.Settings.License = LicenseType.Community;

            return Document.Create(document =>
            {
                document.Page(page =>
                {
                    page.Size(PageSizes.A4.Landscape());
                    page.Margin(25);
                    page.DefaultTextStyle(x => x.FontSize(9));

                    page.Header().PaddingBottom(10).Column(col =>
                    {
                        col.Item().Text("Gerencia de Sostenibilidad")
                            .FontColor("#2F6B4A").SemiBold().FontSize(10);
                        col.Item().Text(tabla.Titulo.ToUpper()).Bold().FontSize(15);

                        if (!string.IsNullOrWhiteSpace(tabla.Subtitulo))
                            col.Item().Text(tabla.Subtitulo).FontColor(Colors.Grey.Darken1);
                    });

                    page.Content().Table(table =>
                    {
                        table.ColumnsDefinition(columns =>
                        {
                            columns.ConstantColumn(28);
                            for (int i = 0; i < tabla.Columnas.Length; i++)
                                columns.RelativeColumn();
                        });

                        table.Header(header =>
                        {
                            header.Cell().Background("#E4F0E7").Padding(5).Text("N.°").Bold();

                            foreach (var titulo in tabla.Columnas)
                                header.Cell().Background("#E4F0E7").Padding(5).Text(titulo).Bold();
                        });

                        int n = 1;
                        foreach (var fila in tabla.Filas)
                        {
                            table.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2)
                                .Padding(4).Text((n++).ToString());

                            foreach (var valor in fila)
                                table.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2)
                                    .Padding(4).Text(valor ?? "");
                        }
                    });

                    page.Footer().AlignCenter().Text(text =>
                    {
                        text.Span($"Generado el {DateTime.Now:dd/MM/yyyy HH:mm} · Página ");
                        text.CurrentPageNumber();
                        text.Span(" de ");
                        text.TotalPages();
                    });
                });
            }).GeneratePdf();
        }
    }
}

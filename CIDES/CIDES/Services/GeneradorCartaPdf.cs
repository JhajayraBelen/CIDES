using CIDES.ViewModels;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace CIDES.Services
{
    /// <summary>
    /// Plantilla PDF de la carta de presentación (RF09). Registrada como
    /// Singleton en Program.cs: una sola instancia de la plantilla.
    /// </summary>
    public class GeneradorCartaPdf : IGeneradorCartaPdf
    {
        public byte[] Generar(DatosCarta d)
        {
            QuestPDF.Settings.License = LicenseType.Community;

            string fecha = $"{d.Ciudad}, {CartasPanelVM.FechaLarga(d.Fecha)}";

            return Document.Create(document =>
            {
                document.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(60);
                    page.DefaultTextStyle(x => x.FontSize(11.5f).LineHeight(1.4f));

                    page.Header().PaddingBottom(25).Row(row =>
                    {
                        row.RelativeItem().Text("Gerencia de Sostenibilidad")
                            .FontColor("#2F6B4A").Bold().FontSize(13);
                    });

                    page.Content().Column(column =>
                    {
                        column.Spacing(14);

                        column.Item().AlignRight().Text(fecha);

                        column.Item().PaddingTop(10).Column(c =>
                        {
                            c.Item().Text("Señor(a)");
                            c.Item().Text(d.Director).Bold();
                            c.Item().Text("Director(a) de la " + d.Institucion).Bold();
                            if (!string.IsNullOrWhiteSpace(d.Direccion))
                                c.Item().Text(d.Direccion);
                            c.Item().Text("Presente.-");
                        });

                        column.Item().Text("Asunto: Carta de presentación").Bold();

                        column.Item().Text("De nuestra consideración:");

                        column.Item().Text(text =>
                        {
                            text.Justify();
                            text.Span("Por medio de la presente, la Gerencia de Sostenibilidad presenta a ");
                            text.Span(d.Voluntario).Bold();
                            text.Span(", identificado(a) con DNI ");
                            text.Span(d.DNI).Bold();
                            text.Span(", quien participará como ");
                            text.Span(d.Rol.ToLower()).Bold();
                            text.Span(" en los talleres y programas de emprendimiento que se desarrollarán con los estudiantes de su institución");
                            if (!string.IsNullOrWhiteSpace(d.Seccion))
                            {
                                text.Span(", en el grado y sección ");
                                text.Span(d.Seccion).Bold();
                            }
                            text.Span($", durante el ciclo {d.Ciclo}.");
                        });

                        column.Item().Text(
                            "Agradecemos de antemano las facilidades brindadas para el desarrollo " +
                            "de sus actividades y el cumplimiento de los objetivos establecidos.")
                            .Justify();

                        column.Item().PaddingTop(60).Column(c =>
                        {
                            c.Item().Text("Atentamente,");
                            c.Item().PaddingTop(45).Width(220).BorderTop(0.8f).PaddingTop(4)
                                .Text(d.NombreJefa).Bold();
                            c.Item().Text("Jefa de la Gerencia de Sostenibilidad");
                        });
                    });
                });
            }).GeneratePdf();
        }
    }
}

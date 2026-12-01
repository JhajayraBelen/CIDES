using CIDES.Data;
using CIDES.Models;
using CIDES.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ClosedXML.Excel;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace CIDES.Controllers
{
    [Authorize(Roles = "Administrador,Coordinador")]
    public class ReporteController : Controller
    {
        private readonly AppDbContext _context;

        public ReporteController(AppDbContext context)
        {
            _context = context;
        }
        public IActionResult Index()
        {
            return View();
        }

        public async Task<IActionResult> Horas()
        {
            var voluntarios = await _context.Voluntarios
                .Where(v => v.Estado)
                .OrderBy(v => v.Apellidos)
                .ToListAsync();

            var asistencias = await _context.Asistencias
                .Where(a =>
                    a.Estado &&
                    a.HoraEntrada.HasValue &&
                    a.HoraSalida.HasValue)
                .Include(a => a.Horario!)
                    .ThenInclude(h => h.Asignacion!)
                        .ThenInclude(asig => asig.Voluntario)
                .ToListAsync();

            var resultado = voluntarios.Select(v =>
            {
                var registros = asistencias
                    .Where(a =>
                        a.Horario!.Asignacion!.IdVoluntario == v.IdVoluntario)
                    .ToList();

                double horas = registros.Sum(a =>
                    (a.HoraSalida!.Value - a.HoraEntrada!.Value).TotalHours);

                return new HorasVoluntarioVM
                {
                    IdVoluntario = v.IdVoluntario,
                    Nombres = v.Nombres,
                    Apellidos = v.Apellidos,
                    TotalAsistencias = registros.Count,
                    TotalHoras = Math.Round(horas, 2)
                };
            }).ToList();

            return View(resultado);
        }
        // EXPORTAR ALUMNOS A EXCEL
        public async Task<IActionResult> ExcelAlumnos()
        {
            var alumnos = await _context.Alumnos
                .Where(a => a.Estado)
                .Include(a => a.GradoSeccion!)
                    .ThenInclude(g => g.Institucion)
                .OrderBy(a => a.Apellidos)
                .ToListAsync();

            using var libro = new XLWorkbook();
            var hoja = libro.Worksheets.Add("Alumnos");

            hoja.Cell(1, 1).Value = "DNI";
            hoja.Cell(1, 2).Value = "Nombres";
            hoja.Cell(1, 3).Value = "Apellidos";
            hoja.Cell(1, 4).Value = "Grado";
            hoja.Cell(1, 5).Value = "Sección";
            hoja.Cell(1, 6).Value = "Institución";

            for (int i = 0; i < alumnos.Count; i++)
            {
                var a = alumnos[i];
                int fila = i + 2;

                hoja.Cell(fila, 1).Value = a.DNI;
                hoja.Cell(fila, 2).Value = a.Nombres;
                hoja.Cell(fila, 3).Value = a.Apellidos;
                hoja.Cell(fila, 4).Value = a.GradoSeccion?.Grado;
                hoja.Cell(fila, 5).Value = a.GradoSeccion?.Seccion;
                hoja.Cell(fila, 6).Value = a.GradoSeccion?.Institucion?.Nombre;
            }

            hoja.Range(1, 1, 1, 6).Style.Font.Bold = true;
            hoja.Columns().AdjustToContents();

            using var memoria = new MemoryStream();
            libro.SaveAs(memoria);

            return File(
                memoria.ToArray(),
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                "Reporte_Alumnos.xlsx");
        }

        // EXPORTAR HORARIOS A EXCEL
        public async Task<IActionResult> ExcelHorarios()
        {
            var horarios = await _context.Horarios
                .Where(h => h.Estado && h.Asignacion!.Estado)
                .Include(h => h.Asignacion!)
                    .ThenInclude(a => a.Voluntario)
                .Include(h => h.Asignacion!)
                    .ThenInclude(a => a.Institucion)
                .OrderBy(h => h.DiaSemana)
                .ThenBy(h => h.HoraInicio)
                .ToListAsync();

            using var libro = new XLWorkbook();
            var hoja = libro.Worksheets.Add("Horarios");

            hoja.Cell(1, 1).Value = "Voluntario";
            hoja.Cell(1, 2).Value = "Institución";
            hoja.Cell(1, 3).Value = "Día";
            hoja.Cell(1, 4).Value = "Hora de inicio";
            hoja.Cell(1, 5).Value = "Hora de fin";

            for (int i = 0; i < horarios.Count; i++)
            {
                var h = horarios[i];
                int fila = i + 2;

                hoja.Cell(fila, 1).Value =
                    $"{h.Asignacion?.Voluntario?.Apellidos}, {h.Asignacion?.Voluntario?.Nombres}";
                hoja.Cell(fila, 2).Value = h.Asignacion?.Institucion?.Nombre;
                hoja.Cell(fila, 3).Value = h.DiaSemana;
                hoja.Cell(fila, 4).Value = h.HoraInicio.ToString(@"hh\:mm");
                hoja.Cell(fila, 5).Value = h.HoraFin.ToString(@"hh\:mm");
            }

            hoja.Range(1, 1, 1, 5).Style.Font.Bold = true;
            hoja.Columns().AdjustToContents();

            using var memoria = new MemoryStream();
            libro.SaveAs(memoria);

            return File(
                memoria.ToArray(),
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                "Reporte_Horarios.xlsx");
        }

        // EXPORTAR ASISTENCIAS A EXCEL
        public async Task<IActionResult> ExcelAsistencias()
        {
            var asistencias = await _context.Asistencias
                .Where(a => a.Estado)
                .Include(a => a.Horario!)
                    .ThenInclude(h => h.Asignacion!)
                        .ThenInclude(asig => asig.Voluntario)
                .Include(a => a.Horario!)
                    .ThenInclude(h => h.Asignacion!)
                        .ThenInclude(asig => asig.Institucion)
                .OrderByDescending(a => a.Fecha)
                .ToListAsync();

            using var libro = new XLWorkbook();
            var hoja = libro.Worksheets.Add("Asistencias");

            hoja.Cell(1, 1).Value = "Voluntario";
            hoja.Cell(1, 2).Value = "Institución";
            hoja.Cell(1, 3).Value = "Fecha";
            hoja.Cell(1, 4).Value = "Hora de entrada";
            hoja.Cell(1, 5).Value = "Hora de salida";

            for (int i = 0; i < asistencias.Count; i++)
            {
                var a = asistencias[i];
                int fila = i + 2;

                hoja.Cell(fila, 1).Value =
                    $"{a.Horario?.Asignacion?.Voluntario?.Apellidos}, {a.Horario?.Asignacion?.Voluntario?.Nombres}";
                hoja.Cell(fila, 2).Value = a.Horario?.Asignacion?.Institucion?.Nombre;
                hoja.Cell(fila, 3).Value = a.Fecha.ToString("dd/MM/yyyy");
                hoja.Cell(fila, 4).Value = a.HoraEntrada?.ToString("HH:mm") ?? "Sin registro";
                hoja.Cell(fila, 5).Value = a.HoraSalida?.ToString("HH:mm") ?? "Sin registro";
            }

            hoja.Range(1, 1, 1, 5).Style.Font.Bold = true;
            hoja.Columns().AdjustToContents();

            using var memoria = new MemoryStream();
            libro.SaveAs(memoria);

            return File(
                memoria.ToArray(),
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                "Reporte_Asistencias.xlsx");
        }
        public async Task<IActionResult> PdfAlumnos()
        {
            var alumnos = await _context.Alumnos
                .Include(a => a.GradoSeccion!)
                    .ThenInclude(g => g.Institucion)
                .Where(a => a.Estado)
                .OrderBy(a => a.Apellidos)
                .ToListAsync();

            var pdf = Document.Create(document =>
            {
                document.Page(page =>
                {
                    page.Size(PageSizes.A4.Landscape());
                    page.Margin(25);

                    page.Header().Text("REPORTE DE ALUMNOS")
                        .Bold().FontSize(18);

                    page.Content().Table(table =>
                    {
                        table.ColumnsDefinition(columns =>
                        {
                            for (int i = 0; i < 6; i++)
                                columns.RelativeColumn();
                        });

                        table.Header(header =>
                        {
                            string[] titulos =
                            {
                        "DNI", "Nombres", "Apellidos",
                        "Grado", "Sección", "Institución"
                    };

                            foreach (var titulo in titulos)
                                header.Cell().Background(Colors.Grey.Lighten2)
                                    .Padding(5).Text(titulo).Bold();
                        });

                        foreach (var a in alumnos)
                        {
                            table.Cell().Padding(4).Text(a.DNI);
                            table.Cell().Padding(4).Text(a.Nombres);
                            table.Cell().Padding(4).Text(a.Apellidos);
                            table.Cell().Padding(4).Text(a.GradoSeccion?.Grado ?? "");
                            table.Cell().Padding(4).Text(a.GradoSeccion?.Seccion ?? "");
                            table.Cell().Padding(4).Text(a.GradoSeccion?.Institucion?.Nombre ?? "");
                        }
                    });

                    page.Footer().AlignCenter()
                        .Text(text =>
                        {
                            text.Span("Página ");
                            text.CurrentPageNumber();
                            text.Span(" de ");
                            text.TotalPages();
                        });
                });
            });

            return File(pdf.GeneratePdf(), "application/pdf", "ReporteAlumnos.pdf");
        }
        public async Task<IActionResult> PdfHorarios()
        {
            var horarios = await _context.Horarios
                .Include(h => h.Asignacion!)
                    .ThenInclude(a => a.Voluntario)
                .Include(h => h.Asignacion!)
                    .ThenInclude(a => a.Institucion)
                .Where(h => h.Estado && h.Asignacion!.Estado)
                .OrderBy(h => h.DiaSemana)
                .ThenBy(h => h.HoraInicio)
                .ToListAsync();

            var pdf = Document.Create(document =>
            {
                document.Page(page =>
                {
                    page.Size(PageSizes.A4.Landscape());
                    page.Margin(25);

                    page.Header().Text("REPORTE DE HORARIOS")
                        .Bold().FontSize(18);

                    page.Content().Table(table =>
                    {
                        table.ColumnsDefinition(columns =>
                        {
                            for (int i = 0; i < 7; i++)
                                columns.RelativeColumn();
                        });

                        table.Header(header =>
                        {
                            string[] titulos =
                            {
                        "Voluntario", "DNI", "Rol", "Institución",
                        "Día", "Hora inicio", "Hora fin"
                    };

                            foreach (var titulo in titulos)
                                header.Cell().Background(Colors.Grey.Lighten2)
                                    .Padding(5).Text(titulo).Bold();
                        });

                        foreach (var h in horarios)
                        {
                            var v = h.Asignacion?.Voluntario;

                            table.Cell().Padding(4).Text($"{v?.Apellidos}, {v?.Nombres}");
                            table.Cell().Padding(4).Text(v?.DNI ?? "");
                            table.Cell().Padding(4).Text(v?.Rol ?? "");
                            table.Cell().Padding(4).Text(h.Asignacion?.Institucion?.Nombre ?? "");
                            table.Cell().Padding(4).Text(h.DiaSemana);
                            table.Cell().Padding(4).Text(h.HoraInicio.ToString(@"hh\:mm"));
                            table.Cell().Padding(4).Text(h.HoraFin.ToString(@"hh\:mm"));
                        }
                    });

                    page.Footer().AlignCenter()
                        .Text(text =>
                        {
                            text.Span("Página ");
                            text.CurrentPageNumber();
                            text.Span(" de ");
                            text.TotalPages();
                        });
                });
            });

            return File(pdf.GeneratePdf(), "application/pdf", "ReporteHorarios.pdf");
        }
        public async Task<IActionResult> PdfAsistencias()
        {
            var asistencias = await _context.Asistencias
                .Include(a => a.Horario!)
                    .ThenInclude(h => h.Asignacion!)
                        .ThenInclude(asig => asig.Voluntario)
                .Include(a => a.Horario!)
                    .ThenInclude(h => h.Asignacion!)
                        .ThenInclude(asig => asig.Institucion)
                .Where(a => a.Estado)
                .OrderByDescending(a => a.Fecha)
                .ToListAsync();

            var pdf = Document.Create(document =>
            {
                document.Page(page =>
                {
                    page.Size(PageSizes.A4.Landscape());
                    page.Margin(25);

                    page.Header().Text("REPORTE DE ASISTENCIAS")
                        .Bold().FontSize(18);

                    page.Content().Table(table =>
                    {
                        table.ColumnsDefinition(columns =>
                        {
                            for (int i = 0; i < 6; i++)
                                columns.RelativeColumn();
                        });

                        table.Header(header =>
                        {
                            string[] titulos =
                            {
                        "Voluntario", "DNI", "Institución",
                        "Fecha", "Entrada", "Salida"
                    };

                            foreach (var titulo in titulos)
                                header.Cell().Background(Colors.Grey.Lighten2)
                                    .Padding(5).Text(titulo).Bold();
                        });

                        foreach (var a in asistencias)
                        {
                            var v = a.Horario?.Asignacion?.Voluntario;

                            table.Cell().Padding(4).Text($"{v?.Apellidos}, {v?.Nombres}");
                            table.Cell().Padding(4).Text(v?.DNI ?? "");
                            table.Cell().Padding(4).Text(a.Horario?.Asignacion?.Institucion?.Nombre ?? "");
                            table.Cell().Padding(4).Text(a.Fecha.ToString("dd/MM/yyyy"));
                            table.Cell().Padding(4).Text(a.HoraEntrada?.ToString("HH:mm") ?? "Pendiente");
                            table.Cell().Padding(4).Text(a.HoraSalida?.ToString("HH:mm") ?? "Pendiente");
                        }
                    });

                    page.Footer().AlignCenter()
                        .Text(text =>
                        {
                            text.Span("Página ");
                            text.CurrentPageNumber();
                            text.Span(" de ");
                            text.TotalPages();
                        });
                });
            });

            return File(pdf.GeneratePdf(), "application/pdf", "ReporteAsistencias.pdf");
        }
    }
}
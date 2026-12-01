using CIDES.Data;
using CIDES.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace CIDES.Controllers
{
    [Authorize(Roles = "Administrador,Coordinador")]
    public class CartaController : Controller
    {
        private readonly AppDbContext _context;

        public CartaController(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var asignaciones = await _context.AsignacionesVoluntarios
                .Include(a => a.Voluntario)
                .Include(a => a.Institucion)
                .Include(a => a.GradoSeccion)
                .Where(a => a.Estado && a.Voluntario!.Estado)
                .ToListAsync();

            return View(asignaciones);
        }

        [HttpGet]
        public async Task<IActionResult> Generar(int id)
        {
            var asignacion = await _context.AsignacionesVoluntarios
                .Include(a => a.Voluntario)
                .Include(a => a.Institucion)
                .Include(a => a.GradoSeccion)
                .FirstOrDefaultAsync(a =>
                    a.IdAsignacion == id &&
                    a.Estado &&
                    a.Voluntario!.Estado &&
                    a.Institucion!.Estado);

            if (asignacion == null)
                return NotFound();

            var carta = new CartaPresentacion
            {
                IdAsignacion = asignacion.IdAsignacion,
                FechaGeneracion = DateTime.Now,
                Estado = "Generada"
            };

            _context.CartasPresentacion.Add(carta);
            await _context.SaveChangesAsync();

            QuestPDF.Settings.License = LicenseType.Community;

            var voluntario = asignacion.Voluntario!;
            var institucion = asignacion.Institucion!;

            byte[] pdf = Document.Create(document =>
            {
                document.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(60);
                    page.DefaultTextStyle(x => x.FontSize(12));

                    page.Content().Column(column =>
                    {
                        column.Spacing(20);

                        column.Item().AlignRight()
                            .Text($"Fecha: {DateTime.Now:dd/MM/yyyy}");

                        column.Item().AlignCenter()
                            .Text("CARTA DE PRESENTACIÓN")
                            .Bold()
                            .FontSize(16);

                        column.Item().Text("Señor(a):")
                            .Bold();

                        column.Item().Text(institucion.Director)
                            .Bold();

                        column.Item().Text(institucion.Nombre)
                            .Bold();

                        column.Item().Text("Presente.-");

                        column.Item().Text(text =>
                        {
                            text.Span("De nuestra consideración:\n\n");

                            text.Span("Por medio de la presente, se presenta a ");

                            text.Span(
                                $"{voluntario.Nombres} {voluntario.Apellidos}")
                                .Bold();

                            text.Span(", identificado(a) con DNI ");

                            text.Span(voluntario.DNI).Bold();

                            text.Span(", quien desempeñará funciones como ");

                            text.Span(voluntario.Rol).Bold();

                            text.Span(" en nuestra institución.");
                        });

                        if (asignacion.GradoSeccion != null)
                        {
                            column.Item().Text(
                                $"El voluntario realizará sus actividades " +
                                $"en el grado {asignacion.GradoSeccion.Grado}, " +
                                $"sección {asignacion.GradoSeccion.Seccion}.");
                        }

                        column.Item().Text(
                            "Agradecemos las facilidades brindadas para el " +
                            "desarrollo de sus actividades y el cumplimiento " +
                            "de los objetivos establecidos.");

                        column.Item().Text(
                            "Atentamente,\n\n\n\n" +
                            "________________________________\n" +
                            "Coordinación CIDES");
                    });
                });
            }).GeneratePdf();

            string nombreArchivo =
                $"Carta_{voluntario.Apellidos}_{voluntario.Nombres}.pdf";

            return File(pdf, "application/pdf", nombreArchivo);
        }
        public async Task<IActionResult> Seguimiento()
        {
            var cartas = await _context.CartasPresentacion
                .Include(c => c.Asignacion!)
                    .ThenInclude(a => a.Voluntario)
                .Include(c => c.Asignacion!)
                    .ThenInclude(a => a.Institucion)
                .Include(c => c.Asignacion!)
                    .ThenInclude(a => a.GradoSeccion)
                .OrderByDescending(c => c.FechaGeneracion)
                .ToListAsync();

            return View(cartas);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ActualizarEstado(int id, string estado)
        {
            var carta = await _context.CartasPresentacion
                .FindAsync(id);

            if (carta == null)
                return NotFound();

            if (estado != "Generada" &&
                estado != "Enviada" &&
                estado != "Recibida")
            {
                return BadRequest();
            }

            carta.Estado = estado;

            if (estado == "Enviada" || estado == "Recibida")
            {
                carta.FechaEnvio ??= DateTime.Now;
            }

            if (estado == "Recibida")
            {
                carta.FechaRecepcion ??= DateTime.Now;
            }

            await _context.SaveChangesAsync();

            TempData["Mensaje"] = "Estado de la carta actualizado correctamente.";

            return RedirectToAction(nameof(Seguimiento));
        }
    }
}
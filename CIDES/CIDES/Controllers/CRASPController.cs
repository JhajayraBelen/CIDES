using CIDES.Data;
using CIDES.Models;
using CIDES.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace CIDES.Controllers
{
    [Authorize(Roles = "Administrador,Coordinador")]
    public class CRASPController : Controller
    {
        private readonly AppDbContext _context;
        private readonly IWebHostEnvironment _environment;

        public CRASPController(
            AppDbContext context,
            IWebHostEnvironment environment)
        {
            _context = context;
            _environment = environment;
        }

        private async Task CargarVoluntarios()
        {
            ViewBag.Voluntarios = new SelectList(
                await _context.Voluntarios
                    .Where(v => v.Estado)
                    .OrderBy(v => v.Apellidos)
                    .Select(v => new
                    {
                        v.IdVoluntario,
                        Nombre = v.Apellidos + ", " + v.Nombres
                    })
                    .ToListAsync(),
                "IdVoluntario",
                "Nombre");
        }

        public async Task<IActionResult> Index()
        {
            var registros = await _context.CRASPs
                .Include(c => c.Voluntario)
                .Where(c => c.Estado)
                .OrderByDescending(c => c.FechaRegistro)
                .ToListAsync();

            return View(registros);
        }

        public async Task<IActionResult> Create()
        {
            await CargarVoluntarios();
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CRASPVM vm)
        {
            if (vm.Archivo != null)
            {
                var extension = Path.GetExtension(vm.Archivo.FileName)
                    .ToLowerInvariant();

                if (extension != ".pdf")
                    ModelState.AddModelError(
                        "Archivo", "Solo se permiten archivos PDF.");

                if (vm.Archivo.Length > 5 * 1024 * 1024)
                    ModelState.AddModelError(
                        "Archivo", "El archivo no puede superar los 5 MB.");
            }

            bool voluntarioExiste = await _context.Voluntarios
                .AnyAsync(v => v.IdVoluntario == vm.IdVoluntario && v.Estado);

            if (!voluntarioExiste)
                ModelState.AddModelError(
                    "IdVoluntario", "Seleccione un voluntario válido.");

            bool yaExiste = await _context.CRASPs
                .AnyAsync(c =>
                    c.IdVoluntario == vm.IdVoluntario &&
                    c.Estado);

            if (yaExiste)
                ModelState.AddModelError(
                    "IdVoluntario",
                    "Este voluntario ya tiene un CRASP registrado.");

            if (!ModelState.IsValid)
            {
                await CargarVoluntarios();
                return View(vm);
            }

            string? rutaArchivo = null;

            if (vm.Archivo != null)
            {
                string carpeta = Path.Combine(
                    _environment.WebRootPath, "documentos", "crasp");

                Directory.CreateDirectory(carpeta);

                string nombreArchivo = $"{Guid.NewGuid()}.pdf";

                string rutaCompleta = Path.Combine(carpeta, nombreArchivo);

                using (var stream = new FileStream(rutaCompleta, FileMode.Create))
                {
                    await vm.Archivo.CopyToAsync(stream);
                }

                rutaArchivo = "/documentos/crasp/" + nombreArchivo;
            }

            var crasp = new CRASP
            {
                IdVoluntario = vm.IdVoluntario,
                EstadoCRASP = "Pendiente",
                FechaRegistro = DateTime.Today,
                RutaArchivo = rutaArchivo,
                Estado = true
            };

            _context.CRASPs.Add(crasp);
            await _context.SaveChangesAsync();

            TempData["Mensaje"] = "CRASP registrado correctamente.";

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CambiarEstado(int id, string nuevoEstado)
        {
            var crasp = await _context.CRASPs
                .FirstOrDefaultAsync(c => c.IdCRASP == id && c.Estado);

            if (crasp == null)
                return NotFound();

            if (crasp.EstadoCRASP == "Pendiente" &&
                nuevoEstado == "Entregado")
            {
                crasp.EstadoCRASP = "Entregado";
                crasp.FechaEntrega = DateTime.Today;
            }
            else if (crasp.EstadoCRASP == "Entregado" &&
                     nuevoEstado == "Firmado")
            {
                crasp.EstadoCRASP = "Firmado";
                crasp.FechaFirma = DateTime.Today;
            }
            else
            {
                TempData["Error"] = "El cambio de estado no es válido.";
                return RedirectToAction(nameof(Index));
            }

            await _context.SaveChangesAsync();

            TempData["Mensaje"] = "Estado actualizado correctamente.";

            return RedirectToAction(nameof(Index));
        }
    }
}
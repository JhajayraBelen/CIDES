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

        // P06 · Seguimiento de CRASP
        public async Task<IActionResult> Index(string? estado, string? buscar)
        {
            var todos = await _context.CRASPs
                .Include(c => c.Voluntario)
                .Where(c => c.Estado)
                .ToListAsync();

            var asignaciones = await _context.AsignacionesVoluntarios
                .Include(a => a.Institucion)
                .Where(a => a.Estado)
                .ToListAsync();

            var filtrados = todos.AsEnumerable();

            if (!string.IsNullOrWhiteSpace(estado))
                filtrados = filtrados.Where(c => c.EstadoCRASP == estado);

            if (!string.IsNullOrWhiteSpace(buscar))
            {
                var texto = buscar.Trim().ToLower();
                filtrados = filtrados.Where(c =>
                    c.Voluntario != null &&
                    (c.Voluntario.DNI.Contains(texto) ||
                     (c.Voluntario.Nombres + " " + c.Voluntario.Apellidos).ToLower().Contains(texto)));
            }

            var idsConCRASP = todos.Select(c => c.IdVoluntario).ToHashSet();

            var vm = new CRASPPanelVM
            {
                Estado = estado,
                Buscar = buscar,
                Pendientes = todos.Count(c => c.EstadoCRASP == "Pendiente"),
                Entregados = todos.Count(c => c.EstadoCRASP == "Entregado"),
                Firmados = todos.Count(c => c.EstadoCRASP == "Firmado"),
                VoluntariosSinCRASP = await _context.Voluntarios
                    .CountAsync(v => v.Estado && !_context.CRASPs.Any(c => c.Estado && c.IdVoluntario == v.IdVoluntario)),
                Filas = filtrados
                    .OrderBy(c => c.EstadoCRASP == "Pendiente" ? 0 : c.EstadoCRASP == "Entregado" ? 1 : 2)
                    .ThenBy(c => c.Voluntario?.Apellidos)
                    .Select(c => new CRASPFilaItem
                    {
                        Registro = c,
                        Institucion = string.Join(", ", asignaciones
                            .Where(a => a.IdVoluntario == c.IdVoluntario)
                            .Select(a => a.Institucion?.Nombre)
                            .Distinct())
                    })
                    .ToList()
            };

            return View(vm);
        }

        /// <summary>Registra un CRASP pendiente para cada voluntario activo que aún no tiene uno.</summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CrearPendientes()
        {
            var sinCRASP = await _context.Voluntarios
                .Where(v => v.Estado && !_context.CRASPs.Any(c => c.Estado && c.IdVoluntario == v.IdVoluntario))
                .Select(v => v.IdVoluntario)
                .ToListAsync();

            foreach (var id in sinCRASP)
            {
                _context.CRASPs.Add(new CRASP
                {
                    IdVoluntario = id,
                    EstadoCRASP = "Pendiente",
                    FechaRegistro = DateTime.Today,
                    Estado = true
                });
            }

            await _context.SaveChangesAsync();

            TempData["Mensaje"] = sinCRASP.Count == 0
                ? "Todos los voluntarios activos ya tienen CRASP."
                : $"Se registraron {sinCRASP.Count} CRASP pendientes.";

            return RedirectToAction(nameof(Index));
        }

        /// <summary>Adjunta el documento firmado por el voluntario: Pendiente → Entregado.</summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Adjuntar(int id, IFormFile? archivo)
        {
            var crasp = await _context.CRASPs
                .FirstOrDefaultAsync(c => c.IdCRASP == id && c.Estado);

            if (crasp == null)
                return NotFound();

            var error = ValidarArchivo(archivo, obligatorio: true);
            if (error != null)
            {
                TempData["Error"] = error;
                return RedirectToAction(nameof(Index));
            }

            crasp.RutaArchivo = await GuardarArchivoAsync(archivo!);

            if (crasp.EstadoCRASP == "Pendiente")
            {
                crasp.EstadoCRASP = "Entregado";
                crasp.FechaEntrega = DateTime.Today;
            }

            await _context.SaveChangesAsync();

            TempData["Mensaje"] = "Documento adjuntado. El CRASP queda como entregado.";
            return RedirectToAction(nameof(Index));
        }

        private static string? ValidarArchivo(IFormFile? archivo, bool obligatorio)
        {
            if (archivo == null || archivo.Length == 0)
                return obligatorio ? "Seleccione el documento CRASP en PDF." : null;

            if (Path.GetExtension(archivo.FileName).ToLowerInvariant() != ".pdf")
                return "Solo se permiten archivos PDF.";

            if (archivo.Length > 5 * 1024 * 1024)
                return "El archivo no puede superar los 5 MB.";

            return null;
        }

        private async Task<string> GuardarArchivoAsync(IFormFile archivo)
        {
            string carpeta = Path.Combine(_environment.WebRootPath, "documentos", "crasp");
            Directory.CreateDirectory(carpeta);

            string nombreArchivo = $"{Guid.NewGuid()}.pdf";
            string rutaCompleta = Path.Combine(carpeta, nombreArchivo);

            using (var stream = new FileStream(rutaCompleta, FileMode.Create))
            {
                await archivo.CopyToAsync(stream);
            }

            return "/documentos/crasp/" + nombreArchivo;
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
            var errorArchivo = ValidarArchivo(vm.Archivo, obligatorio: false);
            if (errorArchivo != null)
                ModelState.AddModelError("Archivo", errorArchivo);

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

            string? rutaArchivo = vm.Archivo != null && vm.Archivo.Length > 0
                ? await GuardarArchivoAsync(vm.Archivo)
                : null;

            var crasp = new CRASP
            {
                IdVoluntario = vm.IdVoluntario,
                EstadoCRASP = rutaArchivo != null ? "Entregado" : "Pendiente",
                FechaRegistro = DateTime.Today,
                FechaEntrega = rutaArchivo != null ? DateTime.Today : null,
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
                nuevoEstado == "Entregado" &&
                !string.IsNullOrEmpty(crasp.RutaArchivo))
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
                TempData["Error"] = crasp.EstadoCRASP == "Pendiente"
                    ? "Adjunte primero el documento CRASP para marcarlo como entregado."
                    : "El cambio de estado no es válido.";
                return RedirectToAction(nameof(Index));
            }

            await _context.SaveChangesAsync();

            TempData["Mensaje"] = crasp.EstadoCRASP == "Firmado"
                ? "CRASP marcado como firmado."
                : "Estado actualizado correctamente.";

            return RedirectToAction(nameof(Index));
        }
    }
}
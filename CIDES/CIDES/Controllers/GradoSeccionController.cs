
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
    public class GradoSeccionController : Controller
    {
        private readonly AppDbContext _context;

        public GradoSeccionController(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index(int? idInstitucion)
        {
            var consulta = _context.GradosSecciones
                .Include(g => g.Institucion)
                .AsQueryable();

            if (idInstitucion.HasValue)
                consulta = consulta.Where(g => g.IdInstitucion == idInstitucion.Value);

            var lista = await consulta.ToListAsync();

            ViewBag.IdInstitucion = idInstitucion;
            ViewBag.NombreInstitucion = idInstitucion.HasValue
                ? lista.FirstOrDefault()?.Institucion?.Nombre
                  ?? (await _context.Instituciones.FindAsync(idInstitucion.Value))?.Nombre
                : null;

            return View(lista
                .OrderBy(g => g.Institucion?.Nombre)
                .ThenBy(g => g.Grado)
                .ThenBy(g => g.Seccion)
                .ToList());
        }

        public async Task<IActionResult> Create(int? idInstitucion)
        {
            await CargarInstituciones(idInstitucion);
            CargarGrados();

            return View(new GradoSeccionVM { IdInstitucion = idInstitucion ?? 0 });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(GradoSeccionVM modelo)
        {
            if (!ModelState.IsValid)
            {
                await CargarInstituciones(modelo.IdInstitucion);
                CargarGrados(modelo.Grado);

                return View(modelo);
            }

            var existeInstitucion = await _context.Instituciones
                .AnyAsync(i => i.IdInstitucion == modelo.IdInstitucion && i.Estado);

            if (!existeInstitucion)
            {
                ModelState.AddModelError(
                    "IdInstitucion",
                    "Seleccione una institución válida.");

                await CargarInstituciones(modelo.IdInstitucion);
                CargarGrados(modelo.Grado);

                return View(modelo);
            }

            var grado = modelo.Grado.Trim();
            var seccion = modelo.Seccion.Trim().ToUpper();

            var duplicado = await _context.GradosSecciones.AnyAsync(g =>
                g.IdInstitucion == modelo.IdInstitucion &&
                g.Grado == grado &&
                g.Seccion == seccion);

            if (duplicado)
            {
                ModelState.AddModelError(
                    "",
                    "Este grado y sección ya existen en la institución.");

                await CargarInstituciones(modelo.IdInstitucion);
                CargarGrados(modelo.Grado);

                return View(modelo);
            }

            var nuevo = new GradoSeccion
            {
                Grado = grado,
                Seccion = seccion,
                IdInstitucion = modelo.IdInstitucion,
                Estado = true
            };

            _context.GradosSecciones.Add(nuevo);
            await _context.SaveChangesAsync();

            TempData["Mensaje"] =
                "Grado y sección registrados correctamente.";

            return RedirectToAction("Index", "Institucion",
                new { id = nuevo.IdInstitucion, idGradoSeccion = nuevo.IdGradoSeccion });
        }

        public async Task<IActionResult> Edit(int id)
        {
            var grado = await _context.GradosSecciones.FindAsync(id);

            if (grado == null)
                return NotFound();

            var modelo = new GradoSeccionVM
            {
                Grado = grado.Grado,
                Seccion = grado.Seccion,
                IdInstitucion = grado.IdInstitucion
            };

            ViewBag.IdGradoSeccion = id;

            await CargarInstituciones(grado.IdInstitucion);
            CargarGrados(grado.Grado);

            return View(modelo);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, GradoSeccionVM modelo)
        {
            if (!ModelState.IsValid)
            {
                ViewBag.IdGradoSeccion = id;

                await CargarInstituciones(modelo.IdInstitucion);
                CargarGrados(modelo.Grado);

                return View(modelo);
            }

            var grado = await _context.GradosSecciones.FindAsync(id);

            if (grado == null)
                return NotFound();

            var existeInstitucion = await _context.Instituciones
                .AnyAsync(i => i.IdInstitucion == modelo.IdInstitucion && i.Estado);

            if (!existeInstitucion)
            {
                ModelState.AddModelError(
                    "IdInstitucion",
                    "Seleccione una institución válida.");

                ViewBag.IdGradoSeccion = id;

                await CargarInstituciones(modelo.IdInstitucion);
                CargarGrados(modelo.Grado);

                return View(modelo);
            }

            var nombreGrado = modelo.Grado.Trim();
            var seccion = modelo.Seccion.Trim().ToUpper();

            var duplicado = await _context.GradosSecciones.AnyAsync(g =>
                g.IdGradoSeccion != id &&
                g.IdInstitucion == modelo.IdInstitucion &&
                g.Grado == nombreGrado &&
                g.Seccion == seccion);

            if (duplicado)
            {
                ModelState.AddModelError(
                    "",
                    "Este grado y sección ya existen en la institución.");

                ViewBag.IdGradoSeccion = id;

                await CargarInstituciones(modelo.IdInstitucion);
                CargarGrados(modelo.Grado);

                return View(modelo);
            }

            grado.Grado = nombreGrado;
            grado.Seccion = seccion;
            grado.IdInstitucion = modelo.IdInstitucion;

            await _context.SaveChangesAsync();

            TempData["Mensaje"] =
                "Grado y sección actualizados correctamente.";

            return RedirectToAction(nameof(Index), new { idInstitucion = grado.IdInstitucion });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CambiarEstado(int id)
        {
            var grado = await _context.GradosSecciones.FindAsync(id);

            if (grado == null)
                return NotFound();

            grado.Estado = !grado.Estado;

            await _context.SaveChangesAsync();

            TempData["Mensaje"] = grado.Estado
                ? "Sección activada."
                : "Sección desactivada.";

            return RedirectToAction(nameof(Index), new { idInstitucion = grado.IdInstitucion });
        }

        private async Task CargarInstituciones(int? seleccionada = null)
        {
            var instituciones = await _context.Instituciones
                .Where(i => i.Estado)
                .OrderBy(i => i.Nombre)
                .ToListAsync();

            ViewBag.Instituciones = new SelectList(
                instituciones,
                "IdInstitucion",
                "Nombre",
                seleccionada);
        }

        private void CargarGrados(string? seleccionado = null)
        {
            ViewBag.Grados = new SelectList(
                new[]
                {
                    "1°", "2°", "3°", "4°", "5°"
                },
                seleccionado);
        }
    }
}


using CIDES.Data;
using CIDES.Models;
using CIDES.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CIDES.Controllers
{
    [Authorize(Roles = "Administrador")]
    public class InstitucionController : Controller
    {
        private readonly AppDbContext _context;

        public InstitucionController(AppDbContext context)
        {
            _context = context;
        }

        // LISTAR
        public async Task<IActionResult> Index()
        {
            var instituciones = await _context.Instituciones.ToListAsync();
            return View(instituciones);
        }

        // REGISTRAR
        public IActionResult Create()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(InstitucionVM modelo)
        {
            if (!ModelState.IsValid)
                return View(modelo);

            var institucion = new Institucion
            {
                Nombre = modelo.Nombre.Trim(),
                Direccion = modelo.Direccion.Trim(),
                Director = modelo.Director.Trim(),
                Telefono = modelo.Telefono.Trim(),
                Correo = modelo.Correo.Trim().ToLower(),
                Estado = true
            };

            _context.Instituciones.Add(institucion);
            await _context.SaveChangesAsync();

            TempData["Mensaje"] = "Institución registrada correctamente.";

            return RedirectToAction(nameof(Index));
        }

        // EDITAR
        public async Task<IActionResult> Edit(int id)
        {
            var institucion = await _context.Instituciones.FindAsync(id);

            if (institucion == null)
                return NotFound();

            var modelo = new InstitucionVM
            {
                Nombre = institucion.Nombre,
                Direccion = institucion.Direccion,
                Director = institucion.Director,
                Telefono = institucion.Telefono,
                Correo = institucion.Correo
            };

            ViewBag.IdInstitucion = id;

            return View(modelo);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, InstitucionVM modelo)
        {
            if (!ModelState.IsValid)
            {
                ViewBag.IdInstitucion = id;
                return View(modelo);
            }

            var institucion = await _context.Instituciones.FindAsync(id);

            if (institucion == null)
                return NotFound();

            institucion.Nombre = modelo.Nombre.Trim();
            institucion.Direccion = modelo.Direccion.Trim();
            institucion.Director = modelo.Director.Trim();
            institucion.Telefono = modelo.Telefono.Trim();
            institucion.Correo = modelo.Correo.Trim().ToLower();

            await _context.SaveChangesAsync();

            TempData["Mensaje"] = "Institución actualizada correctamente.";

            return RedirectToAction(nameof(Index));
        }

        // CAMBIAR ESTADO
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CambiarEstado(int id)
        {
            var institucion = await _context.Instituciones.FindAsync(id);

            if (institucion == null)
                return NotFound();

            institucion.Estado = !institucion.Estado;

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }
    }
}

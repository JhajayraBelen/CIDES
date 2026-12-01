using CIDES.Data;
using CIDES.Models;
using CIDES.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CIDES.Controllers
{
    /// <summary>
    /// RF02 Gestionar instituciones educativas. Pantalla P03, que además
    /// reúne las secciones (RF03) y los alumnos (RF04, RF05) de cada institución.
    /// </summary>
    [Authorize(Roles = "Administrador,Coordinador")]
    public class InstitucionController : Controller
    {
        private readonly AppDbContext _context;

        public InstitucionController(AppDbContext context)
        {
            _context = context;
        }

        // P03 · LISTAR (maestro-detalle)
        public async Task<IActionResult> Index(int? id, int? idGradoSeccion, string? buscar)
        {
            // Si se llega con una sección, se abre su institución
            if (idGradoSeccion.HasValue && !id.HasValue)
            {
                id = await _context.GradosSecciones
                    .Where(g => g.IdGradoSeccion == idGradoSeccion)
                    .Select(g => (int?)g.IdInstitucion)
                    .FirstOrDefaultAsync();
            }

            var consulta = _context.Instituciones.AsQueryable();

            if (!string.IsNullOrWhiteSpace(buscar))
            {
                var texto = buscar.Trim();
                int.TryParse(texto, out int codigo);
                consulta = consulta.Where(i => i.Nombre.Contains(texto) || i.IdInstitucion == codigo);
            }

            var instituciones = await consulta
                .OrderByDescending(i => i.Estado)
                .ThenBy(i => i.Nombre)
                .ToListAsync();

            var secciones = await _context.GradosSecciones
                .Where(g => g.Estado)
                .Select(g => new { g.IdGradoSeccion, g.IdInstitucion })
                .ToListAsync();

            var alumnosPorSeccion = await _context.Alumnos
                .Where(a => a.Estado)
                .GroupBy(a => a.IdGradoSeccion)
                .Select(g => new { IdGradoSeccion = g.Key, Total = g.Count() })
                .ToListAsync();

            var vm = new InstitucionesPanelVM
            {
                Buscar = buscar,
                Instituciones = instituciones.Select(i =>
                {
                    var ids = secciones.Where(s => s.IdInstitucion == i.IdInstitucion)
                                       .Select(s => s.IdGradoSeccion).ToList();
                    return new InstitucionResumenItem
                    {
                        Institucion = i,
                        Secciones = ids.Count,
                        Alumnos = alumnosPorSeccion.Where(a => ids.Contains(a.IdGradoSeccion)).Sum(a => a.Total)
                    };
                }).ToList()
            };

            vm.Seleccionada = instituciones.FirstOrDefault(i => i.IdInstitucion == id)
                              ?? (id.HasValue ? await _context.Instituciones.FindAsync(id.Value) : null)
                              ?? instituciones.FirstOrDefault();

            if (vm.Seleccionada != null)
            {
                int idInstitucion = vm.Seleccionada.IdInstitucion;

                if (vm.Seleccionada.IdEncargado.HasValue)
                {
                    vm.Encargado = await _context.Usuarios
                        .Where(u => u.IdUsuario == vm.Seleccionada.IdEncargado)
                        .Select(u => u.Nombres + " " + u.Apellidos)
                        .FirstOrDefaultAsync();
                }

                var lista = await _context.GradosSecciones
                    .Where(g => g.IdInstitucion == idInstitucion && g.Estado)
                    .ToListAsync();

                vm.Secciones = lista.OrderBy(g => g.Grado).ThenBy(g => g.Seccion).ToList();

                vm.SeccionSeleccionada = vm.Secciones.FirstOrDefault(g => g.IdGradoSeccion == idGradoSeccion)
                                         ?? vm.Secciones.FirstOrDefault();

                if (vm.SeccionSeleccionada != null)
                {
                    vm.Alumnos = await _context.Alumnos
                        .Include(a => a.GradoSeccion)
                        .Where(a => a.IdGradoSeccion == vm.SeccionSeleccionada.IdGradoSeccion)
                        .OrderByDescending(a => a.Estado)
                        .ThenBy(a => a.Apellidos)
                        .ThenBy(a => a.Nombres)
                        .ToListAsync();
                }
            }

            return View(vm);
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
            if (ModelState.IsValid && await ExisteNombreAsync(modelo.Nombre))
            {
                ModelState.AddModelError("Nombre",
                    "Ya existe una institución registrada con ese nombre.");
            }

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

            return RedirectToAction(nameof(Index), new { id = institucion.IdInstitucion });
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
            if (ModelState.IsValid && await ExisteNombreAsync(modelo.Nombre, id))
            {
                ModelState.AddModelError("Nombre",
                    "Ya existe otra institución registrada con ese nombre.");
            }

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

            return RedirectToAction(nameof(Index), new { id });
        }

        // CAMBIAR ESTADO (desactivar / activar)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CambiarEstado(int id)
        {
            var institucion = await _context.Instituciones.FindAsync(id);

            if (institucion == null)
                return NotFound();

            institucion.Estado = !institucion.Estado;

            await _context.SaveChangesAsync();

            TempData["Mensaje"] = institucion.Estado
                ? "Institución activada."
                : "Institución desactivada.";

            return RedirectToAction(nameof(Index), new { id });
        }

        /// <summary>RF02 – flujo alternativo: no se permite duplicar instituciones.</summary>
        private Task<bool> ExisteNombreAsync(string nombre, int? exceptoId = null)
        {
            var normalizado = nombre.Trim().ToLower();
            return _context.Instituciones.AnyAsync(i =>
                i.Nombre.ToLower() == normalizado &&
                (!exceptoId.HasValue || i.IdInstitucion != exceptoId.Value));
        }
    }
}

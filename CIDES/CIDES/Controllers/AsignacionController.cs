using CIDES.Data;
using CIDES.Models;
using CIDES.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CIDES.Controllers
{
    [Authorize(Roles = "Administrador,Coordinador")]
    public class AsignacionController : Controller
    {
        private readonly AppDbContext _context;

        public AsignacionController(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var asignaciones = await _context.AsignacionesVoluntarios
                .Include(a => a.Voluntario)
                .Include(a => a.Institucion)
                .Include(a => a.GradoSeccion)
                .Where(a => a.Estado)
                .OrderBy(a => a.Institucion!.Nombre)
                .ToListAsync();

            return View(asignaciones);
        }

        public async Task<IActionResult> Create(int? idVoluntario)
        {
            await CargarListas();
            return View(new AsignacionVM { IdVoluntario = idVoluntario ?? 0 });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(AsignacionVM modelo)
        {
            var voluntario = await _context.Voluntarios
                .FirstOrDefaultAsync(v =>
                    v.IdVoluntario == modelo.IdVoluntario && v.Estado);

            var institucion = await _context.Instituciones
                .FirstOrDefaultAsync(i =>
                    i.IdInstitucion == modelo.IdInstitucion && i.Estado);

            if (voluntario == null)
                ModelState.AddModelError("IdVoluntario",
                    "Seleccione un voluntario activo.");

            if (institucion == null)
                ModelState.AddModelError("IdInstitucion",
                    "Seleccione una institución activa.");

            GradoSeccion? seccion = null;

            if (voluntario != null)
            {
                if (voluntario.Rol == "Encargado")
                {
                    if (modelo.IdGradoSeccion.HasValue)
                        ModelState.AddModelError("IdGradoSeccion",
                            "El Encargado no necesita una sección.");
                }
                else if (voluntario.Rol == "Gestor" ||
                         voluntario.Rol == "Ponente")
                {
                    if (!modelo.IdGradoSeccion.HasValue)
                    {
                        ModelState.AddModelError("IdGradoSeccion",
                            "Seleccione un grado y sección.");
                    }
                    else
                    {
                        seccion = await _context.GradosSecciones
                            .FirstOrDefaultAsync(g =>
                                g.IdGradoSeccion == modelo.IdGradoSeccion &&
                                g.IdInstitucion == modelo.IdInstitucion &&
                                g.Estado);

                        if (seccion == null)
                            ModelState.AddModelError("IdGradoSeccion",
                                "La sección no pertenece a la institución seleccionada o está inactiva.");
                    }
                }
                else
                {
                    ModelState.AddModelError("IdVoluntario",
                        "El rol del voluntario no es válido para una asignación.");
                }
            }

            if (voluntario != null && institucion != null &&
                (!modelo.IdGradoSeccion.HasValue || seccion != null))
            {
                bool duplicada = await _context.AsignacionesVoluntarios
                    .AnyAsync(a =>
                        a.Estado &&
                        a.IdVoluntario == modelo.IdVoluntario &&
                        a.IdInstitucion == modelo.IdInstitucion &&
                        a.IdGradoSeccion == modelo.IdGradoSeccion);

                if (duplicada)
                    ModelState.AddModelError("",
                        "Este voluntario ya tiene esa asignación activa.");
            }

            if (!ModelState.IsValid)
            {
                await CargarListas();
                return View(modelo);
            }

            var asignacion = new AsignacionVoluntario
            {
                IdVoluntario = modelo.IdVoluntario,
                IdInstitucion = modelo.IdInstitucion,
                IdGradoSeccion = modelo.IdGradoSeccion,
                Estado = true
            };

            _context.AsignacionesVoluntarios.Add(asignacion);
            await _context.SaveChangesAsync();

            TempData["Mensaje"] = voluntario!.Rol == "Encargado"
                ? "Asignación registrada correctamente."
                : "Asignación registrada. Ahora registre su horario en la pantalla Horarios.";
            return RedirectToAction("Index", "Voluntario");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CambiarEstado(int id)
        {
            var asignacion = await _context.AsignacionesVoluntarios
                .FindAsync(id);

            if (asignacion == null)
                return NotFound();

            asignacion.Estado = false;

            await _context.SaveChangesAsync();

            TempData["Mensaje"] = "Asignación desactivada correctamente.";
            return RedirectToAction(nameof(Index));
        }

        private async Task CargarListas()
        {
            ViewBag.Opciones = await AsignacionOpcionesVM.CargarAsync(_context);
        }
    }
}

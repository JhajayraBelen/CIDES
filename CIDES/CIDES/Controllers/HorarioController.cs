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
    public class HorarioController : Controller
    {
        private readonly AppDbContext _context;

        public HorarioController(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var horarios = await _context.Horarios
                .Include(h => h.Asignacion!)
                    .ThenInclude(a => a.Voluntario)
                .Include(h => h.Asignacion!)
                    .ThenInclude(a => a.Institucion)
                .Include(h => h.Asignacion!)
                    .ThenInclude(a => a.GradoSeccion)
                .Where(h => h.Estado)
                .OrderBy(h => h.DiaSemana)
                .ThenBy(h => h.HoraInicio)
                .ToListAsync();

            return View(horarios);
        }

        public async Task<IActionResult> Create()
        {
            await CargarAsignaciones();
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(HorarioVM modelo)
        {
            if (modelo.HoraFin <= modelo.HoraInicio)
            {
                ModelState.AddModelError(
                    "HoraFin",
                    "La hora de fin debe ser posterior a la hora de inicio.");
            }

            var asignacion = await _context.AsignacionesVoluntarios
                .Include(a => a.Voluntario)
                .FirstOrDefaultAsync(a =>
                    a.IdAsignacion == modelo.IdAsignacion &&
                    a.Estado &&
                    a.Voluntario!.Estado);

            if (asignacion == null)
            {
                ModelState.AddModelError(
                    "IdAsignacion",
                    "Seleccione una asignación activa.");
            }
            else
            {
                bool cruce = await _context.Horarios
                    .AnyAsync(h =>
                        h.Estado &&
                        h.DiaSemana == modelo.DiaSemana &&
                        h.Asignacion!.IdVoluntario == asignacion.IdVoluntario &&
                        h.HoraInicio < modelo.HoraFin &&
                        modelo.HoraInicio < h.HoraFin);

                if (cruce)
                {
                    ModelState.AddModelError(
                        "",
                        "El voluntario ya tiene un horario que se cruza con ese día y horario.");
                }
            }

            if (!ModelState.IsValid)
            {
                await CargarAsignaciones();
                return View(modelo);
            }

            var horario = new Horario
            {
                IdAsignacion = modelo.IdAsignacion,
                DiaSemana = modelo.DiaSemana,
                HoraInicio = modelo.HoraInicio,
                HoraFin = modelo.HoraFin,
                Estado = true
            };

            _context.Horarios.Add(horario);
            await _context.SaveChangesAsync();

            TempData["Mensaje"] = "Horario registrado correctamente.";

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CambiarEstado(int id)
        {
            var horario = await _context.Horarios.FindAsync(id);

            if (horario == null)
                return NotFound();

            horario.Estado = false;

            await _context.SaveChangesAsync();

            TempData["Mensaje"] = "Horario desactivado correctamente.";

            return RedirectToAction(nameof(Index));
        }

        private async Task CargarAsignaciones()
        {
            var asignaciones = await _context.AsignacionesVoluntarios
                .Include(a => a.Voluntario)
                .Include(a => a.Institucion)
                .Include(a => a.GradoSeccion)
                .Where(a => a.Estado && a.Voluntario!.Estado)
                .ToListAsync();

            ViewBag.Asignaciones = new SelectList(
                asignaciones.Select(a => new
                {
                    a.IdAsignacion,
                    Nombre = a.Voluntario!.Apellidos + ", " +
                             a.Voluntario.Nombres + " - " +
                             a.Institucion!.Nombre +
                             (a.GradoSeccion != null
                                 ? " - " + a.GradoSeccion.Grado +
                                   " " + a.GradoSeccion.Seccion
                                 : "")
                }),
                "IdAsignacion",
                "Nombre");
        }
    }
}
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

        // P04 · Horario semanal por institución
        public async Task<IActionResult> Index(int? idInstitucion, int? idVoluntario)
        {
            var instituciones = await _context.Instituciones
                .Where(i => i.Estado)
                .OrderBy(i => i.Nombre)
                .ToListAsync();

            var vm = new HorariosPanelVM
            {
                Instituciones = instituciones
                    .Select(i => new OpcionItem { Id = i.IdInstitucion, Texto = i.Nombre })
                    .ToList()
            };

            vm.IdInstitucion = instituciones.Any(i => i.IdInstitucion == idInstitucion)
                ? idInstitucion
                : instituciones.FirstOrDefault()?.IdInstitucion;

            if (vm.IdInstitucion == null)
                return View(vm);

            var horarios = await _context.Horarios
                .Include(h => h.Asignacion!).ThenInclude(a => a.Voluntario)
                .Include(h => h.Asignacion!).ThenInclude(a => a.GradoSeccion)
                .Where(h =>
                    h.Estado &&
                    h.Asignacion!.Estado &&
                    h.Asignacion.Voluntario!.Estado &&
                    h.Asignacion.IdInstitucion == vm.IdInstitucion)
                .ToListAsync();

            vm.Voluntarios = horarios
                .Select(h => h.Asignacion!.Voluntario!)
                .GroupBy(v => v.IdVoluntario)
                .Select(g => g.First())
                .OrderBy(v => v.Apellidos)
                .Select(v => new OpcionItem { Id = v.IdVoluntario, Texto = $"{v.Nombres} {v.Apellidos}" })
                .ToList();

            if (idVoluntario.HasValue && vm.Voluntarios.Any(v => v.Id == idVoluntario))
            {
                vm.IdVoluntario = idVoluntario;
                horarios = horarios.Where(h => h.Asignacion!.IdVoluntario == idVoluntario).ToList();
            }

            vm.Horarios = horarios;

            vm.Dias = HorarioVM.DiasSemana.Take(5).ToList();
            foreach (var extra in new[] { "Sábado", "Domingo" })
                if (horarios.Any(h => h.DiaSemana == extra))
                    vm.Dias.Add(extra);

            vm.Franjas = horarios
                .Select(h => new { h.HoraInicio, h.HoraFin })
                .Distinct()
                .OrderBy(f => f.HoraInicio).ThenBy(f => f.HoraFin)
                .Select(f => new FranjaHoraria { Inicio = f.HoraInicio, Fin = f.HoraFin })
                .ToList();

            return View(vm);
        }

        public async Task<IActionResult> Create(int? idAsignacion, int? idInstitucion)
        {
            await CargarAsignaciones(idAsignacion, idInstitucion);
            ViewBag.IdInstitucion = idInstitucion;
            return View(new HorarioVM { IdAsignacion = idAsignacion ?? 0 });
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
                await CargarAsignaciones(modelo.IdAsignacion);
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

            return RedirectToAction(nameof(Index), new
            {
                idInstitucion = asignacion!.IdInstitucion
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CambiarEstado(int id)
        {
            var horario = await _context.Horarios
                .Include(h => h.Asignacion)
                .FirstOrDefaultAsync(h => h.IdHorario == id);

            if (horario == null)
                return NotFound();

            horario.Estado = false;

            await _context.SaveChangesAsync();

            TempData["Mensaje"] = "Horario eliminado del horario semanal.";

            return RedirectToAction(nameof(Index), new
            {
                idInstitucion = horario.Asignacion?.IdInstitucion
            });
        }

        private async Task CargarAsignaciones(int? seleccionada = null, int? idInstitucion = null)
        {
            var consulta = _context.AsignacionesVoluntarios
                .Include(a => a.Voluntario)
                .Include(a => a.Institucion)
                .Include(a => a.GradoSeccion)
                .Where(a => a.Estado && a.Voluntario!.Estado && a.Institucion!.Estado);

            if (idInstitucion.HasValue)
                consulta = consulta.Where(a => a.IdInstitucion == idInstitucion.Value);

            var asignaciones = await consulta.ToListAsync();

            ViewBag.Asignaciones = new SelectList(
                asignaciones
                    .OrderBy(a => a.Institucion!.Nombre)
                    .ThenBy(a => a.Voluntario!.Apellidos)
                    .Select(a => new
                    {
                        a.IdAsignacion,
                        Nombre = a.Voluntario!.Apellidos + ", " + a.Voluntario.Nombres +
                                 " · " + a.Voluntario.Rol +
                                 (a.GradoSeccion != null ? " · " + GradoSeccionVM.Texto(a.GradoSeccion) : ""),
                        Institucion = a.Institucion!.Nombre
                    }),
                "IdAsignacion",
                "Nombre",
                seleccionada,
                "Institucion");
        }
    }
}

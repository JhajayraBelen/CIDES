
using CIDES.Data;
using CIDES.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace CIDES.Controllers
{
    [Authorize(Roles = "Administrador,Coordinador,Encargado,Ponente")]
    public class AsistenciaController : Controller
    {
        private readonly AppDbContext _context;

        public AsistenciaController(AppDbContext context)
        {
            _context = context;
        }

        private int ObtenerIdUsuario()
        {
            return int.Parse(User.FindFirst(
                ClaimTypes.NameIdentifier)!.Value);
        }

        private bool PuedeAccederHorario(Horario horario)
        {
            int idUsuario = ObtenerIdUsuario();

            if (User.IsInRole("Administrador") ||
                User.IsInRole("Coordinador"))
                return true;

            if (User.IsInRole("Encargado"))
                return horario.Asignacion?.Institucion?.IdEncargado == idUsuario;

            if (User.IsInRole("Ponente"))
                return horario.Asignacion?.Voluntario?.IdUsuario == idUsuario;

            return false;
        }

        public async Task<IActionResult> Index()
        {
            int idUsuario = ObtenerIdUsuario();

            var asistenciasQuery = _context.Asistencias
                .Include(a => a.Horario!)
                    .ThenInclude(h => h.Asignacion!)
                        .ThenInclude(asig => asig.Voluntario)
                .Include(a => a.Horario!)
                    .ThenInclude(h => h.Asignacion!)
                        .ThenInclude(asig => asig.Institucion)
                .Where(a => a.Estado && a.Fecha == DateTime.Today);

            var horariosQuery = _context.Horarios
                .Include(h => h.Asignacion!)
                    .ThenInclude(a => a.Voluntario)
                .Include(h => h.Asignacion!)
                    .ThenInclude(a => a.Institucion)
                .Where(h =>
                    h.Estado &&
                    h.Asignacion!.Estado &&
                    h.Asignacion.Voluntario!.Estado &&
                    h.Asignacion.Institucion!.Estado);

            if (User.IsInRole("Encargado"))
            {
                asistenciasQuery = asistenciasQuery.Where(a =>
                    a.Horario!.Asignacion!.Institucion!.IdEncargado == idUsuario);

                horariosQuery = horariosQuery.Where(h =>
                    h.Asignacion!.Institucion!.IdEncargado == idUsuario);
            }
            else if (User.IsInRole("Ponente"))
            {
                asistenciasQuery = asistenciasQuery.Where(a =>
                    a.Horario!.Asignacion!.Voluntario!.IdUsuario == idUsuario);

                horariosQuery = horariosQuery.Where(h =>
                    h.Asignacion!.Voluntario!.IdUsuario == idUsuario);
            }

            var asistencias = await asistenciasQuery
                .OrderByDescending(a => a.HoraEntrada)
                .ToListAsync();

            var diaActual = DateTime.Today.ToString("dddd",
                new System.Globalization.CultureInfo("es-PE"));

            diaActual = char.ToUpper(diaActual[0]) + diaActual.Substring(1);

            ViewBag.Horarios = await horariosQuery
                .Where(h => h.DiaSemana == diaActual)
                .OrderBy(h => h.HoraInicio)
                .ToListAsync();

            return View(asistencias);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RegistrarEntrada(int idHorario)
        {
            var horario = await _context.Horarios
                .Include(h => h.Asignacion!)
                    .ThenInclude(a => a.Voluntario)
                .Include(h => h.Asignacion!)
                    .ThenInclude(a => a.Institucion)
                .FirstOrDefaultAsync(h =>
                    h.IdHorario == idHorario &&
                    h.Estado &&
                    h.Asignacion!.Estado &&
                    h.Asignacion.Voluntario!.Estado &&
                    h.Asignacion.Institucion!.Estado);

            if (horario == null)
            {
                TempData["Error"] = "El horario no está activo.";
                return RedirectToAction(nameof(Index));
            }

            if (!PuedeAccederHorario(horario))
                return Forbid();

            bool yaRegistrado = await _context.Asistencias
                .AnyAsync(a =>
                    a.IdHorario == idHorario &&
                    a.Fecha == DateTime.Today &&
                    a.Estado);

            if (yaRegistrado)
            {
                TempData["Error"] = "Ya existe un registro de asistencia para este horario hoy.";
                return RedirectToAction(nameof(Index));
            }

            var asistencia = new Asistencia
            {
                IdHorario = idHorario,
                Fecha = DateTime.Today,
                HoraEntrada = DateTime.Now,
                Estado = true
            };

            _context.Asistencias.Add(asistencia);
            await _context.SaveChangesAsync();

            TempData["Mensaje"] = "Ingreso registrado correctamente.";

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RegistrarSalida(int id)
        {
            var asistencia = await _context.Asistencias
                .Include(a => a.Horario!)
                    .ThenInclude(h => h.Asignacion!)
                        .ThenInclude(asig => asig.Voluntario)
                .Include(a => a.Horario!)
                    .ThenInclude(h => h.Asignacion!)
                        .ThenInclude(asig => asig.Institucion)
                .FirstOrDefaultAsync(a =>
                    a.IdAsistencia == id &&
                    a.Estado);

            if (asistencia == null)
                return NotFound();

            if (!PuedeAccederHorario(asistencia.Horario!))
                return Forbid();

            if (!asistencia.HoraEntrada.HasValue)
            {
                TempData["Error"] = "No existe un ingreso registrado.";
                return RedirectToAction(nameof(Index));
            }

            if (asistencia.HoraSalida.HasValue)
            {
                TempData["Error"] = "La salida ya fue registrada.";
                return RedirectToAction(nameof(Index));
            }

            if (DateTime.Now < asistencia.HoraEntrada.Value)
            {
                TempData["Error"] = "La salida no puede ser anterior al ingreso.";
                return RedirectToAction(nameof(Index));
            }

            asistencia.HoraSalida = DateTime.Now;

            await _context.SaveChangesAsync();

            TempData["Mensaje"] = "Salida registrada correctamente.";

            return RedirectToAction(nameof(Index));
        }
    }
}

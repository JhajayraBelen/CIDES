
using CIDES.Data;
using CIDES.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CIDES.Controllers
{
    [Authorize(Roles = "Administrador,Coordinador")]
    public class DashboardController : Controller
    {
        private readonly AppDbContext _context;

        public DashboardController(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var hoy = DateTime.Today;
            var ahora = DateTime.Now;

            // Inicio de semana: lunes
            int diferencia = ((int)hoy.DayOfWeek + 6) % 7;
            var inicioSemana = hoy.AddDays(-diferencia);

            // Cartas generadas que todavía no se enviaron
            int cartasSinEnviar = await _context.CartasPresentacion
                .CountAsync(c => c.Estado == "Generada");

            // CRASP pendientes
            int craspPendientes = await _context.CRASPs
                .CountAsync(c =>
                    c.Estado &&
                    c.EstadoCRASP == "Pendiente");

            // Horarios activos de asignaciones activas
            var horarios = await _context.Horarios
                .Include(h => h.Asignacion)
                    .ThenInclude(a => a!.Voluntario)
                .Where(h =>
                    h.Estado &&
                    h.Asignacion != null &&
                    h.Asignacion.Estado &&
                    h.Asignacion.Voluntario != null &&
                    h.Asignacion.Voluntario.Estado)
                .ToListAsync();

            // Asistencias registradas durante esta semana
            var asistencias = await _context.Asistencias
                .Where(a =>
                    a.Estado &&
                    a.Fecha >= inicioSemana &&
                    a.Fecha < hoy.AddDays(1) &&
                    a.HoraEntrada != null)
                .Select(a => new
                {
                    a.IdHorario,
                    Fecha = a.Fecha.Date
                })
                .ToListAsync();

            var asistenciasRegistradas = asistencias
                .Select(a => (a.IdHorario, a.Fecha))
                .ToHashSet();

            int inasistencias = 0;

            for (var fecha = inicioSemana; fecha <= hoy; fecha = fecha.AddDays(1))
            {
                string dia = fecha.DayOfWeek switch
                {
                    DayOfWeek.Monday => "Lunes",
                    DayOfWeek.Tuesday => "Martes",
                    DayOfWeek.Wednesday => "Miércoles",
                    DayOfWeek.Thursday => "Jueves",
                    DayOfWeek.Friday => "Viernes",
                    DayOfWeek.Saturday => "Sábado",
                    DayOfWeek.Sunday => "Domingo",
                    _ => ""
                };

                foreach (var horario in horarios)
                {
                    if (!string.Equals(
                        horario.DiaSemana.Trim(),
                        dia,
                        StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    // Solo contar sesiones que ya terminaron
                    var finSesion = fecha.Date + horario.HoraFin;

                    if (finSesion > ahora)
                        continue;

                    bool tieneAsistencia = asistenciasRegistradas
                        .Contains((horario.IdHorario, fecha.Date));

                    if (!tieneAsistencia)
                        inasistencias++;
                }
            }

            var vm = new DashboardVM
            {
                CartasSinEnviar = cartasSinEnviar,
                CRASPPendientes = craspPendientes,
                InasistenciasSemana = inasistencias
            };

            return View(vm);
        }
    }
}


using CIDES.Data;
using CIDES.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CIDES.Controllers
{
    /// <summary>
    /// Panel de pendientes (RF14 – HU14): P02 para la jefa y P08 para la junta directiva.
    /// </summary>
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
            var inicioSemana = SesionProgramada.InicioSemana(hoy);

            var vm = new DashboardVM
            {
                EsJunta = !User.IsInRole("Administrador"),
                InicioSemana = inicioSemana
            };

            vm.InstitucionesActivas = await _context.Instituciones
                .CountAsync(i => i.Estado);

            vm.VoluntariosActivos = await _context.Voluntarios
                .CountAsync(v => v.Estado);

            // Cartas generadas que todavía no se enviaron
            var cartas = await _context.CartasPresentacion
                .Include(c => c.Asignacion!).ThenInclude(a => a.Institucion)
                .Include(c => c.Asignacion!).ThenInclude(a => a.Voluntario)
                .Where(c => c.Estado == "Generada")
                .OrderBy(c => c.FechaGeneracion)
                .ToListAsync();

            vm.CartasSinEnviar = cartas.Count;
            vm.CartasPendientes = cartas.Select(c => new CartaPendienteItem
            {
                IdCarta = c.IdCarta,
                Institucion = c.Asignacion?.Institucion?.Nombre ?? "",
                Voluntario = $"{c.Asignacion?.Voluntario?.Nombres} {c.Asignacion?.Voluntario?.Apellidos}",
                Estado = c.Estado
            }).ToList();

            // CRASP
            vm.CRASPPendientes = await _context.CRASPs
                .CountAsync(c => c.Estado && c.EstadoCRASP == "Pendiente");

            var craspPorRevisar = await _context.CRASPs
                .Include(c => c.Voluntario)
                .Where(c => c.Estado && c.EstadoCRASP == "Entregado")
                .ToListAsync();

            vm.CRASPPorRevisar = craspPorRevisar.Count;

            // Horarios activos y asistencia de la semana
            var horarios = await _context.Horarios
                .Include(h => h.Asignacion!).ThenInclude(a => a.Voluntario)
                .Include(h => h.Asignacion!).ThenInclude(a => a.Institucion)
                .Where(h =>
                    h.Estado &&
                    h.Asignacion!.Estado &&
                    h.Asignacion.Voluntario!.Estado &&
                    h.Asignacion.Institucion!.Estado)
                .ToListAsync();

            var asistencias = await _context.Asistencias
                .Where(a => a.Estado && a.Fecha >= inicioSemana && a.Fecha <= hoy)
                .ToListAsync();

            var sesiones = SesionProgramada.Calcular(horarios, asistencias, inicioSemana, hoy, ahora);

            vm.InasistenciasSemana = sesiones.Count(s => s.Estado == EstadoSesion.Falto);
            vm.AsistenciasRegistradas = sesiones.Count(s =>
                s.Estado == EstadoSesion.Asistio || s.Estado == EstadoSesion.EnCurso);
            vm.HorasSemana = sesiones.Sum(s => s.Horas);

            vm.AsistenciaPorInstitucion = sesiones
                .GroupBy(s => s.Horario.Asignacion!.Institucion!.Nombre)
                .Select(g => new AsistenciaInstitucionItem
                {
                    Institucion = g.Key,
                    Horas = g.Sum(s => s.Horas),
                    Faltas = g.Count(s => s.Estado == EstadoSesion.Falto)
                })
                .OrderBy(i => i.Institucion)
                .ToList();

            // Voluntarios (gestores y ponentes) activos sin ningún horario
            var conHorario = horarios
                .Select(h => h.Asignacion!.IdVoluntario)
                .ToHashSet();

            var asignaciones = await _context.AsignacionesVoluntarios
                .Include(a => a.Voluntario)
                .Include(a => a.Institucion)
                .Where(a => a.Estado && a.Voluntario!.Estado && a.Institucion!.Estado)
                .ToListAsync();

            var voluntariosSinHorario = await _context.Voluntarios
                .Where(v => v.Estado && v.Rol != "Encargado")
                .OrderBy(v => v.Apellidos)
                .ToListAsync();

            voluntariosSinHorario = voluntariosSinHorario
                .Where(v => !conHorario.Contains(v.IdVoluntario))
                .ToList();

            vm.VoluntariosSinHorario = voluntariosSinHorario.Count;

            // Lista de tareas pendientes (P08)
            if (vm.EsJunta)
            {
                foreach (var c in cartas.Take(3))
                {
                    vm.Tareas.Add(new TareaPendienteItem
                    {
                        Titulo = "Enviar carta de presentación",
                        Detalle = $"{c.Asignacion?.Institucion?.Nombre} · {c.Asignacion?.Voluntario?.Nombres} {c.Asignacion?.Voluntario?.Apellidos}",
                        TextoEnlace = "Ir a cartas",
                        Url = Url.Action("Index", "Carta", new { id = c.IdCarta }) ?? ""
                    });
                }

                foreach (var c in craspPorRevisar.Take(3))
                {
                    vm.Tareas.Add(new TareaPendienteItem
                    {
                        Titulo = "Revisar CRASP entregado",
                        Detalle = $"{c.Voluntario?.Nombres} {c.Voluntario?.Apellidos}",
                        TextoEnlace = "Ir a CRASP",
                        Url = Url.Action("Index", "CRASP", new { estado = "Entregado" }) ?? ""
                    });
                }

                foreach (var v in voluntariosSinHorario.Take(3))
                {
                    var asignacion = asignaciones.FirstOrDefault(a => a.IdVoluntario == v.IdVoluntario);

                    vm.Tareas.Add(asignacion != null
                        ? new TareaPendienteItem
                        {
                            Titulo = "Asignar horario",
                            Detalle = $"{v.Nombres} {v.Apellidos} · {asignacion.Institucion?.Nombre}",
                            TextoEnlace = "Ir a horarios",
                            Url = Url.Action("Create", "Horario", new { idAsignacion = asignacion.IdAsignacion }) ?? ""
                        }
                        : new TareaPendienteItem
                        {
                            Titulo = "Asignar institución",
                            Detalle = $"{v.Nombres} {v.Apellidos} · Sin asignar",
                            TextoEnlace = "Ir a voluntarios",
                            Url = Url.Action("Index", "Voluntario", new { asignar = v.IdVoluntario }) ?? ""
                        });
                }

                var seccionesVacias = await _context.GradosSecciones
                    .Include(g => g.Institucion)
                    .Where(g => g.Estado && g.Institucion!.Estado &&
                        !_context.Alumnos.Any(a => a.Estado && a.IdGradoSeccion == g.IdGradoSeccion))
                    .OrderBy(g => g.Institucion!.Nombre)
                    .ThenBy(g => g.Grado).ThenBy(g => g.Seccion)
                    .Take(3)
                    .ToListAsync();

                foreach (var g in seccionesVacias)
                {
                    vm.Tareas.Add(new TareaPendienteItem
                    {
                        Titulo = "Actualizar lista de alumnos",
                        Detalle = $"{g.Institucion?.Nombre} · {GradoSeccionVM.Texto(g)}",
                        TextoEnlace = "Ir a instituciones",
                        Url = Url.Action("Index", "Institucion",
                            new { id = g.IdInstitucion, idGradoSeccion = g.IdGradoSeccion }) ?? ""
                    });
                }
            }

            return View(vm);
        }
    }
}

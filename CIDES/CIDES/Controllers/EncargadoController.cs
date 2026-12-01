using CIDES.Data;
using CIDES.Models;
using CIDES.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace CIDES.Controllers
{
    /// <summary>
    /// Vistas del encargado de institución: P10 (Inicio) y P11 (Mi institución).
    /// El encargado solo ve la institución que la jefa le vinculó.
    /// </summary>
    [Authorize(Roles = "Encargado")]
    public class EncargadoController : Controller
    {
        private readonly AppDbContext _context;

        public EncargadoController(AppDbContext context)
        {
            _context = context;
        }

        private int IdUsuario => int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

        private Task<Institucion?> MiInstitucionAsync() =>
            _context.Instituciones.FirstOrDefaultAsync(i => i.IdEncargado == IdUsuario && i.Estado);

        private Task<List<Horario>> HorariosAsync(int idInstitucion) =>
            _context.Horarios
                .Include(h => h.Asignacion!).ThenInclude(a => a.Voluntario)
                .Include(h => h.Asignacion!).ThenInclude(a => a.GradoSeccion)
                .Include(h => h.Asignacion!).ThenInclude(a => a.Institucion)
                .Where(h =>
                    h.Estado &&
                    h.Asignacion!.Estado &&
                    h.Asignacion.Voluntario!.Estado &&
                    h.Asignacion.IdInstitucion == idInstitucion)
                .ToListAsync();

        // P10 · Inicio
        public async Task<IActionResult> Index()
        {
            var institucion = await MiInstitucionAsync();
            if (institucion == null)
                return View("SinInstitucion");

            var hoy = DateTime.Today;
            var ahora = DateTime.Now;
            var inicioSemana = SesionProgramada.InicioSemana(hoy);

            var asignaciones = await _context.AsignacionesVoluntarios
                .Include(a => a.Voluntario)
                .Where(a => a.Estado && a.Voluntario!.Estado && a.IdInstitucion == institucion.IdInstitucion)
                .ToListAsync();

            var horarios = await HorariosAsync(institucion.IdInstitucion);
            var idsHorarios = horarios.Select(h => h.IdHorario).ToList();

            var asistencias = await _context.Asistencias
                .Where(a => a.Estado && idsHorarios.Contains(a.IdHorario) &&
                            a.Fecha >= inicioSemana && a.Fecha <= hoy)
                .ToListAsync();

            var semana = SesionProgramada.Calcular(horarios, asistencias, inicioSemana, hoy, ahora);

            var vm = new EncargadoInicioVM
            {
                Institucion = institucion,
                GestoresPonentes = asignaciones
                    .Where(a => a.Voluntario!.Rol != "Encargado")
                    .Select(a => a.IdVoluntario)
                    .Distinct()
                    .Count(),
                SeccionesAtendidas = asignaciones
                    .Where(a => a.IdGradoSeccion.HasValue)
                    .Select(a => a.IdGradoSeccion)
                    .Distinct()
                    .Count(),
                HorasSemana = semana.Sum(s => s.Horas),
                SesionesHoy = semana.Where(s => s.Fecha == hoy).ToList()
            };

            return View(vm);
        }

        // P11 · Mi institución
        public async Task<IActionResult> MiInstitucion(int? idGradoSeccion)
        {
            var institucion = await MiInstitucionAsync();
            if (institucion == null)
                return View("SinInstitucion");

            var secciones = await _context.GradosSecciones
                .Where(g => g.Estado && g.IdInstitucion == institucion.IdInstitucion)
                .ToListAsync();

            secciones = secciones
                .OrderBy(g => g.Grado)
                .ThenBy(g => g.Seccion)
                .ToList();

            var seleccionada = secciones.FirstOrDefault(g => g.IdGradoSeccion == idGradoSeccion)
                               ?? secciones.FirstOrDefault();

            var alumnos = seleccionada == null
                ? new List<Alumno>()
                : await _context.Alumnos
                    .Where(a => a.Estado && a.IdGradoSeccion == seleccionada.IdGradoSeccion)
                    .OrderBy(a => a.Apellidos).ThenBy(a => a.Nombres)
                    .ToListAsync();

            var horarios = await HorariosAsync(institucion.IdInstitucion);

            var personal = horarios
                .GroupBy(h => new { h.IdAsignacion, h.HoraInicio, h.HoraFin })
                .Select(g =>
                {
                    var asignacion = g.First().Asignacion!;
                    var v = asignacion.Voluntario!;
                    return new PersonalHorarioItem
                    {
                        IdVoluntario = v.IdVoluntario,
                        Nombre = $"{v.Nombres} {v.Apellidos}",
                        Rol = v.Rol,
                        Dias = UnirDias(g.Select(h => h.DiaSemana)),
                        Rango = HorarioVM.Rango(g.Key.HoraInicio, g.Key.HoraFin),
                        Seccion = asignacion.GradoSeccion != null ? GradoSeccionVM.Texto(asignacion.GradoSeccion) : ""
                    };
                })
                .OrderBy(p => p.Nombre)
                .ToList();

            return View(new MiInstitucionVM
            {
                Institucion = institucion,
                Secciones = secciones,
                SeccionSeleccionada = seleccionada,
                Alumnos = alumnos,
                Personal = personal
            });
        }

        /// <summary>"Lunes", "Miércoles" → "Lunes y miércoles".</summary>
        private static string UnirDias(IEnumerable<string> dias)
        {
            var lista = dias
                .Distinct()
                .OrderBy(HorarioVM.OrdenDia)
                .Select((d, i) => i == 0 ? d : d.ToLower())
                .ToList();

            return lista.Count <= 1
                ? string.Join("", lista)
                : string.Join(", ", lista.Take(lista.Count - 1)) + " y " + lista.Last();
        }
    }
}

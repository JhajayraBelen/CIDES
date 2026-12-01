using CIDES.Data;
using CIDES.Models;
using CIDES.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Globalization;
using System.Security.Claims;

namespace CIDES.Controllers
{
    /// <summary>
    /// RF11 Registrar entrada y salida y RF12 Calcular horas cumplidas (pantalla P12).
    /// - Encargado: registra a los gestores y ponentes de su institución.
    /// - Ponente: solo registra su propia entrada y salida.
    /// - Jefa y junta directiva: consultan y corrigen cualquier institución.
    /// </summary>
    [Authorize(Roles = "Administrador,Coordinador,Encargado,Ponente")]
    public class AsistenciaController : Controller
    {
        private readonly AppDbContext _context;

        public AsistenciaController(AppDbContext context)
        {
            _context = context;
        }

        private int IdUsuario => int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
        private bool EsGestion => User.IsInRole("Administrador") || User.IsInRole("Coordinador");
        private bool EsEncargado => User.IsInRole("Encargado");
        private bool EsPonente => !EsGestion && !EsEncargado && User.IsInRole("Ponente");

        // ===================== P12 · Pantalla =====================

        public async Task<IActionResult> Index(DateTime? fecha, int? idInstitucion)
        {
            var dia = (fecha ?? DateTime.Today).Date;

            if (dia > DateTime.Today)
            {
                TempData["Error"] = "No se puede registrar asistencia de una fecha futura.";
                dia = DateTime.Today;
            }

            var vm = await ConstruirAsync(dia, idInstitucion);
            if (vm == null)
                return View("~/Views/Encargado/SinInstitucion.cshtml");

            return View(vm);
        }

        // ===================== Guardar / justificar =====================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Guardar(
            DateTime fecha,
            int? idInstitucion,
            List<RegistroAsistenciaInput> registros,
            string accion = "guardar")
        {
            var dia = fecha.Date;
            var ahora = DateTime.Now;
            registros ??= new List<RegistroAsistenciaInput>();

            if (dia > DateTime.Today)
            {
                TempData["Error"] = "No se puede registrar asistencia de una fecha futura.";
                return RedirectToAction(nameof(Index), new { idInstitucion });
            }

            var ids = registros.Select(r => r.IdHorario).Distinct().ToList();
            var horarios = await HorariosAlcanceQuery()
                .Where(h => ids.Contains(h.IdHorario))
                .ToListAsync();

            string diaSemana = SesionProgramada.Dia(dia.DayOfWeek);
            var existentes = await _context.Asistencias
                .Where(a => a.Estado && ids.Contains(a.IdHorario) && a.Fecha == dia)
                .ToListAsync();

            var errores = new List<string>();
            int cambios = 0;

            // ---- Marcar justificado (solo encargado, jefa o junta) ----
            if (accion == "justificar")
            {
                if (EsPonente)
                    return Forbid();

                var seleccionados = registros.Where(r => r.Seleccionado).ToList();
                if (!seleccionados.Any())
                {
                    TempData["Error"] = "Marque la casilla de las sesiones que desea justificar.";
                    return RedirectToAction(nameof(Index), new { fecha = dia.ToString("yyyy-MM-dd"), idInstitucion });
                }

                foreach (var r in seleccionados)
                {
                    var h = horarios.FirstOrDefault(x => x.IdHorario == r.IdHorario);
                    if (h == null || h.DiaSemana != diaSemana)
                        continue;

                    var registro = existentes.FirstOrDefault(a => a.IdHorario == h.IdHorario)
                                   ?? NuevoRegistro(h.IdHorario, dia);

                    registro.TipoRegistro = Asistencia.TipoJustificado;
                    registro.HoraEntrada = null;
                    registro.HoraSalida = null;
                    cambios++;
                }

                await _context.SaveChangesAsync();
                TempData["Mensaje"] = $"Se justificaron {cambios} sesiones.";
                return RedirectToAction(nameof(Index), new { fecha = dia.ToString("yyyy-MM-dd"), idInstitucion });
            }

            // ---- Guardar horas de entrada y salida ----
            var pendientes = new List<(Horario Horario, TimeSpan? Entrada, TimeSpan? Salida, Asistencia? Existente)>();

            foreach (var r in registros)
            {
                var h = horarios.FirstOrDefault(x => x.IdHorario == r.IdHorario);
                if (h == null)
                    continue; // fuera del alcance del usuario

                if (h.DiaSemana != diaSemana)
                    continue;

                var nombre = $"{h.Asignacion!.Voluntario!.Nombres} {h.Asignacion.Voluntario.Apellidos}";
                var existente = existentes.FirstOrDefault(a => a.IdHorario == h.IdHorario);

                bool okEntrada = TryHora(r.Entrada, out var entrada);
                bool okSalida = TryHora(r.Salida, out var salida);

                if (!okEntrada || !okSalida)
                {
                    errores.Add($"{nombre}: la hora no tiene un formato válido (hh:mm).");
                    continue;
                }

                // Sin cambios en una sesión justificada o marcada como falta
                if (!entrada.HasValue && !salida.HasValue &&
                    existente != null && existente.TipoRegistro != Asistencia.TipoAsistencia)
                    continue;

                if (!entrada.HasValue && salida.HasValue)
                {
                    errores.Add($"{nombre}: no se puede registrar la salida sin una hora de entrada.");
                    continue;
                }

                if (entrada.HasValue && salida.HasValue && salida.Value <= entrada.Value)
                {
                    errores.Add($"{nombre}: la hora de salida debe ser posterior a la de entrada.");
                    continue;
                }

                if (dia == DateTime.Today &&
                    ((entrada.HasValue && dia + entrada.Value > ahora.AddMinutes(5)) ||
                     (salida.HasValue && dia + salida.Value > ahora.AddMinutes(5))))
                {
                    errores.Add($"{nombre}: no se puede registrar una hora que todavía no llega.");
                    continue;
                }

                pendientes.Add((h, entrada, salida, existente));
            }

            if (errores.Any())
            {
                // Se vuelve a mostrar la pantalla con lo escrito, sin guardar nada
                var vm = await ConstruirAsync(dia, idInstitucion);
                if (vm == null)
                    return View("~/Views/Encargado/SinInstitucion.cshtml");

                vm.Errores = errores;
                vm.Valores = registros
                    .GroupBy(r => r.IdHorario)
                    .ToDictionary(g => g.Key, g => g.First());

                return View(nameof(Index), vm);
            }

            foreach (var p in pendientes)
            {
                if (!p.Entrada.HasValue)
                {
                    // Se borró la hora de entrada: se anula el registro anterior
                    if (p.Existente != null && p.Existente.TipoRegistro == Asistencia.TipoAsistencia &&
                        p.Existente.HoraEntrada.HasValue)
                    {
                        p.Existente.Estado = false;
                        cambios++;
                    }
                    continue;
                }

                var registro = p.Existente ?? NuevoRegistro(p.Horario.IdHorario, dia);

                var nuevaEntrada = dia + p.Entrada.Value;
                DateTime? nuevaSalida = p.Salida.HasValue ? dia + p.Salida.Value : null;

                if (registro.TipoRegistro == Asistencia.TipoAsistencia &&
                    registro.HoraEntrada == nuevaEntrada &&
                    registro.HoraSalida == nuevaSalida)
                    continue;

                registro.TipoRegistro = Asistencia.TipoAsistencia;
                registro.HoraEntrada = nuevaEntrada;
                registro.HoraSalida = nuevaSalida;
                cambios++;
            }

            await _context.SaveChangesAsync();

            TempData["Mensaje"] = cambios == 0
                ? "No había cambios que guardar."
                : "Asistencia guardada. Las horas cumplidas se calcularon automáticamente.";

            return RedirectToAction(nameof(Index), new { fecha = dia.ToString("yyyy-MM-dd"), idInstitucion });
        }

        // ===================== Auxiliares =====================

        private Asistencia NuevoRegistro(int idHorario, DateTime dia)
        {
            var registro = new Asistencia
            {
                IdHorario = idHorario,
                Fecha = dia,
                Estado = true
            };
            _context.Asistencias.Add(registro);
            return registro;
        }

        private static bool TryHora(string? valor, out TimeSpan? hora)
        {
            hora = null;
            if (string.IsNullOrWhiteSpace(valor))
                return true;

            if (TimeSpan.TryParseExact(valor.Trim(), new[] { @"hh\:mm", @"h\:mm", @"hh\:mm\:ss" },
                    CultureInfo.InvariantCulture, out var t) && t < TimeSpan.FromDays(1))
            {
                hora = t;
                return true;
            }

            return false;
        }

        /// <summary>Horarios activos que el usuario actual puede registrar.</summary>
        private IQueryable<Horario> HorariosAlcanceQuery()
        {
            var consulta = _context.Horarios
                .Include(h => h.Asignacion!).ThenInclude(a => a.Voluntario)
                .Include(h => h.Asignacion!).ThenInclude(a => a.Institucion)
                .Include(h => h.Asignacion!).ThenInclude(a => a.GradoSeccion)
                .Where(h =>
                    h.Estado &&
                    h.Asignacion!.Estado &&
                    h.Asignacion.Voluntario!.Estado &&
                    h.Asignacion.Institucion!.Estado);

            if (EsGestion)
                return consulta;

            int idUsuario = IdUsuario;

            if (EsEncargado)
                return consulta.Where(h => h.Asignacion!.Institucion!.IdEncargado == idUsuario);

            return consulta.Where(h => h.Asignacion!.Voluntario!.IdUsuario == idUsuario);
        }

        /// <summary>Arma la pantalla P12 para la fecha indicada. Devuelve null si el encargado no tiene institución.</summary>
        private async Task<AsistenciaPanelVM?> ConstruirAsync(DateTime dia, int? idInstitucion)
        {
            var vm = new AsistenciaPanelVM
            {
                Fecha = dia,
                PuedeElegirInstitucion = EsGestion,
                PuedeJustificar = !EsPonente,
                EsPonente = EsPonente
            };

            var consulta = HorariosAlcanceQuery();

            if (EsGestion)
            {
                var instituciones = await _context.Instituciones
                    .Where(i => i.Estado)
                    .OrderBy(i => i.Nombre)
                    .ToListAsync();

                vm.Instituciones = instituciones
                    .Select(i => new OpcionItem { Id = i.IdInstitucion, Texto = i.Nombre })
                    .ToList();

                var elegida = instituciones.FirstOrDefault(i => i.IdInstitucion == idInstitucion)
                              ?? instituciones.FirstOrDefault();

                vm.IdInstitucion = elegida?.IdInstitucion;
                vm.NombreInstitucion = elegida?.Nombre ?? "";

                if (elegida != null)
                    consulta = consulta.Where(h => h.Asignacion!.IdInstitucion == elegida.IdInstitucion);
            }
            else if (EsEncargado)
            {
                var institucion = await _context.Instituciones
                    .FirstOrDefaultAsync(i => i.IdEncargado == IdUsuario && i.Estado);

                if (institucion == null)
                    return null;

                vm.IdInstitucion = institucion.IdInstitucion;
                vm.NombreInstitucion = institucion.Nombre;
            }
            else
            {
                vm.NombreInstitucion = "Mis horarios";
            }

            var horarios = await consulta.ToListAsync();
            var idsHorarios = horarios.Select(h => h.IdHorario).ToList();

            var inicioSemana = SesionProgramada.InicioSemana(dia);
            var finSemana = inicioSemana.AddDays(6);

            var asistencias = await _context.Asistencias
                .Where(a => a.Estado && idsHorarios.Contains(a.IdHorario) &&
                            a.Fecha >= inicioSemana && a.Fecha <= finSemana)
                .ToListAsync();

            var ahora = DateTime.Now;
            var hastaSemana = finSemana > DateTime.Today ? DateTime.Today : finSemana;

            vm.HorasSemana = SesionProgramada.Calcular(horarios, asistencias, inicioSemana, hastaSemana, ahora)
                .Sum(s => s.Horas);

            vm.Sesiones = SesionProgramada.Calcular(horarios, asistencias, dia, dia, ahora)
                .OrderBy(s => s.Horario.HoraInicio)
                .ThenBy(s => s.Horario.Asignacion!.Voluntario!.Apellidos)
                .ToList();

            return vm;
        }
    }
}


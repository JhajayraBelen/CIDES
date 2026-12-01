using CIDES.Data;
using CIDES.Models;
using CIDES.Services;
using CIDES.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CIDES.Controllers
{
    /// <summary>
    /// RF13 Generar reportes de asistencia, horarios y listas de alumnos en Excel y PDF.
    /// El formato se resuelve con el patrón Strategy (IExportadorReporte).
    /// </summary>
    [Authorize(Roles = "Administrador,Coordinador")]
    public class ReporteController : Controller
    {
        private readonly AppDbContext _context;
        private readonly IEnumerable<IExportadorReporte> _exportadores;

        public ReporteController(AppDbContext context, IEnumerable<IExportadorReporte> exportadores)
        {
            _context = context;
            _exportadores = exportadores;
        }

        // ===================== Pantalla de reportes =====================

        public async Task<IActionResult> Index([FromQuery] FiltroReporte filtro)
        {
            return View(await ConstruirVistaAsync(filtro, mostrarHoras: false));
        }

        /// <summary>RF12: horas cumplidas por voluntario.</summary>
        public async Task<IActionResult> Horas([FromQuery] FiltroReporte filtro)
        {
            return View("Index", await ConstruirVistaAsync(filtro, mostrarHoras: true));
        }

        // ===================== Exportación genérica =====================

        public async Task<IActionResult> Exportar(string tipo, string formato, [FromQuery] FiltroReporte filtro)
        {
            if (filtro.Desde.HasValue && filtro.Hasta.HasValue && filtro.Hasta < filtro.Desde)
            {
                TempData["Error"] = "La fecha final no puede ser anterior a la fecha inicial.";
                return RedirectToAction(nameof(Index), RutaFiltro(filtro));
            }

            var exportador = _exportadores.FirstOrDefault(e =>
                string.Equals(e.Formato, formato, StringComparison.OrdinalIgnoreCase));

            if (exportador == null)
                return BadRequest("Formato no soportado.");

            ReporteTabla? tabla = tipo?.ToLower() switch
            {
                "alumnos" => await TablaAlumnosAsync(filtro),
                "horarios" => await TablaHorariosAsync(filtro),
                "asistencias" => await TablaAsistenciasAsync(filtro),
                "horas" => TablaHoras(await CalcularHorasAsync(filtro), filtro),
                _ => null
            };

            if (tabla == null)
                return BadRequest("Tipo de reporte no soportado.");

            // RF13 – flujo alternativo: sin datos en el rango seleccionado
            if (!tabla.Filas.Any())
            {
                TempData["Aviso"] = $"No se encontraron registros para el reporte de {tipo} con los filtros seleccionados.";
                return RedirectToAction(nameof(Index), RutaFiltro(filtro));
            }

            var archivo = exportador.Exportar(tabla);
            var nombre = $"{tabla.NombreArchivo}_{DateTime.Now:yyyyMMdd}{exportador.Extension}";

            return File(archivo, exportador.ContentType, nombre);
        }

        // Enlaces directos usados desde otras pantallas
        public Task<IActionResult> ExcelAlumnos([FromQuery] FiltroReporte f) => Exportar("alumnos", "excel", f);
        public Task<IActionResult> PdfAlumnos([FromQuery] FiltroReporte f) => Exportar("alumnos", "pdf", f);
        public Task<IActionResult> ExcelHorarios([FromQuery] FiltroReporte f) => Exportar("horarios", "excel", f);
        public Task<IActionResult> PdfHorarios([FromQuery] FiltroReporte f) => Exportar("horarios", "pdf", f);
        public Task<IActionResult> ExcelAsistencias([FromQuery] FiltroReporte f) => Exportar("asistencias", "excel", f);
        public Task<IActionResult> PdfAsistencias([FromQuery] FiltroReporte f) => Exportar("asistencias", "pdf", f);

        // ===================== Construcción de tablas =====================

        private async Task<ReporteTabla> TablaAlumnosAsync(FiltroReporte f)
        {
            var consulta = _context.Alumnos
                .Include(a => a.GradoSeccion!).ThenInclude(g => g.Institucion)
                .Where(a => a.Estado);

            if (f.IdGradoSeccion.HasValue)
                consulta = consulta.Where(a => a.IdGradoSeccion == f.IdGradoSeccion);
            if (f.IdInstitucion.HasValue)
                consulta = consulta.Where(a => a.GradoSeccion!.IdInstitucion == f.IdInstitucion);

            var alumnos = await consulta.ToListAsync();

            alumnos = alumnos
                .OrderBy(a => a.GradoSeccion?.Institucion?.Nombre)
                .ThenBy(a => a.GradoSeccion?.Grado)
                .ThenBy(a => a.GradoSeccion?.Seccion)
                .ThenBy(a => a.Apellidos)
                .ThenBy(a => a.Nombres)
                .ToList();

            var seccion = f.IdGradoSeccion.HasValue ? alumnos.FirstOrDefault()?.GradoSeccion : null;

            return new ReporteTabla
            {
                Titulo = seccion != null ? $"Lista de alumnos {GradoSeccionVM.Texto(seccion)}" : "Lista de alumnos",
                Subtitulo = seccion != null
                    ? seccion.Institucion?.Nombre ?? ""
                    : await DescribirFiltroAsync(f, usaFechas: false),
                NombreArchivo = seccion != null
                    ? $"Alumnos_{seccion.Grado}{seccion.Seccion}".Replace("°", "")
                    : "Reporte_Alumnos",
                Columnas = new[] { "DNI", "Apellidos", "Nombres", "Grado", "Sección", "Institución" },
                Filas = alumnos.Select(a => new[]
                {
                    a.DNI, a.Apellidos, a.Nombres,
                    a.GradoSeccion?.Grado ?? "", a.GradoSeccion?.Seccion ?? "",
                    a.GradoSeccion?.Institucion?.Nombre ?? ""
                }).ToList()
            };
        }

        private async Task<ReporteTabla> TablaHorariosAsync(FiltroReporte f)
        {
            var consulta = _context.Horarios
                .Include(h => h.Asignacion!).ThenInclude(a => a.Voluntario)
                .Include(h => h.Asignacion!).ThenInclude(a => a.Institucion)
                .Include(h => h.Asignacion!).ThenInclude(a => a.GradoSeccion)
                .Where(h => h.Estado && h.Asignacion!.Estado && h.Asignacion.Voluntario!.Estado);

            if (f.IdInstitucion.HasValue)
                consulta = consulta.Where(h => h.Asignacion!.IdInstitucion == f.IdInstitucion);
            if (f.IdVoluntario.HasValue)
                consulta = consulta.Where(h => h.Asignacion!.IdVoluntario == f.IdVoluntario);

            var horarios = (await consulta.ToListAsync())
                .OrderBy(h => h.Asignacion!.Institucion!.Nombre)
                .ThenBy(h => HorarioVM.OrdenDia(h.DiaSemana))
                .ThenBy(h => h.HoraInicio)
                .ToList();

            return new ReporteTabla
            {
                Titulo = "Horario de voluntarios",
                Subtitulo = await DescribirFiltroAsync(f, usaFechas: false),
                NombreArchivo = "Reporte_Horarios",
                Columnas = new[] { "Institución", "Día", "Inicio", "Fin", "Voluntario", "DNI", "Rol", "Sección" },
                Filas = horarios.Select(h =>
                {
                    var v = h.Asignacion!.Voluntario!;
                    return new[]
                    {
                        h.Asignacion.Institucion?.Nombre ?? "", h.DiaSemana,
                        HorarioVM.Hora(h.HoraInicio), HorarioVM.Hora(h.HoraFin),
                        $"{v.Apellidos}, {v.Nombres}", v.DNI, v.Rol,
                        h.Asignacion.GradoSeccion != null ? GradoSeccionVM.Texto(h.Asignacion.GradoSeccion) : "—"
                    };
                }).ToList()
            };
        }

        private async Task<ReporteTabla> TablaAsistenciasAsync(FiltroReporte f)
        {
            var sesiones = await SesionesAsync(f);

            return new ReporteTabla
            {
                Titulo = "Reporte de asistencia",
                Subtitulo = await DescribirFiltroAsync(f, usaFechas: true),
                NombreArchivo = "Reporte_Asistencias",
                Columnas = new[] { "Fecha", "Voluntario", "DNI", "Institución", "Sección", "Horario", "Entrada", "Salida", "Estado", "Horas" },
                Filas = sesiones
                    .OrderBy(s => s.Fecha)
                    .ThenBy(s => s.Horario.HoraInicio)
                    .Select(s =>
                    {
                        var a = s.Horario.Asignacion!;
                        return new[]
                        {
                            s.Fecha.ToString("dd/MM/yyyy"),
                            $"{a.Voluntario!.Apellidos}, {a.Voluntario.Nombres}",
                            a.Voluntario.DNI,
                            a.Institucion?.Nombre ?? "",
                            a.GradoSeccion != null ? GradoSeccionVM.Texto(a.GradoSeccion) : "—",
                            HorarioVM.Rango(s.Horario.HoraInicio, s.Horario.HoraFin),
                            s.Registro?.HoraEntrada?.ToString("HH:mm") ?? "—",
                            s.Registro?.HoraSalida?.ToString("HH:mm") ?? "—",
                            s.Estado == EstadoSesion.EnCurso ? "Pendiente de cierre" : SesionProgramada.TextoEstado(s.Estado),
                            s.Horas > 0 ? s.Horas.ToString("0.00") : "0"
                        };
                    }).ToList()
            };
        }

        private static ReporteTabla TablaHoras(List<HorasVoluntarioVM> horas, FiltroReporte f) => new()
        {
            Titulo = "Horas cumplidas por voluntario",
            Subtitulo = f.Desde.HasValue || f.Hasta.HasValue
                ? $"Del {f.Desde:dd/MM/yyyy} al {f.Hasta:dd/MM/yyyy}"
                : "Todos los registros",
            NombreArchivo = "Reporte_Horas",
            Columnas = new[] { "Voluntario", "DNI", "Rol", "Institución", "Sesiones completas", "Pendientes de cierre", "Justificadas", "Faltas", "Horas" },
            Filas = horas
                .Where(h => h.TotalAsistencias + h.PendientesCierre + h.Justificadas + h.Faltas > 0)
                .Select(h => new[]
                {
                    $"{h.Apellidos}, {h.Nombres}", h.DNI, h.Rol, h.Institucion,
                    h.TotalAsistencias.ToString(), h.PendientesCierre.ToString(),
                    h.Justificadas.ToString(), h.Faltas.ToString(), h.TotalHoras.ToString("0.00")
                }).ToList()
        };

        // ===================== Cálculos =====================

        /// <summary>
        /// Sesiones dentro del filtro. Con fecha inicial se incluyen también las sesiones
        /// sin registro (faltas); sin ella, solo los registros guardados.
        /// </summary>
        private async Task<List<SesionProgramada>> SesionesAsync(FiltroReporte f)
        {
            var consultaHorarios = _context.Horarios
                .Include(h => h.Asignacion!).ThenInclude(a => a.Voluntario)
                .Include(h => h.Asignacion!).ThenInclude(a => a.Institucion)
                .Include(h => h.Asignacion!).ThenInclude(a => a.GradoSeccion)
                .AsQueryable();

            if (f.IdInstitucion.HasValue)
                consultaHorarios = consultaHorarios.Where(h => h.Asignacion!.IdInstitucion == f.IdInstitucion);
            if (f.IdVoluntario.HasValue)
                consultaHorarios = consultaHorarios.Where(h => h.Asignacion!.IdVoluntario == f.IdVoluntario);

            var horarios = await consultaHorarios.ToListAsync();
            var ids = horarios.Select(h => h.IdHorario).ToList();

            var consultaAsistencias = _context.Asistencias
                .Where(a => a.Estado && ids.Contains(a.IdHorario));

            if (f.Desde.HasValue)
                consultaAsistencias = consultaAsistencias.Where(a => a.Fecha >= f.Desde.Value.Date);
            if (f.Hasta.HasValue)
                consultaAsistencias = consultaAsistencias.Where(a => a.Fecha <= f.Hasta.Value.Date);

            var asistencias = await consultaAsistencias.ToListAsync();
            var ahora = DateTime.Now;

            if (f.Desde.HasValue)
            {
                var hasta = (f.Hasta ?? DateTime.Today).Date;
                if (hasta > DateTime.Today) hasta = DateTime.Today;

                var activos = horarios.Where(h =>
                    h.Estado && h.Asignacion!.Estado && h.Asignacion.Voluntario!.Estado);

                var sesiones = SesionProgramada.Calcular(activos, asistencias, f.Desde.Value.Date, hasta, ahora);

                // Registros de horarios que ya no están activos también cuentan
                var cubiertos = sesiones.Select(s => (s.Horario.IdHorario, s.Fecha)).ToHashSet();
                foreach (var a in asistencias.Where(a => !cubiertos.Contains((a.IdHorario, a.Fecha.Date))))
                {
                    var h = horarios.First(x => x.IdHorario == a.IdHorario);
                    sesiones.Add(new SesionProgramada
                    {
                        Horario = h,
                        Fecha = a.Fecha.Date,
                        Registro = a,
                        Estado = SesionProgramada.EstadoDe(h, a.Fecha.Date, a, ahora)
                    });
                }

                return sesiones;
            }

            return asistencias.Select(a =>
            {
                var h = horarios.First(x => x.IdHorario == a.IdHorario);
                return new SesionProgramada
                {
                    Horario = h,
                    Fecha = a.Fecha.Date,
                    Registro = a,
                    Estado = SesionProgramada.EstadoDe(h, a.Fecha.Date, a, ahora)
                };
            }).ToList();
        }

        /// <summary>RF12: acumula las horas cumplidas de cada voluntario.</summary>
        private async Task<List<HorasVoluntarioVM>> CalcularHorasAsync(FiltroReporte f)
        {
            var sesiones = await SesionesAsync(f);

            var consulta = _context.Voluntarios.Where(v => v.Estado && v.Rol != "Encargado");
            if (f.IdVoluntario.HasValue)
                consulta = consulta.Where(v => v.IdVoluntario == f.IdVoluntario);

            var voluntarios = await consulta
                .OrderBy(v => v.Apellidos).ThenBy(v => v.Nombres)
                .ToListAsync();

            var resultado = voluntarios.Select(v =>
            {
                var propias = sesiones.Where(s => s.Horario.Asignacion!.IdVoluntario == v.IdVoluntario).ToList();
                return new HorasVoluntarioVM
                {
                    IdVoluntario = v.IdVoluntario,
                    Nombres = v.Nombres,
                    Apellidos = v.Apellidos,
                    DNI = v.DNI,
                    Rol = v.Rol,
                    Institucion = string.Join(", ", propias
                        .Select(s => s.Horario.Asignacion!.Institucion?.Nombre)
                        .Distinct()),
                    TotalAsistencias = propias.Count(s => s.Estado == EstadoSesion.Asistio),
                    PendientesCierre = propias.Count(s => s.Estado == EstadoSesion.EnCurso),
                    Justificadas = propias.Count(s => s.Estado == EstadoSesion.Justificado),
                    Faltas = propias.Count(s => s.Estado == EstadoSesion.Falto),
                    TotalHoras = Math.Round(propias.Sum(s => s.Horas), 2)
                };
            });

            if (f.IdInstitucion.HasValue)
                resultado = resultado.Where(r => !string.IsNullOrEmpty(r.Institucion));

            return resultado.ToList();
        }

        // ===================== Auxiliares =====================

        private async Task<ReportesVM> ConstruirVistaAsync(FiltroReporte filtro, bool mostrarHoras)
        {
            var vm = new ReportesVM
            {
                Filtro = filtro,
                MostrarHoras = mostrarHoras,
                Instituciones = await _context.Instituciones
                    .Where(i => i.Estado)
                    .OrderBy(i => i.Nombre)
                    .Select(i => new OpcionItem { Id = i.IdInstitucion, Texto = i.Nombre })
                    .ToListAsync(),
                Voluntarios = await _context.Voluntarios
                    .Where(v => v.Estado)
                    .OrderBy(v => v.Apellidos).ThenBy(v => v.Nombres)
                    .Select(v => new OpcionItem { Id = v.IdVoluntario, Texto = v.Apellidos + ", " + v.Nombres })
                    .ToListAsync()
            };

            if (mostrarHoras)
                vm.Horas = await CalcularHorasAsync(filtro);

            return vm;
        }

        private static object RutaFiltro(FiltroReporte f) => new
        {
            desde = f.Desde?.ToString("yyyy-MM-dd"),
            hasta = f.Hasta?.ToString("yyyy-MM-dd"),
            idInstitucion = f.IdInstitucion,
            idVoluntario = f.IdVoluntario
        };

        private async Task<string> DescribirFiltroAsync(FiltroReporte f, bool usaFechas)
        {
            var partes = new List<string>();

            if (f.IdInstitucion.HasValue)
                partes.Add((await _context.Instituciones.FindAsync(f.IdInstitucion.Value))?.Nombre ?? "");
            if (f.IdVoluntario.HasValue)
            {
                var v = await _context.Voluntarios.FindAsync(f.IdVoluntario.Value);
                if (v != null) partes.Add($"{v.Nombres} {v.Apellidos}");
            }
            if (usaFechas && (f.Desde.HasValue || f.Hasta.HasValue))
                partes.Add($"Del {f.Desde:dd/MM/yyyy} al {(f.Hasta ?? DateTime.Today):dd/MM/yyyy}");

            return partes.Any() ? string.Join(" · ", partes.Where(p => p != "")) : "Todas las instituciones";
        }
    }
}

using CIDES.Models;

namespace CIDES.ViewModels
{
    /// <summary>Fila enviada desde la pantalla P12.</summary>
    public class RegistroAsistenciaInput
    {
        public int IdHorario { get; set; }
        public string? Entrada { get; set; }
        public string? Salida { get; set; }
        public bool Seleccionado { get; set; }
    }

    /// <summary>P12 · Registro de entrada y salida.</summary>
    public class AsistenciaPanelVM
    {
        public DateTime Fecha { get; set; } = DateTime.Today;
        public int? IdInstitucion { get; set; }
        public string NombreInstitucion { get; set; } = string.Empty;
        public bool PuedeElegirInstitucion { get; set; }
        public bool PuedeJustificar { get; set; }
        public bool EsPonente { get; set; }
        public List<OpcionItem> Instituciones { get; set; } = new();

        public List<SesionProgramada> Sesiones { get; set; } = new();
        public double HorasSemana { get; set; }

        /// <summary>Valores escritos por el usuario cuando hay que volver a mostrar el formulario.</summary>
        public Dictionary<int, RegistroAsistenciaInput> Valores { get; set; } = new();
        public List<string> Errores { get; set; } = new();

        public string EntradaDe(SesionProgramada s) =>
            Valores.TryGetValue(s.Horario.IdHorario, out var v)
                ? v.Entrada ?? ""
                : s.Registro?.HoraEntrada?.ToString("HH:mm") ?? "";

        public string SalidaDe(SesionProgramada s) =>
            Valores.TryGetValue(s.Horario.IdHorario, out var v)
                ? v.Salida ?? ""
                : s.Registro?.HoraSalida?.ToString("HH:mm") ?? "";
    }

    public enum EstadoSesion
    {
        SinRegistro,
        EnCurso,
        Asistio,
        Falto,
        Justificado
    }

    /// <summary>
    /// Una sesión programada (horario + fecha) con su registro, si existe.
    /// Cruza los horarios con los registros de asistencia para obtener el estado
    /// de cada sesión y sus horas (RF11, RF12, RF14).
    /// </summary>
    public class SesionProgramada
    {
        public Horario Horario { get; set; } = null!;
        public DateTime Fecha { get; set; }
        public Asistencia? Registro { get; set; }
        public EstadoSesion Estado { get; set; }
        public double Horas => Registro?.HorasCumplidas ?? 0;
        public DateTime Fin => Fecha.Date + Horario.HoraFin;

        // ===================== Cálculo de sesiones =====================

        public static EstadoSesion EstadoDe(Horario horario, DateTime fecha, Asistencia? registro, DateTime ahora)
        {
            if (registro != null)
            {
                if (registro.TipoRegistro == Asistencia.TipoJustificado) return EstadoSesion.Justificado;
                if (registro.TipoRegistro == Asistencia.TipoFalta) return EstadoSesion.Falto;
                if (registro.HoraEntrada.HasValue && registro.HoraSalida.HasValue) return EstadoSesion.Asistio;
                if (registro.HoraEntrada.HasValue) return EstadoSesion.EnCurso;
            }

            return fecha.Date + horario.HoraFin <= ahora
                ? EstadoSesion.Falto
                : EstadoSesion.SinRegistro;
        }

        /// <summary>
        /// Genera las sesiones entre <paramref name="desde"/> y <paramref name="hasta"/> (inclusive).
        /// </summary>
        public static List<SesionProgramada> Calcular(
            IEnumerable<Horario> horarios,
            IEnumerable<Asistencia> asistencias,
            DateTime desde,
            DateTime hasta,
            DateTime ahora)
        {
            var registros = asistencias
                .Where(a => a.Estado)
                .GroupBy(a => (a.IdHorario, a.Fecha.Date))
                .ToDictionary(g => g.Key, g => g.OrderByDescending(a => a.IdAsistencia).First());

            var lista = new List<SesionProgramada>();
            var horariosLista = horarios.ToList();

            for (var fecha = desde.Date; fecha <= hasta.Date; fecha = fecha.AddDays(1))
            {
                string dia = Dia(fecha.DayOfWeek);

                foreach (var h in horariosLista.Where(h =>
                    string.Equals(h.DiaSemana?.Trim(), dia, StringComparison.OrdinalIgnoreCase)))
                {
                    registros.TryGetValue((h.IdHorario, fecha), out var registro);

                    lista.Add(new SesionProgramada
                    {
                        Horario = h,
                        Fecha = fecha,
                        Registro = registro,
                        Estado = EstadoDe(h, fecha, registro, ahora)
                    });
                }
            }

            return lista
                .OrderBy(s => s.Fecha)
                .ThenBy(s => s.Horario.HoraInicio)
                .ToList();
        }

        // ===================== Presentación del estado =====================

        public static string TagEstado(EstadoSesion estado) => estado switch
        {
            EstadoSesion.Asistio => "tag tag-ok",
            EstadoSesion.EnCurso => "tag tag-info",
            EstadoSesion.Falto => "tag tag-danger",
            EstadoSesion.Justificado => "tag tag-purple",
            _ => "tag tag-neutral"
        };

        public static string TextoEstado(EstadoSesion estado, bool vistaEncargado = false) => estado switch
        {
            EstadoSesion.Asistio => vistaEncargado ? "Registrado" : "Asistió",
            EstadoSesion.EnCurso => "En curso",
            EstadoSesion.Falto => "Faltó",
            EstadoSesion.Justificado => "Justificado",
            _ => "Sin registrar"
        };

        // ===================== Fechas =====================

        public static string Dia(DayOfWeek dia) => dia switch
        {
            DayOfWeek.Monday => "Lunes",
            DayOfWeek.Tuesday => "Martes",
            DayOfWeek.Wednesday => "Miércoles",
            DayOfWeek.Thursday => "Jueves",
            DayOfWeek.Friday => "Viernes",
            DayOfWeek.Saturday => "Sábado",
            _ => "Domingo"
        };

        /// <summary>Lunes de la semana de la fecha indicada.</summary>
        public static DateTime InicioSemana(DateTime fecha)
        {
            int diferencia = ((int)fecha.DayOfWeek + 6) % 7;
            return fecha.Date.AddDays(-diferencia);
        }
    }
}

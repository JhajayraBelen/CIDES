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
    /// RF09 Generar cartas de presentación y RF10 Controlar su envío (pantalla P05).
    /// </summary>
    [Authorize(Roles = "Administrador,Coordinador")]
    public class CartaController : Controller
    {
        private readonly AppDbContext _context;
        private readonly IGeneradorCartaPdf _generador;

        public CartaController(AppDbContext context, IGeneradorCartaPdf generador)
        {
            _context = context;
            _generador = generador;
        }

        private IQueryable<CartaPresentacion> CartasConDatos() =>
            _context.CartasPresentacion
                .Include(c => c.Asignacion!).ThenInclude(a => a.Voluntario)
                .Include(c => c.Asignacion!).ThenInclude(a => a.Institucion)
                .Include(c => c.Asignacion!).ThenInclude(a => a.GradoSeccion);

        // P05 · Cartas del ciclo + vista previa
        public async Task<IActionResult> Index(int? id, bool todas = false)
        {
            var hoy = DateTime.Today;
            var inicioCiclo = CartasPanelVM.InicioCiclo(hoy);

            var consulta = CartasConDatos();
            if (!todas)
                consulta = consulta.Where(c => c.FechaGeneracion >= inicioCiclo);

            var cartas = await consulta
                .OrderBy(c => c.Estado == "Generada" ? 0 : c.Estado == "Enviada" ? 1 : 2)
                .ThenByDescending(c => c.FechaGeneracion)
                .ToListAsync();

            var vm = new CartasPanelVM
            {
                Ciclo = CartasPanelVM.CicloDe(hoy),
                VerTodas = todas,
                Cartas = cartas
            };

            vm.Seleccionada = cartas.FirstOrDefault(c => c.IdCarta == id)
                              ?? (id.HasValue ? await CartasConDatos().FirstOrDefaultAsync(c => c.IdCarta == id) : null)
                              ?? cartas.FirstOrDefault();

            if (vm.Seleccionada != null)
                vm.Datos = await DatosDeAsync(vm.Seleccionada);

            // Asignaciones activas que aún no tienen carta en este ciclo
            var conCarta = await _context.CartasPresentacion
                .Where(c => c.FechaGeneracion >= inicioCiclo)
                .Select(c => c.IdAsignacion)
                .ToListAsync();

            var asignaciones = await _context.AsignacionesVoluntarios
                .Include(a => a.Voluntario)
                .Include(a => a.Institucion)
                .Include(a => a.GradoSeccion)
                .Where(a => a.Estado && a.Voluntario!.Estado && a.Institucion!.Estado)
                .ToListAsync();

            vm.AsignacionesDisponibles = asignaciones
                .Where(a => !conCarta.Contains(a.IdAsignacion))
                .OrderBy(a => a.Institucion!.Nombre)
                .ThenBy(a => a.Voluntario!.Apellidos)
                .Select(a => new OpcionItem
                {
                    Id = a.IdAsignacion,
                    Texto = $"{a.Voluntario!.Apellidos}, {a.Voluntario.Nombres} · {a.Voluntario.Rol}" +
                            (a.GradoSeccion != null ? $" · {GradoSeccionVM.Texto(a.GradoSeccion)}" : ""),
                    Dato = a.Institucion!.Nombre
                })
                .ToList();

            return View(vm);
        }

        /// <summary>Compatibilidad con el enlace anterior de seguimiento.</summary>
        public IActionResult Seguimiento() => RedirectToAction(nameof(Index));

        // RF09 · Generar carta
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Generar(int idAsignacion)
        {
            var asignacion = await _context.AsignacionesVoluntarios
                .Include(a => a.Voluntario)
                .Include(a => a.Institucion)
                .FirstOrDefaultAsync(a =>
                    a.IdAsignacion == idAsignacion &&
                    a.Estado &&
                    a.Voluntario!.Estado &&
                    a.Institucion!.Estado);

            if (asignacion == null)
            {
                TempData["Error"] = "Seleccione un voluntario asignado a una institución activa.";
                return RedirectToAction(nameof(Index));
            }

            // RF09 – flujo alternativo: faltan datos obligatorios de la institución
            var inst = asignacion.Institucion!;
            var faltantes = new List<string>();
            if (string.IsNullOrWhiteSpace(inst.Nombre)) faltantes.Add("nombre");
            if (string.IsNullOrWhiteSpace(inst.Director)) faltantes.Add("director(a)");
            if (string.IsNullOrWhiteSpace(inst.Direccion)) faltantes.Add("dirección");

            if (faltantes.Any())
            {
                TempData["Error"] =
                    $"Complete los datos de {inst.Nombre} antes de generar la carta: falta {string.Join(", ", faltantes)}.";
                return RedirectToAction("Edit", "Institucion", new { id = inst.IdInstitucion });
            }

            var inicioCiclo = CartasPanelVM.InicioCiclo(DateTime.Today);

            var existente = await _context.CartasPresentacion
                .FirstOrDefaultAsync(c =>
                    c.IdAsignacion == idAsignacion &&
                    c.FechaGeneracion >= inicioCiclo);

            if (existente != null)
            {
                TempData["Aviso"] = "Este voluntario ya tiene una carta generada en el ciclo actual.";
                return RedirectToAction(nameof(Index), new { id = existente.IdCarta });
            }

            var carta = new CartaPresentacion
            {
                IdAsignacion = asignacion.IdAsignacion,
                FechaGeneracion = DateTime.Now,
                Estado = "Generada"
            };

            _context.CartasPresentacion.Add(carta);
            await _context.SaveChangesAsync();

            TempData["Mensaje"] = "Carta generada. Revise la vista previa y descárguela en PDF para su firma.";
            return RedirectToAction(nameof(Index), new { id = carta.IdCarta });
        }

        // RF09 · Descargar PDF (no crea registros nuevos)
        [HttpGet]
        public async Task<IActionResult> Pdf(int id)
        {
            var carta = await CartasConDatos().FirstOrDefaultAsync(c => c.IdCarta == id);

            if (carta == null)
                return NotFound();

            var datos = await DatosDeAsync(carta);
            var pdf = _generador.Generar(datos);

            var v = carta.Asignacion!.Voluntario!;
            return File(pdf, "application/pdf", $"Carta_{v.Apellidos}_{v.Nombres}.pdf".Replace(' ', '_'));
        }

        // RF10 · Controlar el envío (Generada → Enviada → Recibida)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ActualizarEstado(int id, string estado)
        {
            var carta = await _context.CartasPresentacion.FindAsync(id);

            if (carta == null)
                return NotFound();

            if (estado == "Enviada" && carta.Estado == "Generada")
            {
                carta.Estado = "Enviada";
                carta.FechaEnvio = DateTime.Now;
            }
            else if (estado == "Recibida" && carta.Estado == "Enviada")
            {
                carta.Estado = "Recibida";
                carta.FechaRecepcion = DateTime.Now;
            }
            else if (estado == "Recibida" && carta.Estado == "Generada")
            {
                // RF10 – flujo alternativo: se advierte la secuencia lógica
                TempData["Error"] = "Primero marque la carta como enviada; no se puede recibir una carta que no se envió.";
                return RedirectToAction(nameof(Index), new { id });
            }
            else
            {
                TempData["Error"] = "El cambio de estado no es válido.";
                return RedirectToAction(nameof(Index), new { id });
            }

            await _context.SaveChangesAsync();

            TempData["Mensaje"] = $"Carta marcada como {estado.ToLower()} el {DateTime.Now:dd/MM/yyyy}.";
            return RedirectToAction(nameof(Index), new { id });
        }

        private async Task<DatosCarta> DatosDeAsync(CartaPresentacion carta)
        {
            var a = carta.Asignacion!;
            var jefa = await _context.Usuarios
                .Where(u => u.Rol == "Administrador" && u.Estado)
                .OrderBy(u => u.IdUsuario)
                .Select(u => u.Nombres.Trim() + " " + u.Apellidos.Trim())
                .FirstOrDefaultAsync();

            return new DatosCarta
            {
                Fecha = carta.FechaGeneracion,
                Ciclo = CartasPanelVM.CicloDe(carta.FechaGeneracion),
                Director = a.Institucion?.Director ?? "",
                Institucion = a.Institucion?.Nombre ?? "",
                Direccion = a.Institucion?.Direccion ?? "",
                Voluntario = $"{a.Voluntario?.Nombres} {a.Voluntario?.Apellidos}",
                DNI = a.Voluntario?.DNI ?? "",
                Rol = a.Voluntario?.Rol ?? "",
                Seccion = a.GradoSeccion != null ? GradoSeccionVM.Texto(a.GradoSeccion) : null,
                NombreJefa = jefa ?? "Jefa de la Gerencia"
            };
        }
    }
}

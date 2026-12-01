
using CIDES.Data;
using CIDES.Models;
using CIDES.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CIDES.Controllers
{
    [Authorize(Roles = "Administrador,Coordinador")]
    public class VoluntarioController : Controller
    {
        private readonly AppDbContext _context;

        public VoluntarioController(AppDbContext context)
        {
            _context = context;
        }

        // P09 · Voluntarios y asignaciones
        public async Task<IActionResult> Index(string? buscar, string? tipo, int? asignar)
        {
            var consulta = _context.Voluntarios.AsQueryable();

            if (!string.IsNullOrWhiteSpace(buscar))
            {
                var texto = buscar.Trim();
                consulta = consulta.Where(v =>
                    v.DNI.Contains(texto) ||
                    v.Nombres.Contains(texto) ||
                    v.Apellidos.Contains(texto));
            }

            if (!string.IsNullOrWhiteSpace(tipo))
                consulta = consulta.Where(v => v.Rol == tipo);

            var voluntarios = await consulta
                .OrderByDescending(v => v.Estado)
                .ThenBy(v => v.Apellidos)
                .ThenBy(v => v.Nombres)
                .ToListAsync();

            var asignaciones = await _context.AsignacionesVoluntarios
                .Include(a => a.Institucion)
                .Include(a => a.GradoSeccion)
                .Where(a => a.Estado)
                .ToListAsync();

            var vm = new VoluntariosPanelVM
            {
                Buscar = buscar,
                Tipo = tipo,
                TotalRegistrados = voluntarios.Count,
                Voluntarios = voluntarios.Select(v => new VoluntarioFilaItem
                {
                    Voluntario = v,
                    Asignaciones = asignaciones
                        .Where(a => a.IdVoluntario == v.IdVoluntario)
                        .OrderBy(a => a.Institucion?.Nombre)
                        .ToList()
                }).ToList(),
                Asignacion = new AsignacionVM { IdVoluntario = asignar ?? 0 },
                Opciones = await AsignacionOpcionesVM.CargarAsync(_context)
            };

            return View(vm);
        }

        public IActionResult Create()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(VoluntarioVM modelo)
        {
            if (!ModelState.IsValid)
                return View(modelo);

            var dni = modelo.DNI.Trim();

            var existe = await _context.Voluntarios
                .AnyAsync(v => v.DNI == dni);

            if (existe)
            {
                ModelState.AddModelError("DNI",
                    "Este DNI ya se encuentra registrado.");

                return View(modelo);
            }

            var voluntario = new Voluntario
            {
                DNI = dni,
                Nombres = modelo.Nombres.Trim(),
                Apellidos = modelo.Apellidos.Trim(),
                Rol = modelo.Rol,
                Telefono = modelo.Telefono.Trim(),
                Estado = true
            };

            _context.Voluntarios.Add(voluntario);
            await _context.SaveChangesAsync();

            TempData["Mensaje"] = "Voluntario registrado. Ahora puede asignarlo a una institución.";

            return RedirectToAction(nameof(Index), new { asignar = voluntario.IdVoluntario });
        }

        public async Task<IActionResult> Edit(int id)
        {
            var voluntario = await _context.Voluntarios.FindAsync(id);

            if (voluntario == null)
                return NotFound();

            return View(new VoluntarioVM
            {
                DNI = voluntario.DNI,
                Nombres = voluntario.Nombres,
                Apellidos = voluntario.Apellidos,
                Rol = voluntario.Rol,
                Telefono = voluntario.Telefono
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, VoluntarioVM modelo)
        {
            if (!ModelState.IsValid)
                return View(modelo);

            var voluntario = await _context.Voluntarios.FindAsync(id);

            if (voluntario == null)
                return NotFound();

            var dni = modelo.DNI.Trim();

            var duplicado = await _context.Voluntarios
                .AnyAsync(v => v.IdVoluntario != id && v.DNI == dni);

            if (duplicado)
            {
                ModelState.AddModelError("DNI",
                    "Este DNI ya se encuentra registrado.");

                return View(modelo);
            }

            voluntario.DNI = dni;
            voluntario.Nombres = modelo.Nombres.Trim();
            voluntario.Apellidos = modelo.Apellidos.Trim();
            voluntario.Rol = modelo.Rol;
            voluntario.Telefono = modelo.Telefono.Trim();

            await _context.SaveChangesAsync();

            TempData["Mensaje"] = "Voluntario actualizado correctamente.";

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CambiarEstado(int id)
        {
            var voluntario = await _context.Voluntarios.FindAsync(id);

            if (voluntario == null)
                return NotFound();

            voluntario.Estado = !voluntario.Estado;

            await _context.SaveChangesAsync();

            TempData["Mensaje"] = "Estado actualizado correctamente.";

            return RedirectToAction(nameof(Index));
        }
    }
}

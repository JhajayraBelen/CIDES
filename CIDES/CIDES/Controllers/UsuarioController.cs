
using CIDES.Data;
using CIDES.Models;
using CIDES.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace CIDES.Controllers
{
    [Authorize(Roles = "Administrador")]
    public class UsuarioController : Controller
    {
        private readonly AppDbContext _context;
        private readonly IPasswordHasher<Usuario> _hasher;

        public UsuarioController(
            AppDbContext context,
            IPasswordHasher<Usuario> hasher)
        {
            _context = context;
            _hasher = hasher;
        }

        private async Task CargarListasAsync(
            int? idVoluntario = null,
            int? idInstitucion = null,
            int? idUsuario = null)
        {
            var voluntarios = await _context.Voluntarios
                .Where(v => v.Estado &&
                    v.Rol != "Encargado" &&
                    (v.IdUsuario == null || v.IdUsuario == idUsuario))
                .OrderBy(v => v.Apellidos)
                .ToListAsync();

            ViewBag.Voluntarios = new SelectList(
                voluntarios.Select(v => new SelectListItem
                {
                    Value = v.IdVoluntario.ToString(),
                    Text = $"{v.Apellidos}, {v.Nombres} · {v.Rol} · DNI {v.DNI}"
                }),
                "Value",
                "Text",
                idVoluntario);

            var instituciones = await _context.Instituciones
                .Where(i => i.Estado &&
                    (i.IdEncargado == null || i.IdEncargado == idUsuario))
                .OrderBy(i => i.Nombre)
                .ToListAsync();

            ViewBag.Instituciones = new SelectList(
                instituciones,
                "IdInstitucion",
                "Nombre",
                idInstitucion);
        }

        private async Task<bool> ValidarVinculacionAsync(
            UsuarioVM modelo,
            int? idUsuario = null)
        {
            if (modelo.Rol == "Ponente")
            {
                if (!modelo.IdVoluntario.HasValue)
                {
                    ModelState.AddModelError(
                        "IdVoluntario",
                        "Seleccione el voluntario correspondiente.");
                    return false;
                }

                bool valido = await _context.Voluntarios.AnyAsync(v =>
                    v.IdVoluntario == modelo.IdVoluntario &&
                    v.Estado &&
                    v.Rol != "Encargado" &&
                    (v.IdUsuario == null || v.IdUsuario == idUsuario));

                if (!valido)
                {
                    ModelState.AddModelError(
                        "IdVoluntario",
                        "El voluntario no está disponible para vincularse.");
                    return false;
                }
            }
            else if (modelo.Rol == "Encargado")
            {
                if (!modelo.IdInstitucion.HasValue)
                {
                    ModelState.AddModelError(
                        "IdInstitucion",
                        "Seleccione la institución correspondiente.");
                    return false;
                }

                bool valido = await _context.Instituciones.AnyAsync(i =>
                    i.IdInstitucion == modelo.IdInstitucion &&
                    i.Estado &&
                    (i.IdEncargado == null || i.IdEncargado == idUsuario));

                if (!valido)
                {
                    ModelState.AddModelError(
                        "IdInstitucion",
                        "La institución no está disponible para asignar.");
                    return false;
                }
            }

            return true;
        }

        // P07 · Usuarios y roles
        public async Task<IActionResult> Index(string? buscar, string? rol)
        {
            var consulta = _context.Usuarios.AsQueryable();

            if (!string.IsNullOrWhiteSpace(buscar))
            {
                var texto = buscar.Trim();
                consulta = consulta.Where(u =>
                    u.Nombres.Contains(texto) ||
                    u.Apellidos.Contains(texto) ||
                    u.Correo.Contains(texto));
            }

            if (!string.IsNullOrWhiteSpace(rol))
                consulta = consulta.Where(u => u.Rol == rol);

            var usuarios = await consulta.ToListAsync();

            var instituciones = await _context.Instituciones
                .Where(i => i.IdEncargado != null)
                .Select(i => new { i.IdEncargado, i.Nombre })
                .ToListAsync();

            var vinculos = await _context.Voluntarios
                .Where(v => v.IdUsuario != null)
                .Select(v => new { v.IdUsuario, v.IdVoluntario })
                .ToListAsync();

            var asignaciones = await _context.AsignacionesVoluntarios
                .Include(a => a.Institucion)
                .Where(a => a.Estado)
                .Select(a => new { a.IdVoluntario, Nombre = a.Institucion!.Nombre })
                .ToListAsync();

            string InstitucionDe(Usuario u)
            {
                if (u.Rol == "Administrador" || u.Rol == "Coordinador")
                    return "Todas";

                if (u.Rol == "Encargado")
                    return instituciones.FirstOrDefault(i => i.IdEncargado == u.IdUsuario)?.Nombre
                           ?? "Sin vincular";

                var idVoluntario = vinculos.FirstOrDefault(v => v.IdUsuario == u.IdUsuario)?.IdVoluntario;
                var nombres = asignaciones
                    .Where(a => a.IdVoluntario == idVoluntario)
                    .Select(a => a.Nombre)
                    .Distinct()
                    .ToList();

                return nombres.Any() ? string.Join(", ", nombres) : "Sin asignar";
            }

            int Orden(string r) => r switch
            {
                "Administrador" => 0,
                "Coordinador" => 1,
                "Encargado" => 2,
                _ => 3
            };

            return View(new UsuariosPanelVM
            {
                Buscar = buscar,
                Rol = rol,
                Filas = usuarios
                    .OrderBy(u => Orden(u.Rol))
                    .ThenBy(u => u.Apellidos)
                    .Select(u => new UsuarioFilaItem
                    {
                        Usuario = u,
                        InstitucionAsignada = InstitucionDe(u)
                    })
                    .ToList()
            });
        }

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            await CargarListasAsync();
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(UsuarioVM modelo)
        {
            if (!ModelState.IsValid ||
                !await ValidarVinculacionAsync(modelo))
            {
                await CargarListasAsync(
                    modelo.IdVoluntario,
                    modelo.IdInstitucion);
                return View(modelo);
            }

            var correo = modelo.Correo.Trim().ToLower() + "@cides.com";

            if (await _context.Usuarios.AnyAsync(u => u.Correo == correo))
            {
                ModelState.AddModelError("Correo", "Este correo ya está registrado.");
                await CargarListasAsync(modelo.IdVoluntario, modelo.IdInstitucion);
                return View(modelo);
            }

            string nombres = modelo.Nombres.Trim();
            string apellidos = modelo.Apellidos.Trim();

            bool personaExiste = await _context.Usuarios.AnyAsync(u =>
                u.Nombres.ToLower() == nombres.ToLower() &&
                u.Apellidos.ToLower() == apellidos.ToLower());

            if (personaExiste)
            {
                ModelState.AddModelError(
                    "Nombres",
                    "Ya existe un usuario con estos nombres y apellidos.");

                await CargarListasAsync(modelo.IdVoluntario, modelo.IdInstitucion);
                return View(modelo);
            }

            var rolesPermitidos = new[]
            {
                "Administrador", "Coordinador", "Encargado", "Ponente"
            };

            if (!rolesPermitidos.Contains(modelo.Rol))
            {
                ModelState.AddModelError("Rol", "Rol no válido.");
                await CargarListasAsync(modelo.IdVoluntario, modelo.IdInstitucion);
                return View(modelo);
            }

            var usuario = new Usuario
            {
                Nombres = nombres,
                Apellidos = apellidos,
                Correo = correo,
                Rol = modelo.Rol,
                Estado = true
            };

            usuario.PasswordHash = _hasher.HashPassword(usuario, modelo.Password);

            _context.Usuarios.Add(usuario);
            await _context.SaveChangesAsync();

            if (modelo.Rol == "Ponente")
            {
                var voluntario = await _context.Voluntarios
                    .FindAsync(modelo.IdVoluntario);

                voluntario!.IdUsuario = usuario.IdUsuario;
            }
            else if (modelo.Rol == "Encargado")
            {
                var institucion = await _context.Instituciones
                    .FindAsync(modelo.IdInstitucion);

                institucion!.IdEncargado = usuario.IdUsuario;
            }

            await _context.SaveChangesAsync();

            TempData["Mensaje"] = "Usuario registrado correctamente.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var usuario = await _context.Usuarios.FindAsync(id);

            if (usuario == null)
                return NotFound();

            var modelo = new UsuarioVM
            {
                Nombres = usuario.Nombres,
                Apellidos = usuario.Apellidos,
                Correo = usuario.Correo.Replace("@cides.com", ""),
                Rol = usuario.Rol
            };

            if (usuario.Rol == "Ponente")
            {
                modelo.IdVoluntario = await _context.Voluntarios
                    .Where(v => v.IdUsuario == id)
                    .Select(v => (int?)v.IdVoluntario)
                    .FirstOrDefaultAsync();
            }
            else if (usuario.Rol == "Encargado")
            {
                modelo.IdInstitucion = await _context.Instituciones
                    .Where(i => i.IdEncargado == id)
                    .Select(i => (int?)i.IdInstitucion)
                    .FirstOrDefaultAsync();
            }

            await CargarListasAsync(
                modelo.IdVoluntario,
                modelo.IdInstitucion,
                id);

            ViewBag.IdUsuario = id;
            return View(modelo);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, UsuarioVM modelo)
        {
            ModelState.Remove(nameof(modelo.Password));

            var usuario = await _context.Usuarios.FindAsync(id);

            if (usuario == null)
                return NotFound();

            if (!ModelState.IsValid ||
                !await ValidarVinculacionAsync(modelo, id))
            {
                await CargarListasAsync(
                    modelo.IdVoluntario,
                    modelo.IdInstitucion,
                    id);

                ViewBag.IdUsuario = id;
                return View(modelo);
            }

            var correo = modelo.Correo.Trim().ToLower() + "@cides.com";

            if (await _context.Usuarios.AnyAsync(u =>
                u.Correo == correo && u.IdUsuario != id))
            {
                ModelState.AddModelError("Correo", "Correo ya registrado.");
                await CargarListasAsync(modelo.IdVoluntario, modelo.IdInstitucion, id);
                ViewBag.IdUsuario = id;
                return View(modelo);
            }

            string nombres = modelo.Nombres.Trim();
            string apellidos = modelo.Apellidos.Trim();

            bool personaExiste = await _context.Usuarios.AnyAsync(u =>
                u.IdUsuario != id &&
                u.Nombres.ToLower() == nombres.ToLower() &&
                u.Apellidos.ToLower() == apellidos.ToLower());

            if (personaExiste)
            {
                ModelState.AddModelError(
                    "Nombres",
                    "Ya existe otro usuario con estos nombres y apellidos.");

                await CargarListasAsync(modelo.IdVoluntario, modelo.IdInstitucion, id);
                ViewBag.IdUsuario = id;
                return View(modelo);
            }

            var rolesPermitidos = new[]
            {
                "Administrador", "Coordinador", "Encargado", "Ponente"
            };

            if (!rolesPermitidos.Contains(modelo.Rol))
            {
                ModelState.AddModelError("Rol", "Rol no válido.");
                await CargarListasAsync(modelo.IdVoluntario, modelo.IdInstitucion, id);
                ViewBag.IdUsuario = id;
                return View(modelo);
            }

            // Retirar las vinculaciones anteriores del usuario.
            var voluntarioAnterior = await _context.Voluntarios
                .FirstOrDefaultAsync(v => v.IdUsuario == id);

            if (voluntarioAnterior != null)
                voluntarioAnterior.IdUsuario = null;

            var institucionAnterior = await _context.Instituciones
                .FirstOrDefaultAsync(i => i.IdEncargado == id);

            if (institucionAnterior != null)
                institucionAnterior.IdEncargado = null;

            usuario.Nombres = nombres;
            usuario.Apellidos = apellidos;
            usuario.Correo = correo;
            usuario.Rol = modelo.Rol;

            if (modelo.Rol == "Ponente")
            {
                var voluntario = await _context.Voluntarios
                    .FindAsync(modelo.IdVoluntario);

                voluntario!.IdUsuario = id;
            }
            else if (modelo.Rol == "Encargado")
            {
                var institucion = await _context.Instituciones
                    .FindAsync(modelo.IdInstitucion);

                institucion!.IdEncargado = id;
            }

            await _context.SaveChangesAsync();

            TempData["Mensaje"] = "Usuario actualizado correctamente.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Eliminar(int id)
        {
            var usuario = await _context.Usuarios.FindAsync(id);

            if (usuario == null)
                return NotFound();

            if (usuario.Rol == "Administrador")
            {
                TempData["Error"] = "No se puede eliminar un administrador.";
                return RedirectToAction(nameof(Index));
            }

            bool estaVinculado =
                await _context.Voluntarios.AnyAsync(v => v.IdUsuario == id) ||
                await _context.Instituciones.AnyAsync(i => i.IdEncargado == id);

            if (estaVinculado)
            {
                TempData["Error"] =
                    "No se puede eliminar este usuario mientras tenga una vinculación. Cambie su rol o desvincúlelo primero.";
                return RedirectToAction(nameof(Index));
            }

            _context.Usuarios.Remove(usuario);
            await _context.SaveChangesAsync();

            TempData["Mensaje"] = "Usuario eliminado correctamente.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CambiarEstado(int id)
        {
            var usuario = await _context.Usuarios.FindAsync(id);

            if (usuario == null)
                return NotFound();

            var idActual = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (idActual == id.ToString())
            {
                TempData["Error"] = "No puedes desactivar tu propia cuenta.";
                return RedirectToAction(nameof(Index));
            }

            usuario.Estado = !usuario.Estado;

            await _context.SaveChangesAsync();

            TempData["Mensaje"] = usuario.Estado
                ? "Usuario activado."
                : "Usuario desactivado.";

            return RedirectToAction(nameof(Index));
        }
    }
}

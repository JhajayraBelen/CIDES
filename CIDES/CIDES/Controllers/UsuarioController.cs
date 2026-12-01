using CIDES.Data;
using CIDES.Models;
using CIDES.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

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

        public async Task<IActionResult> Index()
        {
            var usuarios = await _context.Usuarios
                .OrderBy(u => u.Apellidos)
                .ToListAsync();

            return View(usuarios);
        }

        [HttpGet]
        public IActionResult Create()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(UsuarioVM modelo)
        {
            if (!ModelState.IsValid)
                return View(modelo);

            var correo = modelo.Correo.Trim().ToLower() + "@cides.com";

            bool existe = await _context.Usuarios
                .AnyAsync(u => u.Correo == correo);

            if (existe)
            {
                ModelState.AddModelError(
                    "Correo", "Este correo ya está registrado.");

                return View(modelo);
            }


            string nombres = modelo.Nombres.Trim();
            string apellidos = modelo.Apellidos.Trim();

            bool personaExiste = await _context.Usuarios.AnyAsync(u =>
                u.Nombres.ToLower() == nombres.ToLower() &&
                u.Apellidos.ToLower() == apellidos.ToLower());
            if (personaExiste)
            {
                ModelState.AddModelError("Nombres",
                    "Ya existe un usuario con estos nombres y apellidos.");

                return View(modelo);
            }

            var rolesPermitidos = new[]
            {
                "Administrador",
                "Coordinador",
                "Encargado",
                "Ponente"
            };

            if (!rolesPermitidos.Contains(modelo.Rol))
            {
                ModelState.AddModelError("Rol", "Rol no válido.");
                return View(modelo);
            }

            var usuario = new Usuario
            {
                Nombres = modelo.Nombres.Trim(),
                Apellidos = modelo.Apellidos.Trim(),
                Correo = correo,
                Rol = modelo.Rol,
                Estado = true
            };

            usuario.PasswordHash = _hasher.HashPassword(
                usuario, modelo.Password);

            _context.Usuarios.Add(usuario);
            await _context.SaveChangesAsync();

            TempData["Mensaje"] = "Usuario registrado correctamente.";

            return RedirectToAction(nameof(Index));
        }

        // EDITAR USUARIO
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

            ViewBag.IdUsuario = id;

            return View(modelo);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, UsuarioVM modelo)
        {
            ModelState.Remove(nameof(modelo.Password));

            if (!ModelState.IsValid)
            {
                ViewBag.IdUsuario = id;
                return View(modelo);
            }

            var usuario = await _context.Usuarios.FindAsync(id);

            if (usuario == null)
                return NotFound();

            var correo = modelo.Correo.Trim().ToLower() + "@cides.com";

            if (await _context.Usuarios.AnyAsync(u =>
                u.Correo == correo && u.IdUsuario != id))
            {
                ModelState.AddModelError("Correo", "Correo ya registrado.");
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
                ModelState.AddModelError("Nombres",
                    "Ya existe otro usuario con estos nombres y apellidos.");

                ViewBag.IdUsuario = id;
                return View(modelo);
            }


            var rolesPermitidos = new[]
            {
                "Administrador",
                "Coordinador",
                "Encargado",
                "Ponente"
            };

            if (!rolesPermitidos.Contains(modelo.Rol))
            {
                ModelState.AddModelError("Rol", "Rol no válido.");
                ViewBag.IdUsuario = id;
                return View(modelo);
            }

            usuario.Nombres = modelo.Nombres.Trim();
            usuario.Apellidos = modelo.Apellidos.Trim();
            usuario.Correo = correo;
            usuario.Rol = modelo.Rol;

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

            _context.Usuarios.Remove(usuario);
            await _context.SaveChangesAsync();

            TempData["Mensaje"] = "Usuario eliminado correctamente.";

            return RedirectToAction(nameof(Index));
        }

        // ACTIVAR / DESACTIVAR
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CambiarEstado(int id)
        {
            var usuario = await _context.Usuarios.FindAsync(id);

            if (usuario == null)
                return NotFound();

            // Evita que el administrador desactive su propia cuenta
            var idActual = User.FindFirst(
                System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;

            if (idActual == id.ToString())
            {
                TempData["Mensaje"] = "No puedes desactivar tu propia cuenta.";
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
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

            var correo = modelo.Correo.Trim().ToLower();

            bool existe = await _context.Usuarios
                .AnyAsync(u => u.Correo == correo);

            if (existe)
            {
                ModelState.AddModelError(
                    "Correo", "Este correo ya está registrado.");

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
    }
}
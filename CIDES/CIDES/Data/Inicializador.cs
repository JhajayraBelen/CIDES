using CIDES.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CIDES.Data
{
    public static class Inicializador
    {
        public static async Task InicializarAsync(IServiceProvider servicios)
        {
            using var scope = servicios.CreateScope();

            var context = scope.ServiceProvider
                .GetRequiredService<AppDbContext>();

            var hasher = scope.ServiceProvider
                .GetRequiredService<IPasswordHasher<Usuario>>();

            await context.Database.MigrateAsync();

            if (!await context.Usuarios.AnyAsync())
            {
                var admin = new Usuario
                {
                    Nombres = "Alison ",
                    Apellidos = "Castillo",
                    Correo = "alison@cides.com",
                    Rol = "Administrador",
                    Estado = true
                };

                admin.PasswordHash = hasher.HashPassword(
                    admin, "Cides2026*");

                context.Usuarios.Add(admin);

                await context.SaveChangesAsync();
            }
        }
    }
}
using CIDES.Models;
using Microsoft.EntityFrameworkCore;

namespace CIDES.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options)
            : base(options)
        {
        }

        public DbSet<Usuario> Usuarios { get; set; }
        public DbSet<Institucion> Instituciones { get; set; }
        public DbSet<GradoSeccion> GradosSecciones { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<Usuario>(entity =>
            {
                entity.HasKey(u => u.IdUsuario);

                entity.HasIndex(u => u.Correo)
                      .IsUnique();

                entity.Property(u => u.Nombres).IsRequired();
                entity.Property(u => u.Apellidos).IsRequired();
                entity.Property(u => u.Correo).IsRequired();
                entity.Property(u => u.PasswordHash).IsRequired();
                entity.Property(u => u.Rol).IsRequired();
                entity.Property(u => u.Estado).HasDefaultValue(true);
            });
            modelBuilder.Entity<GradoSeccion>(entity =>
            {
                entity.HasKey(g => g.IdGradoSeccion);

                entity.Property(g => g.Grado)
                      .IsRequired();

                entity.Property(g => g.Seccion)
                      .IsRequired();

                entity.Property(g => g.Estado)
                      .HasDefaultValue(true);

                // Evitar grados y secciones duplicados en una institución
                entity.HasIndex(g => new { g.Grado, g.Seccion, g.IdInstitucion })
                      .IsUnique();

                // Relación con Institucion
                entity.HasOne(g => g.Institucion)
                      .WithMany()
                      .HasForeignKey(g => g.IdInstitucion)
                      .OnDelete(DeleteBehavior.Restrict);
            });
        }
    }
}
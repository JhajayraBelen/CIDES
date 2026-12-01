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
        public DbSet<Alumno> Alumnos { get; set; }
        public DbSet<Voluntario> Voluntarios { get; set; }
        public DbSet<AsignacionVoluntario> AsignacionesVoluntarios { get; set; }
        public DbSet<Horario> Horarios { get; set; }
        public DbSet<CartaPresentacion> CartasPresentacion { get; set; }
        public DbSet<Asistencia> Asistencias { get; set; }
        public DbSet<CRASP> CRASPs { get; set; }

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
            modelBuilder.Entity<Alumno>(entity =>
            {
                entity.HasKey(a => a.IdAlumno);

                entity.HasIndex(a => a.DNI).IsUnique();

                entity.Property(a => a.DNI).IsRequired();
                entity.Property(a => a.Nombres).IsRequired();
                entity.Property(a => a.Apellidos).IsRequired();
                entity.Property(a => a.Estado).HasDefaultValue(true);

                entity.HasOne(a => a.GradoSeccion)
                      .WithMany()
                      .HasForeignKey(a => a.IdGradoSeccion)
                      .OnDelete(DeleteBehavior.Restrict);
            });
            modelBuilder.Entity<Voluntario>(entity =>
            {
                entity.HasKey(v => v.IdVoluntario);

                entity.HasIndex(v => v.DNI).IsUnique();

                entity.Property(v => v.DNI).IsRequired();
                entity.Property(v => v.Nombres).IsRequired();
                entity.Property(v => v.Apellidos).IsRequired();
                entity.Property(v => v.Rol).IsRequired();
                entity.Property(v => v.Telefono).IsRequired();
                entity.Property(v => v.Estado).HasDefaultValue(true);
            });
            modelBuilder.Entity<AsignacionVoluntario>(entity =>
            {
                entity.HasKey(a => a.IdAsignacion);

                entity.Property(a => a.Estado)
                      .HasDefaultValue(true);

                entity.HasOne(a => a.Voluntario)
                      .WithMany()
                      .HasForeignKey(a => a.IdVoluntario)
                      .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(a => a.Institucion)
                      .WithMany()
                      .HasForeignKey(a => a.IdInstitucion)
                      .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(a => a.GradoSeccion)
                      .WithMany()
                      .HasForeignKey(a => a.IdGradoSeccion)
                      .OnDelete(DeleteBehavior.Restrict);
            });
            modelBuilder.Entity<Horario>(entity =>
            {
                entity.HasKey(h => h.IdHorario);

                entity.Property(h => h.DiaSemana)
                      .IsRequired();

                entity.Property(h => h.Estado)
                      .HasDefaultValue(true);

                entity.HasOne(h => h.Asignacion)
                      .WithMany()
                      .HasForeignKey(h => h.IdAsignacion)
                      .OnDelete(DeleteBehavior.Restrict);

                entity.ToTable(t =>
                    t.HasCheckConstraint(
                        "CK_Horarios_Horas",
                        "[HoraFin] > [HoraInicio]"));
            });
            modelBuilder.Entity<CartaPresentacion>(entity =>
            {
                entity.HasKey(c => c.IdCarta);

                entity.Property(c => c.Estado)
                      .IsRequired()
                      .HasDefaultValue("Generada");

                entity.Property(c => c.FechaGeneracion)
                      .HasDefaultValueSql("GETDATE()");

                entity.HasOne(c => c.Asignacion)
                      .WithMany()
                      .HasForeignKey(c => c.IdAsignacion)
                      .OnDelete(DeleteBehavior.Restrict);
            });
            modelBuilder.Entity<Asistencia>(entity =>
            {
                entity.HasKey(a => a.IdAsistencia);

                entity.Property(a => a.Estado)
                      .HasDefaultValue(true);

                entity.HasOne(a => a.Horario)
                      .WithMany()
                      .HasForeignKey(a => a.IdHorario)
                      .OnDelete(DeleteBehavior.Restrict);
            });
            modelBuilder.Entity<Voluntario>(entity =>
            {
                entity.HasOne(v => v.Usuario)
                      .WithMany()
                      .HasForeignKey(v => v.IdUsuario)
                      .OnDelete(DeleteBehavior.Restrict);

                entity.HasIndex(v => v.IdUsuario)
                      .IsUnique()
                      .HasFilter("[IdUsuario] IS NOT NULL");
            });

            modelBuilder.Entity<Institucion>(entity =>
            {
                entity.HasOne(i => i.Encargado)
                      .WithMany()
                      .HasForeignKey(i => i.IdEncargado)
                      .OnDelete(DeleteBehavior.Restrict);

                entity.HasIndex(i => i.IdEncargado)
                      .IsUnique()
                      .HasFilter("[IdEncargado] IS NOT NULL");
            });
        }
    }
}
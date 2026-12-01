using CIDES.Data;
using Microsoft.EntityFrameworkCore;
using CIDES.Models;

namespace CIDES.ViewModels
{
    /// <summary>P09 · Voluntarios y asignaciones.</summary>
    public class VoluntariosPanelVM
    {
        public string? Buscar { get; set; }
        public string? Tipo { get; set; }
        public int TotalRegistrados { get; set; }
        public List<VoluntarioFilaItem> Voluntarios { get; set; } = new();

        /// <summary>Formulario lateral "Asignar a institución".</summary>
        public AsignacionVM Asignacion { get; set; } = new();
        public AsignacionOpcionesVM Opciones { get; set; } = new();
    }

    public class VoluntarioFilaItem
    {
        public Voluntario Voluntario { get; set; } = null!;
        public List<AsignacionVoluntario> Asignaciones { get; set; } = new();
    }

    /// <summary>Opciones para los combos de asignación (con datos para el filtrado en el navegador).</summary>
    public class AsignacionOpcionesVM
    {
        public List<OpcionItem> Voluntarios { get; set; } = new();
        public List<OpcionItem> Instituciones { get; set; } = new();
        public List<OpcionItem> Secciones { get; set; } = new();

        /// <summary>Carga las opciones del formulario de asignación (P09 y Asignacion/Create).</summary>
        public static async Task<AsignacionOpcionesVM> CargarAsync(AppDbContext context)
        {
            var voluntarios = await context.Voluntarios
                .Where(v => v.Estado)
                .OrderBy(v => v.Apellidos).ThenBy(v => v.Nombres)
                .ToListAsync();

            var instituciones = await context.Instituciones
                .Where(i => i.Estado)
                .OrderBy(i => i.Nombre)
                .ToListAsync();

            var secciones = await context.GradosSecciones
                .Where(g => g.Estado && g.Institucion!.Estado)
                .ToListAsync();

            return new AsignacionOpcionesVM
            {
                Voluntarios = voluntarios.Select(v => new OpcionItem
                {
                    Id = v.IdVoluntario,
                    Texto = $"{v.Apellidos}, {v.Nombres} · {v.DNI}",
                    Dato = v.Rol
                }).ToList(),

                Instituciones = instituciones.Select(i => new OpcionItem
                {
                    Id = i.IdInstitucion,
                    Texto = i.Nombre
                }).ToList(),

                Secciones = secciones
                    .OrderBy(g => g.Grado).ThenBy(g => g.Seccion)
                    .Select(g => new OpcionItem
                    {
                        Id = g.IdGradoSeccion,
                        Texto = GradoSeccionVM.Texto(g),
                        Dato = g.IdInstitucion.ToString()
                    }).ToList()
            };
        }
    }

    public class OpcionItem
    {
        public int Id { get; set; }
        public string Texto { get; set; } = string.Empty;
        /// <summary>Tipo del voluntario o id de la institución de la sección.</summary>
        public string Dato { get; set; } = string.Empty;
    }
}

using CIDES.Models;

namespace CIDES.ViewModels
{
    /// <summary>P07 · Usuarios y roles.</summary>
    public class UsuariosPanelVM
    {
        public string? Buscar { get; set; }
        public string? Rol { get; set; }
        public List<UsuarioFilaItem> Filas { get; set; } = new();
    }

    public class UsuarioFilaItem
    {
        public Usuario Usuario { get; set; } = null!;
        public string InstitucionAsignada { get; set; } = string.Empty;
    }
}

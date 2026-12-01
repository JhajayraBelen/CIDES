using CIDES.Data;
using CIDES.Models;
using CIDES.Services;
using CIDES.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System.Text.RegularExpressions;

namespace CIDES.Controllers
{
    /// <summary>RF04 Gestionar alumnos y RF05 Importar listas desde Excel.</summary>
    [Authorize(Roles = "Administrador,Coordinador")]
    public class AlumnoController : Controller
    {
        private readonly AppDbContext _context;
        private readonly IImportadorAlumnos _importador;

        public AlumnoController(AppDbContext context, IImportadorAlumnos importador)
        {
            _context = context;
            _importador = importador;
        }

        /// <summary>La lista de alumnos vive en la pantalla P03 (Instituciones y alumnos).</summary>
        public IActionResult Index(int? idGradoSeccion)
        {
            return RedirectToAction("Index", "Institucion", new { idGradoSeccion });
        }

        public async Task<IActionResult> Create(int? idGradoSeccion)
        {
            await CargarGradosSecciones(idGradoSeccion);
            return View(new AlumnoVM { IdGradoSeccion = idGradoSeccion ?? 0 });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(AlumnoVM modelo)
        {
            if (!ModelState.IsValid)
            {
                await CargarGradosSecciones(modelo.IdGradoSeccion);
                return View(modelo);
            }

            if (!await SeccionValidaAsync(modelo.IdGradoSeccion))
            {
                ModelState.AddModelError("IdGradoSeccion",
                    "Seleccione un grado y sección válido.");
                await CargarGradosSecciones(modelo.IdGradoSeccion);
                return View(modelo);
            }

            var dni = modelo.DNI.Trim();

            var existente = await _context.Alumnos
                .Include(a => a.GradoSeccion)
                .FirstOrDefaultAsync(a => a.DNI == dni);

            if (existente != null)
            {
                ModelState.AddModelError("DNI", existente.IdGradoSeccion == modelo.IdGradoSeccion
                    ? "Este alumno ya está registrado en esta sección."
                    : $"Este DNI ya está registrado en otra sección ({existente.GradoSeccion?.Grado} {existente.GradoSeccion?.Seccion}).");
                await CargarGradosSecciones(modelo.IdGradoSeccion);
                return View(modelo);
            }

            _context.Alumnos.Add(new Alumno
            {
                DNI = dni,
                Nombres = modelo.Nombres.Trim(),
                Apellidos = modelo.Apellidos.Trim(),
                IdGradoSeccion = modelo.IdGradoSeccion,
                Estado = true
            });

            await _context.SaveChangesAsync();

            TempData["Mensaje"] = "Alumno registrado correctamente.";
            return VolverASeccion(modelo.IdGradoSeccion);
        }

        public async Task<IActionResult> Edit(int id)
        {
            var alumno = await _context.Alumnos.FindAsync(id);

            if (alumno == null)
                return NotFound();

            ViewBag.IdAlumno = id;

            await CargarGradosSecciones(alumno.IdGradoSeccion);

            return View(new AlumnoVM
            {
                DNI = alumno.DNI,
                Nombres = alumno.Nombres,
                Apellidos = alumno.Apellidos,
                IdGradoSeccion = alumno.IdGradoSeccion
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, AlumnoVM modelo)
        {
            ViewBag.IdAlumno = id;

            if (!ModelState.IsValid)
            {
                await CargarGradosSecciones(modelo.IdGradoSeccion);
                return View(modelo);
            }

            var alumno = await _context.Alumnos.FindAsync(id);

            if (alumno == null)
                return NotFound();

            if (!await SeccionValidaAsync(modelo.IdGradoSeccion))
            {
                ModelState.AddModelError("IdGradoSeccion",
                    "Seleccione un grado y sección válido.");
                await CargarGradosSecciones(modelo.IdGradoSeccion);
                return View(modelo);
            }

            var dni = modelo.DNI.Trim();

            if (await _context.Alumnos.AnyAsync(a => a.IdAlumno != id && a.DNI == dni))
            {
                ModelState.AddModelError("DNI",
                    "Este DNI ya se encuentra registrado.");
                await CargarGradosSecciones(modelo.IdGradoSeccion);
                return View(modelo);
            }

            alumno.DNI = dni;
            alumno.Nombres = modelo.Nombres.Trim();
            alumno.Apellidos = modelo.Apellidos.Trim();
            alumno.IdGradoSeccion = modelo.IdGradoSeccion;

            await _context.SaveChangesAsync();

            TempData["Mensaje"] = "Alumno actualizado correctamente.";
            return VolverASeccion(modelo.IdGradoSeccion);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CambiarEstado(int id)
        {
            var alumno = await _context.Alumnos.FindAsync(id);

            if (alumno == null)
                return NotFound();

            alumno.Estado = !alumno.Estado;

            await _context.SaveChangesAsync();

            TempData["Mensaje"] = alumno.Estado ? "Alumno activado." : "Alumno desactivado.";
            return VolverASeccion(alumno.IdGradoSeccion);
        }

        // ===================== RF05 · Importar desde Excel =====================

        [HttpGet]
        public async Task<IActionResult> Importar(int? idGradoSeccion)
        {
            await CargarGradosSecciones(idGradoSeccion);
            return View(new ImportarAlumnosVM { IdGradoSeccion = idGradoSeccion ?? 0 });
        }

        [HttpGet]
        public IActionResult Plantilla()
        {
            return File(_importador.Plantilla(),
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                "Plantilla_Alumnos.xlsx");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Importar(ImportarAlumnosVM modelo)
        {
            await CargarGradosSecciones(modelo.IdGradoSeccion);

            if (!ModelState.IsValid)
                return View(modelo);

            if (!await SeccionValidaAsync(modelo.IdGradoSeccion))
            {
                ModelState.AddModelError("IdGradoSeccion",
                    "Seleccione un grado y sección válido.");
                return View(modelo);
            }

            if (modelo.Archivo == null ||
                Path.GetExtension(modelo.Archivo.FileName).ToLower() != ".xlsx")
            {
                ModelState.AddModelError("Archivo",
                    "Seleccione un archivo Excel con extensión .xlsx.");
                return View(modelo);
            }

            LecturaExcelAlumnos lectura;

            try
            {
                using var stream = modelo.Archivo.OpenReadStream();
                lectura = _importador.Leer(stream);
            }
            catch (Exception)
            {
                ModelState.AddModelError("Archivo",
                    "No se pudo procesar el archivo. Verifique que sea un Excel válido.");
                return View(modelo);
            }

            if (lectura.ErrorFormato != null)
            {
                ModelState.AddModelError("Archivo", lectura.ErrorFormato);
                return View(modelo);
            }

            var alumnos = new List<Alumno>();
            var errores = new List<string>();
            var dnisArchivo = new HashSet<string>();

            var dnisExistentes = (await _context.Alumnos
                    .Select(a => a.DNI)
                    .ToListAsync())
                .ToHashSet();

            foreach (var f in lectura.Filas)
            {
                // Ignorar filas completamente vacías
                if (string.IsNullOrWhiteSpace(f.DNI) &&
                    string.IsNullOrWhiteSpace(f.Nombres) &&
                    string.IsNullOrWhiteSpace(f.Apellidos))
                    continue;

                bool filaValida = true;

                if (!Regex.IsMatch(f.DNI, @"^\d{8}$"))
                {
                    errores.Add($"Fila {f.Fila}: el DNI debe contener 8 dígitos.");
                    filaValida = false;
                }

                if (string.IsNullOrWhiteSpace(f.Nombres) ||
                    !Regex.IsMatch(f.Nombres, @"^[a-zA-ZáéíóúÁÉÍÓÚñÑüÜ\s]+$") ||
                    f.Nombres.Length > 100)
                {
                    errores.Add($"Fila {f.Fila}: nombres vacíos o inválidos.");
                    filaValida = false;
                }

                if (string.IsNullOrWhiteSpace(f.Apellidos) ||
                    !Regex.IsMatch(f.Apellidos, @"^[a-zA-ZáéíóúÁÉÍÓÚñÑüÜ\s]+$") ||
                    f.Apellidos.Length > 100)
                {
                    errores.Add($"Fila {f.Fila}: apellidos vacíos o inválidos.");
                    filaValida = false;
                }

                if (!filaValida)
                    continue;

                if (!dnisArchivo.Add(f.DNI))
                {
                    errores.Add($"Fila {f.Fila}: el DNI {f.DNI} está repetido en el Excel.");
                    continue;
                }

                if (dnisExistentes.Contains(f.DNI))
                {
                    errores.Add($"Fila {f.Fila}: el DNI {f.DNI} ya está registrado.");
                    continue;
                }

                alumnos.Add(new Alumno
                {
                    DNI = f.DNI,
                    Nombres = f.Nombres,
                    Apellidos = f.Apellidos,
                    IdGradoSeccion = modelo.IdGradoSeccion,
                    Estado = true
                });
            }

            if (alumnos.Count == 0 && errores.Count == 0)
                errores.Add("No se encontraron registros para importar.");

            // RF05 – flujo alternativo: con errores se detiene la importación
            if (errores.Count > 0)
            {
                ViewBag.Errores = errores;
                return View(modelo);
            }

            await using var transaccion =
                await _context.Database.BeginTransactionAsync();

            _context.Alumnos.AddRange(alumnos);
            await _context.SaveChangesAsync();

            await transaccion.CommitAsync();

            TempData["Mensaje"] =
                $"Se importaron {alumnos.Count} alumnos correctamente.";

            return VolverASeccion(modelo.IdGradoSeccion);
        }

        // ===================== Auxiliares =====================

        private IActionResult VolverASeccion(int idGradoSeccion) =>
            RedirectToAction("Index", "Institucion", new { idGradoSeccion });

        private Task<bool> SeccionValidaAsync(int idGradoSeccion) =>
            _context.GradosSecciones.AnyAsync(g =>
                g.IdGradoSeccion == idGradoSeccion &&
                g.Estado &&
                g.Institucion!.Estado);

        private async Task CargarGradosSecciones(int? seleccionada = null)
        {
            var lista = await _context.GradosSecciones
                .Include(g => g.Institucion)
                .Where(g => g.Estado && g.Institucion!.Estado)
                .OrderBy(g => g.Institucion!.Nombre)
                .ThenBy(g => g.Grado)
                .ThenBy(g => g.Seccion)
                .Select(g => new
                {
                    g.IdGradoSeccion,
                    Nombre = g.Grado + " " + g.Seccion,
                    Institucion = g.Institucion!.Nombre
                })
                .ToListAsync();

            ViewBag.GradosSecciones = new SelectList(
                lista, "IdGradoSeccion", "Nombre", seleccionada, "Institucion");
        }
    }
}

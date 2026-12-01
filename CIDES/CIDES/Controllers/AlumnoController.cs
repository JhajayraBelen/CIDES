
using CIDES.Data;
using CIDES.Models;
using CIDES.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using ClosedXML.Excel;
using System.Text.RegularExpressions;                         

namespace CIDES.Controllers
{
    [Authorize(Roles = "Administrador,Coordinador")]
    public class AlumnoController : Controller
    {
        private readonly AppDbContext _context;

        public AlumnoController(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index(int? idGradoSeccion)
        {
            var consulta = _context.Alumnos
                .Include(a => a.GradoSeccion)
                .ThenInclude(g => g!.Institucion)
                .AsQueryable();

            if (idGradoSeccion.HasValue)
            {
                consulta = consulta.Where(a =>
                    a.IdGradoSeccion == idGradoSeccion.Value);
            }

            ViewBag.GradosSecciones = await ObtenerGradosSecciones(
                idGradoSeccion);

            return View(await consulta.OrderBy(a => a.Apellidos).ToListAsync());
        }

        public async Task<IActionResult> Create()
        {
            await CargarGradosSecciones();
            return View();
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

            var gradoSeccion = await _context.GradosSecciones
                .AnyAsync(g => g.IdGradoSeccion == modelo.IdGradoSeccion
                    && g.Estado && g.Institucion!.Estado);

            if (!gradoSeccion)
            {
                ModelState.AddModelError("IdGradoSeccion",
                    "Seleccione un grado y sección válido.");
                await CargarGradosSecciones(modelo.IdGradoSeccion);
                return View(modelo);
            }

            var dni = modelo.DNI.Trim();

            if (await _context.Alumnos.AnyAsync(a => a.DNI == dni))
            {
                ModelState.AddModelError("DNI",
                    "Este DNI ya se encuentra registrado.");
                await CargarGradosSecciones(modelo.IdGradoSeccion);
                return View(modelo);
            }

            var alumno = new Alumno
            {
                DNI = dni,
                Nombres = modelo.Nombres.Trim(),
                Apellidos = modelo.Apellidos.Trim(),
                IdGradoSeccion = modelo.IdGradoSeccion,
                Estado = true
            };

            _context.Alumnos.Add(alumno);
            await _context.SaveChangesAsync();

            TempData["Mensaje"] = "Alumno registrado correctamente.";
            return RedirectToAction(nameof(Index));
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
            if (!ModelState.IsValid)
            {
                ViewBag.IdAlumno = id;
                await CargarGradosSecciones(modelo.IdGradoSeccion);
                return View(modelo);
            }

            var alumno = await _context.Alumnos.FindAsync(id);

            if (alumno == null)
                return NotFound();

            var gradoSeccion = await _context.GradosSecciones
                .AnyAsync(g => g.IdGradoSeccion == modelo.IdGradoSeccion
                    && g.Estado && g.Institucion!.Estado);

            if (!gradoSeccion)
            {
                ModelState.AddModelError("IdGradoSeccion",
                    "Seleccione un grado y sección válido.");
                ViewBag.IdAlumno = id;
                await CargarGradosSecciones(modelo.IdGradoSeccion);
                return View(modelo);
            }

            var dni = modelo.DNI.Trim();

            var duplicado = await _context.Alumnos.AnyAsync(a =>
                a.IdAlumno != id && a.DNI == dni);

            if (duplicado)
            {
                ModelState.AddModelError("DNI",
                    "Este DNI ya se encuentra registrado.");
                ViewBag.IdAlumno = id;
                await CargarGradosSecciones(modelo.IdGradoSeccion);
                return View(modelo);
            }

            alumno.DNI = dni;
            alumno.Nombres = modelo.Nombres.Trim();
            alumno.Apellidos = modelo.Apellidos.Trim();
            alumno.IdGradoSeccion = modelo.IdGradoSeccion;

            await _context.SaveChangesAsync();

            TempData["Mensaje"] = "Alumno actualizado correctamente.";
            return RedirectToAction(nameof(Index));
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

            return RedirectToAction(nameof(Index));
        }


        [HttpGet]
        public async Task<IActionResult> Importar()
        {
            await CargarGradosSecciones();
            return View(new ImportarAlumnosVM());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Importar(ImportarAlumnosVM modelo)
        {
            await CargarGradosSecciones(modelo.IdGradoSeccion);

            if (!ModelState.IsValid)
                return View(modelo);

            // Verificar que el grado y sección estén activos
            var existeGrado = await _context.GradosSecciones
                .AnyAsync(g => g.IdGradoSeccion == modelo.IdGradoSeccion
                    && g.Estado && g.Institucion!.Estado);

            if (!existeGrado)
            {
                ModelState.AddModelError("IdGradoSeccion",
                    "Seleccione un grado y sección válido.");
                return View(modelo);
            }

            // Validar archivo
            if (modelo.Archivo == null ||
                Path.GetExtension(modelo.Archivo.FileName).ToLower() != ".xlsx")
            {
                ModelState.AddModelError("Archivo",
                    "Seleccione un archivo Excel con extensión .xlsx.");
                return View(modelo);
            }

            var alumnos = new List<Alumno>();
            var errores = new List<string>();
            var dnisArchivo = new HashSet<string>();

            try
            {
                using var stream = modelo.Archivo.OpenReadStream();
                using var workbook = new XLWorkbook(stream);

                var hoja = workbook.Worksheet(1);

                // Validar encabezados
                string dniHeader = hoja.Cell(1, 1).GetString().Trim();
                string nombresHeader = hoja.Cell(1, 2).GetString().Trim();
                string apellidosHeader = hoja.Cell(1, 3).GetString().Trim();

                if (!dniHeader.Equals("DNI", StringComparison.OrdinalIgnoreCase) ||
                    !nombresHeader.Equals("Nombres", StringComparison.OrdinalIgnoreCase) ||
                    !apellidosHeader.Equals("Apellidos", StringComparison.OrdinalIgnoreCase))
                {
                    ModelState.AddModelError("Archivo",
                        "Los encabezados deben ser: DNI, Nombres y Apellidos.");
                    return View(modelo);
                }

                var ultimaFila = hoja.LastRowUsed()?.RowNumber() ?? 1;

                if (ultimaFila < 2)
                {
                    ModelState.AddModelError("Archivo",
                        "El archivo no contiene alumnos.");
                    return View(modelo);
                }

                for (int fila = 2; fila <= ultimaFila; fila++)
                {
                    string dni = hoja.Cell(fila, 1).GetFormattedString().Trim();
                    string nombres = hoja.Cell(fila, 2).GetString().Trim();
                    string apellidos = hoja.Cell(fila, 3).GetString().Trim();

                    // Ignorar filas completamente vacías
                    if (string.IsNullOrWhiteSpace(dni) &&
                        string.IsNullOrWhiteSpace(nombres) &&
                        string.IsNullOrWhiteSpace(apellidos))
                        continue;

                    bool filaValida = true;

                    if (!Regex.IsMatch(dni, @"^\d{8}$"))
                    {
                        errores.Add($"Fila {fila}: el DNI debe contener 8 dígitos.");
                        filaValida = false;
                    }

                    if (string.IsNullOrWhiteSpace(nombres) ||
                        !Regex.IsMatch(nombres, @"^[a-zA-ZáéíóúÁÉÍÓÚñÑüÜ\s]+$") ||
                        nombres.Length > 100)
                    {
                        errores.Add($"Fila {fila}: nombres inválidos.");
                        filaValida = false;
                    }

                    if (string.IsNullOrWhiteSpace(apellidos) ||
                        !Regex.IsMatch(apellidos, @"^[a-zA-ZáéíóúÁÉÍÓÚñÑüÜ\s]+$") ||
                        apellidos.Length > 100)
                    {
                        errores.Add($"Fila {fila}: apellidos inválidos.");
                        filaValida = false;
                    }

                    if (!filaValida)
                        continue;

                    if (!dnisArchivo.Add(dni))
                    {
                        errores.Add($"Fila {fila}: el DNI {dni} está repetido en el Excel.");
                        continue;
                    }

                    bool dniExiste = await _context.Alumnos
                        .AnyAsync(a => a.DNI == dni);

                    if (dniExiste)
                    {
                        errores.Add($"Fila {fila}: el DNI {dni} ya está registrado.");
                        continue;
                    }

                    alumnos.Add(new Alumno
                    {
                        DNI = dni,
                        Nombres = nombres,
                        Apellidos = apellidos,
                        IdGradoSeccion = modelo.IdGradoSeccion,
                        Estado = true
                    });
                }

                if (alumnos.Count == 0 && errores.Count == 0)
                    errores.Add("No se encontraron registros para importar.");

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

                return RedirectToAction(nameof(Index));
            }
            catch (Exception)
            {
                ModelState.AddModelError("Archivo",
                    "No se pudo procesar el archivo. Verifique que sea un Excel válido.");
                return View(modelo);
            }
        }


        private async Task CargarGradosSecciones(int? seleccionada = null)
        {
            ViewBag.GradosSecciones = await ObtenerGradosSecciones(seleccionada);
        }

        private async Task<SelectList> ObtenerGradosSecciones(
            int? seleccionada = null)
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
                    Nombre = g.Grado + " - " + g.Seccion
                        + " (" + g.Institucion!.Nombre + ")"
                })
                .ToListAsync();

            return new SelectList(
                lista, "IdGradoSeccion", "Nombre", seleccionada);
        }
    }
}

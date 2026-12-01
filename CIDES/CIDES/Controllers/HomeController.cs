using CIDES.Models;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;

namespace CIDES.Controllers
{
    [Authorize]
    public class HomeController : Controller
    {
        /// <summary>
        /// Dirige a cada usuario a su vista inicial según su rol (RF01 – P01).
        /// </summary>
        public IActionResult Index()
        {
            if (User.IsInRole("Administrador") || User.IsInRole("Coordinador"))
                return RedirectToAction("Index", "Dashboard");

            if (User.IsInRole("Encargado"))
                return RedirectToAction("Index", "Encargado");

            if (User.IsInRole("Ponente"))
                return RedirectToAction("Index", "Asistencia");

            return RedirectToAction("AccessDenied", "Account");
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}

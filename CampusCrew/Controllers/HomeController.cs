using System.Diagnostics;
using CampusCrew.Models;
using Microsoft.AspNetCore.Mvc;

namespace CampusCrew.Controllers
{
    public class HomeController : Controller
    {
        // GET /  -> landing page
        public IActionResult Index()
        {
            return View();
        }

        // Shown for any URL that does not exist (404),
        // e.g. /abc or /Projects/Details/999
        public IActionResult PageNotFound()
        {
            Response.StatusCode = 404;
            return View();
        }

        // Shown when the app crashes in production (500)
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel
            {
                RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier
            });
        }
    }
}
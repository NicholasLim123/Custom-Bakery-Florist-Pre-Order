using Custom_Bakery___Florist_Pre_Order.Data;
using Custom_Bakery___Florist_Pre_Order.Models;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;

namespace Custom_Bakery___Florist_Pre_Order.Controllers
{
    public class HomeController : Controller
    {
        AppDbContext db;
        public HomeController(AppDbContext db)
        {
            this.db = db;
        }

        public IActionResult Index()
        {
            
            return View();
        }

        public IActionResult Privacy()
        {
            return View();
        }
        public IActionResult Denied()
        {
            Response.StatusCode = StatusCodes.Status403Forbidden;
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}

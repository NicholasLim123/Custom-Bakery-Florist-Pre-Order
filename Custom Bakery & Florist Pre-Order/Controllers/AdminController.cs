using ATM_System.Data;
using Microsoft.AspNetCore.Mvc;
using Custom_Bakery___Florist_Pre_Order.Models;

namespace Custom_Bakery___Florist_Pre_Order.Controllers
{
    public class AdminController : Controller
    {
        AppDbContext db; //must add
        public AdminController(AppDbContext db)
        {
            this.db = db;
        }
        public IActionResult Login()
        {
            return View();
        }
        [HttpPost]
        public IActionResult Login(Admin admin)
        {
            var log = db.Admins.FirstOrDefault(u => u.AdminName == admin.AdminName);
            if (log == null)
            {
                TempData["Error"] = "Non-existent User.";
                return View();
            }
            if (log.Password != admin.Password)
            {
                ViewBag.Error = "Wrong pass. ";
                return View();
            }
            return RedirectToAction(nameof(Index), new { id = log.AdminID });
        }
        public IActionResult Index()
        {
            return View();
        }
    }
}

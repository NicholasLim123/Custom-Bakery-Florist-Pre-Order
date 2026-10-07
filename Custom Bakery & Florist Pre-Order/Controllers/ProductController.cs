using Microsoft.AspNetCore.Mvc;

namespace Custom_Bakery___Florist_Pre_Order.Controllers
{
    public class ProductController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}

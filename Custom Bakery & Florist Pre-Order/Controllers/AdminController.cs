using Custom_Bakery___Florist_Pre_Order.Data;
using Custom_Bakery___Florist_Pre_Order.Enums;
using Custom_Bakery___Florist_Pre_Order.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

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
        public async Task<IActionResult> Login(Admin admin)
        {
            var log = await db.Admins
                .FirstOrDefaultAsync(u => u.AdminName == admin.AdminName);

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
        public IActionResult Index(int id)
        {
            var adm = db.Admins.Find(id);
            if(adm == null)
            {
                return RedirectToAction("Login");
            }
            return View(adm);
        }
        [HttpGet]
        public async Task<IActionResult> CustomerStuff(int id)
        {
            var adm = await db.Admins.FindAsync(id);

            if (adm == null)
            {
                return RedirectToAction("Login");
            }

            var customers = await db.Customers
                .Include(c => c.PreOrders)
                .ToListAsync();

            ViewBag.AdminID = id;

            return View(customers);
        }
        [HttpGet]
        public async Task<IActionResult> CustomerDetails(int id)
        {
            var customer = await db.Customers
                .Include(c => c.PreOrders)
                .FirstOrDefaultAsync(c => c.CustomerID == id);

            if (customer == null)
            {
                return NotFound();
            }

            return View(customer);
        }
        [HttpGet]
        public async Task<IActionResult> ProductStuff(int id)
        {
            var adm = await db.Admins.FindAsync(id);

            if (adm == null)
            {
                return RedirectToAction("Login");
            }

            var products = await db.Products
                .Include(p => p.Category)
                .ToListAsync();

            ViewBag.AdminID = id;

            return View(products);
        }
        [HttpGet]
        public async Task<IActionResult> ProductDetails(int id)
        {
            var product = await db.Products
                .Include(p => p.Category)
                .FirstOrDefaultAsync(p => p.ProductID == id);

            if (product == null)
            {
                return NotFound();
            }

            return View(product);
        }
        [HttpGet]
        public async Task<IActionResult> DeliveryStuff(int id, DateOnly? date)
        {
            var adm = await db.Admins.FindAsync(id);

            if (adm == null)
            {
                return RedirectToAction("Login");
            }

            DateOnly selectedDate = date ?? DateOnly.FromDateTime(DateTime.Today.AddDays(2));

            var timeSlots = await db.TimeSlots
                .Where(t => t.IsActive)
                .OrderBy(t => t.StartTime)
                .ToListAsync();

            var overrides = await db.SlotCapacityOverrides
                .Where(o => o.Date == selectedDate)
                .ToListAsync();

            var orders = await db.PreOrders
                .Where(o => o.DeliveryDate == selectedDate)
                .ToListAsync();

            var slots = timeSlots.Select(slot =>
            {
                var capacityOverride = overrides
                    .FirstOrDefault(o => o.TimeSlotID == slot.TimeSlotID);

                int capacity = capacityOverride?.Capacity ?? slot.DefaultCapacity;

                int ordersTaken = orders.Count(o =>
                    o.TimeSlotID == slot.TimeSlotID &&
                    o.Status != DeliveryStatus.Cancelled);

                return new ViewModels.DeliverySlotViewModel
                {
                    TimeSlotID = slot.TimeSlotID,
                    Name = slot.Name,
                    StartTime = slot.StartTime,
                    EndTime = slot.EndTime,
                    Capacity = capacity,
                    OrdersTaken = ordersTaken
                };
            }).ToList();

            ViewBag.AdminID = id;
            ViewBag.SelectedDate = selectedDate;

            return View(slots);
        }
        [HttpGet]
        public async Task<IActionResult> ChangeDeliveryTime(int orderId, int adminId)
        {
            var order = await db.PreOrders
                .FirstOrDefaultAsync(o => o.PreOrderID == orderId);

            if (order == null)
            {
                return NotFound();
            }

            var timeSlots = await db.TimeSlots
                .Where(t => t.IsActive)
                .OrderBy(t => t.StartTime)
                .ToListAsync();

            ViewBag.AdminID = adminId;
            ViewBag.TimeSlots = timeSlots;

            return View(order);
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangeDeliveryTime(
         int orderId,
         int adminId,
         int timeSlotId)
        {
            var order = await db.PreOrders
                .FirstOrDefaultAsync(o => o.PreOrderID == orderId);

            if (order == null)
            {
                return NotFound();
            }

            var slot = await db.TimeSlots
                .FirstOrDefaultAsync(t => t.TimeSlotID == timeSlotId);

            if (slot == null)
            {
                return NotFound();
            }

            var capacityOverride = await db.SlotCapacityOverrides
                .FirstOrDefaultAsync(o =>
                    o.Date == order.DeliveryDate &&
                    o.TimeSlotID == timeSlotId);

            int capacity = capacityOverride?.Capacity ?? slot.DefaultCapacity;

            int ordersTaken = await db.PreOrders.CountAsync(o =>
                o.DeliveryDate == order.DeliveryDate &&
                o.TimeSlotID == timeSlotId &&
                o.PreOrderID != orderId &&
                o.Status.ToString() != "Cancelled");

            if (ordersTaken >= capacity)
            {
                ModelState.AddModelError(
                    "",
                    "This delivery slot is full.");
                return View(order);
            }

            order.TimeSlotID = timeSlotId;

            await db.SaveChangesAsync();

            return RedirectToAction(
                "DeliveryStuff",
                new
                {
                    id = adminId,
                    date = order.DeliveryDate
                });
        }
    }
}

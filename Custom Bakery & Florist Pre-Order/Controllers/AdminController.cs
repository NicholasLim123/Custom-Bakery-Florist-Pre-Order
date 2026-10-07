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
        [HttpPost] //the login, duh
        public async Task<IActionResult> Login(Admin admin)
        {
            var log = await db.Admins
                .FirstOrDefaultAsync(u => u.AdminName == admin.AdminName);
            if (log == null)
            {
                ViewBag.Error = "Non-existent User.";
                return View();
            }
            if (log.Password != admin.Password)
            {
                ViewBag.Error = "Wrong pass or name. ";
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
        [HttpGet] //beginning of View customer's details and shit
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
        public async Task<IActionResult> CustomerDetails(int id, int adminid)
        {
            var customer = await db.Customers
                .Include(c => c.PreOrders)
                .FirstOrDefaultAsync(c => c.CustomerID == id);
            if (customer == null)
            {
                return NotFound();
            }
            ViewBag.AdminID = adminid;
            return View(customer);
        }
        [HttpGet]
        public async Task<IActionResult> CustomerEdit(int id, int adminId)
        {
            var customer = await db.Customers
                .FirstOrDefaultAsync(c => c.CustomerID == id);

            if (customer == null)
            {
                return NotFound();
            }

            ViewBag.AdminID = adminId;

            return View(customer);
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CustomerEdit(int id,int adminId,UserStatus status,DateTime? suspensionPeriod)
        {
            var customer = await db.Customers
                .FirstOrDefaultAsync(c => c.CustomerID == id);

            if (customer == null)
                return NotFound();

            if (status == UserStatus.Suspended)
            {
                if (suspensionPeriod == null ||
                    suspensionPeriod <= DateTime.Now)
                {
                    ModelState.AddModelError(
                        "suspensionPeriod",
                        "Please select a future suspension end time.");

                    ViewBag.AdminID = adminId;
                    return View(customer);
                }

                customer.SuspensionPeriod = suspensionPeriod;
            }
            else
            {
                customer.SuspensionPeriod = null;
            }

            customer.Status = status;

            await db.SaveChangesAsync();

            return RedirectToAction(
                "CustomerDetails",
                new
                {
                    id = customer.CustomerID,
                    adminId = adminId
                });
        }
        [HttpGet] //the beginning of product related shit (info, management yare yare yada)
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
        [HttpGet] //the beginning of Delivery details made by customers or if its available for use
        public async Task<IActionResult> DeliveryStuff(int id, DateOnly? date)
        {
            var adm = await db.Admins.FindAsync(id);
            if (adm == null)
            {
                return RedirectToAction("Login");
            }
            DateOnly selectedDate = date ?? DateOnly.FromDateTime(DateTime.Today.AddDays(2)); //this is for if user's date order is null
                                                        //"use the date the user provided. If they didn't provide one, use the date 2 days from today."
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

                return new ViewModels.DeliverySlotViewModel //uses a ViewModel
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
        [HttpGet] //the beginning of an edit for delivery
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
        [ValidateAntiForgeryToken] //a security feature that helps protect a form from csrf (cross-site request forgery) attacks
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
             //stores the max number of active orders that a particular delivery slot can accept for the selected date

            int ordersTaken = await db.PreOrders.CountAsync(o =>
                o.DeliveryDate == order.DeliveryDate &&
                o.TimeSlotID == timeSlotId &&
                o.PreOrderID != orderId &&
                o.Status.ToString() != "Cancelled");
            if (ordersTaken >= capacity)
            {
                ModelState.AddModelError( //adds an error message to the modelstate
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

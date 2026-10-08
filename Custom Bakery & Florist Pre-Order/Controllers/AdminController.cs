using System.Security.Claims;
using Custom_Bakery___Florist_Pre_Order.Data;
using Custom_Bakery___Florist_Pre_Order.Enums;
using Custom_Bakery___Florist_Pre_Order.Models;
using Custom_Bakery___Florist_Pre_Order.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.RateLimiting;
namespace Custom_Bakery___Florist_Pre_Order.Controllers;
[Authorize(Roles = "Admin")]
public class AdminController(AppDbContext db, OrderService orders, ShopClock clock, ThumbnailService thumbnails, CatalogDeletionService catalogDeletion) : Controller
{
    [AllowAnonymous, HttpGet] public IActionResult Login() => View();
    [AllowAnonymous, HttpPost]
    [EnableRateLimiting("authentication")]
    public async Task<IActionResult> Login(string adminName, string password)
    {
        foreach (var v in db.Admins.Select(v => new {name = v.AdminName, pass = v.Password, hash = v.PasswordHash}))
        {
            Console.WriteLine(v.name, v.pass, v.hash);
        }

        var admin = await db.Admins.SingleOrDefaultAsync(a => a.AdminName == adminName);
        if (admin?.PasswordHash == null || string.IsNullOrEmpty(password) ||
            new PasswordHasher<Admin>().VerifyHashedPassword(admin, admin.PasswordHash, password) == PasswordVerificationResult.Failed)
        { ModelState.AddModelError("", "Invalid admin name or password."); return View(); }
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(new ClaimsIdentity([
                new Claim(ClaimTypes.NameIdentifier, admin.AdminID.ToString()),
                new Claim(ClaimTypes.Name, admin.AdminName), new Claim(ClaimTypes.Role, "Admin")
            ], CookieAuthenticationDefaults.AuthenticationScheme)));
        return RedirectToAction(nameof(Index));
    }
    [HttpPost] public async Task<IActionResult> Logout() { await HttpContext.SignOutAsync(); return RedirectToAction(nameof(Login)); }
    public async Task<IActionResult> Index()
    {
        ViewBag.ProductCount = await db.Products.CountAsync();
        ViewBag.CustomerCount = await db.Customers.CountAsync();
        ViewBag.PendingCount = await db.PreOrders.CountAsync(o => o.Status == DeliveryStatus.Pending);
        return View();
    }
    public async Task<IActionResult> CustomerStuff() => View(await db.Customers.Include(c => c.PreOrders).ToListAsync());
    public async Task<IActionResult> CustomerDetails(int id)
    {
        var customer = await db.Customers.Include(c => c.PreOrders).SingleOrDefaultAsync(c => c.CustomerID == id);
        return customer == null ? NotFound() : View(customer);
    }
    [HttpPost] public async Task<IActionResult> CustomerStatus(int id, UserStatus status, DateTime? suspensionPeriod)
    {
        var customer = await db.Customers.FindAsync(id);
        if (customer == null) return NotFound();
        if (!ModelState.IsValid || !Enum.IsDefined(status) || (status == UserStatus.Suspended && (!suspensionPeriod.HasValue || suspensionPeriod <= DateTime.UtcNow)))
            TempData["Error"] = "Choose a valid status and future suspension expiry.";
        else {
            customer.Status = status; customer.SuspensionPeriod = status == UserStatus.Suspended ? suspensionPeriod : null;
            await db.SaveChangesAsync(); TempData["Success"] = "Customer status updated.";
        }
        return RedirectToAction(nameof(CustomerDetails), new { id });
    }
    public async Task<IActionResult> ProductStuff()
    {
        ViewBag.Categories = await db.ProductCategories.ToListAsync();
        ViewBag.Groups = await db.ProductOptionGroups.Include(g => g.Category).Include(g => g.ProductOptions).ToListAsync();
        return View(await db.Products.Include(p => p.Category).ToListAsync());
    }
    public IActionResult ProductDetails(int id) => RedirectToAction(nameof(EditProduct), new { id });
    [HttpPost] public Task<IActionResult> DeleteProduct(int id) => DeleteCatalogItem("product", id);
    [HttpPost] public Task<IActionResult> DeleteCategory(int id) => DeleteCatalogItem("category", id);
    [HttpPost] public Task<IActionResult> DeleteGroup(int id) => DeleteCatalogItem("group", id);
    [HttpPost] public Task<IActionResult> DeleteOption(int id) => DeleteCatalogItem("option", id);

    private async Task<IActionResult> DeleteCatalogItem(string kind, int id)
    {
        try
        {
            if (!ModelState.IsValid || id <= 0) throw new InvalidOperationException("Choose a valid catalog item.");
            await catalogDeletion.DeleteAsync(kind, id);
            TempData["Success"] = "Catalog item deleted.";
        }
        catch (InvalidOperationException error) { TempData["Error"] = error.Message; }
        return RedirectToAction(nameof(ProductStuff));
    }
    public async Task<IActionResult> EditProduct(int? id)
    {
        ViewBag.Categories = await db.ProductCategories.ToListAsync();
        var product = id.HasValue ? await db.Products.Include(p => p.Category).SingleOrDefaultAsync(p => p.ProductID == id) : new Product();
        return product == null ? NotFound() : View(product);
    }
    [HttpPost, RequestSizeLimit(3 * 1024 * 1024)]
    public async Task<IActionResult> EditProduct(int productID, int categoryID, string productName, decimal price, string? description, bool isActive, IFormFile? thumbnail, bool removeThumbnail)
    {
        if (!ModelState.IsValid || string.IsNullOrWhiteSpace(productName) || productName.Trim().Length < 3 || productName.Length > 120 || price < 0 || price > 100000 || !await db.ProductCategories.AnyAsync(c => c.CategoryID == categoryID))
        { TempData["Error"] = "Use a valid name, category, and nonnegative price."; return RedirectToAction(nameof(EditProduct), new { id = productID == 0 ? (int?)null : productID }); }
        var product = productID == 0 ? new Product() : await db.Products.FindAsync(productID);
        if (product == null) return NotFound();
        var previousThumbnail = product.Thumbnail;
        string? uploaded = null;
        try
        {
            if (thumbnail != null && !removeThumbnail) uploaded = await thumbnails.SaveAsync(thumbnail, HttpContext.RequestAborted);
        }
        catch (InvalidOperationException error)
        {
            TempData["Error"] = error.Message;
            return RedirectToAction(nameof(EditProduct), new { id = productID == 0 ? (int?)null : productID });
        }
        product.CategoryID = categoryID; product.ProductName = productName; product.Price = price;
        product.Description = description?.Trim() ?? ""; product.IsActive = isActive;
        product.Thumbnail = removeThumbnail ? null : uploaded ?? previousThumbnail;
        if (productID == 0) db.Products.Add(product);
        try { await db.SaveChangesAsync(); }
        catch { thumbnails.Delete(uploaded); throw; }
        if (removeThumbnail || uploaded != null) thumbnails.Delete(previousThumbnail);
        TempData["Success"] = "Product saved."; return RedirectToAction(nameof(ProductStuff));
    }
    [HttpPost] public async Task<IActionResult> SaveCategory(int categoryID, string categoryName)
    {
        if (!ModelState.IsValid || string.IsNullOrWhiteSpace(categoryName) || categoryName.Trim().Length < 3 || categoryName.Length > 100)
        { TempData["Error"] = "Category names must have 3–100 characters."; return RedirectToAction(nameof(ProductStuff)); }
        var category = categoryID == 0 ? new ProductCategory() : await db.ProductCategories.FindAsync(categoryID);
        if (category == null) return NotFound();
        category.CategoryName = categoryName;
        if (categoryID == 0) db.ProductCategories.Add(category);
        await db.SaveChangesAsync(); return RedirectToAction(nameof(ProductStuff));
    }
    [HttpPost] public async Task<IActionResult> SaveGroup(int optionGroupID, int categoryID, string groupName, int minSelections, int maxSelections)
    {
        if (!ModelState.IsValid || !await db.ProductCategories.AnyAsync(c => c.CategoryID == categoryID) || string.IsNullOrWhiteSpace(groupName) || groupName.Trim().Length < 3 ||
            minSelections < 0 || maxSelections < 1 || maxSelections > 3 || minSelections > maxSelections ||
            ((groupName.Equals("Size", StringComparison.OrdinalIgnoreCase) || groupName.Equals("Flavour", StringComparison.OrdinalIgnoreCase)) && (minSelections != 1 || maxSelections != 1)))
        { TempData["Error"] = "Use 0–3 selections. Size and flavour require exactly one."; return RedirectToAction(nameof(ProductStuff)); }
        var group = optionGroupID == 0 ? new ProductOptionGroup() : await db.ProductOptionGroups.FindAsync(optionGroupID);
        if (group == null) return NotFound();
        group.CategoryID = categoryID; group.GroupName = groupName; group.MinSelections = minSelections; group.MaxSelections = maxSelections;
        if (optionGroupID == 0) db.ProductOptionGroups.Add(group);
        await db.SaveChangesAsync(); return RedirectToAction(nameof(ProductStuff));
    }
    [HttpPost] public async Task<IActionResult> SaveOption(int optionID, int optionGroupID, string optionName, decimal price)
    {
        if (!ModelState.IsValid || !await db.ProductOptionGroups.AnyAsync(g => g.OptionGroupID == optionGroupID) || string.IsNullOrWhiteSpace(optionName) || optionName.Trim().Length < 3 || price < 0 || price > 100000)
        { TempData["Error"] = "Use a valid group, name, and nonnegative price."; return RedirectToAction(nameof(ProductStuff)); }
        var option = optionID == 0 ? new ProductOption() : await db.ProductOptions.FindAsync(optionID);
        if (option == null) return NotFound();
        option.OptionGroupID = optionGroupID; option.OptionName = optionName; option.Price = price;
        if (optionID == 0) db.ProductOptions.Add(option);
        await db.SaveChangesAsync(); return RedirectToAction(nameof(ProductStuff));
    }
    public async Task<IActionResult> DeliveryStuff(DateOnly? date)
    {
        var selected = date ?? clock.Today.AddDays(2);
        ViewBag.SelectedDate = selected;
        ViewBag.AllSlots = await db.TimeSlots.OrderBy(s => s.StartTime).ToListAsync();
        ViewBag.Overrides = await db.SlotCapacityOverrides.Where(o => o.Date == selected).ToListAsync();
        return View(await orders.SlotsAsync(selected));
    }
    [HttpPost] public async Task<IActionResult> DeleteSlot(int id, DateOnly? date)
    {
        try
        {
            if (!ModelState.IsValid || id <= 0) throw new InvalidOperationException("Choose a valid time slot.");
            await catalogDeletion.DeleteAsync("slot", id);
            TempData["Success"] = "Time slot deleted.";
        }
        catch (InvalidOperationException error) { TempData["Error"] = error.Message; }
        return RedirectToAction(nameof(DeliveryStuff), new { date });
    }
    [HttpPost] public async Task<IActionResult> SaveSlot(int timeSlotID, string name, TimeOnly startTime, TimeOnly endTime, int defaultCapacity, bool isActive)
    {
        if (!ModelState.IsValid || string.IsNullOrWhiteSpace(name) || name.Trim().Length < 3 || endTime <= startTime || defaultCapacity < 0 || defaultCapacity > 1000)
        { TempData["Error"] = "Use valid times and capacity between 0 and 1000."; return RedirectToAction(nameof(DeliveryStuff)); }
        await using var transaction = await orders.LockAsync();
        var slot = timeSlotID == 0 ? new TimeSlot() : await db.TimeSlots.FindAsync(timeSlotID);
        if (slot == null) return NotFound();
        if (timeSlotID != 0)
        {
            var active = await db.PreOrders.Where(o => o.TimeSlotID == timeSlotID && o.DeliveryDate >= clock.Today && o.Status != DeliveryStatus.Cancelled).ToListAsync();
            var overrides = await db.SlotCapacityOverrides.Where(o => o.TimeSlotID == timeSlotID).ToListAsync();
            if (active.Count > 0 && (slot.StartTime != startTime || slot.EndTime != endTime || !isActive) ||
                active.GroupBy(o => o.DeliveryDate).Any(g => g.Count() > (overrides.SingleOrDefault(o => o.Date == g.Key)?.Capacity ?? defaultCapacity)))
            { TempData["Error"] = "Upcoming bookings prevent this time, activity, or capacity change."; return RedirectToAction(nameof(DeliveryStuff)); }
        }
        slot.Name = name; slot.StartTime = startTime; slot.EndTime = endTime; slot.DefaultCapacity = defaultCapacity; slot.IsActive = isActive;
        if (timeSlotID == 0) db.TimeSlots.Add(slot);
        await db.SaveChangesAsync(); await transaction.CommitAsync(); return RedirectToAction(nameof(DeliveryStuff));
    }
    [HttpPost] public async Task<IActionResult> SaveCapacity(int timeSlotID, DateOnly date, int? capacity)
    {
        if (!ModelState.IsValid || date < clock.Today || capacity < 0 || capacity > 1000)
        { TempData["Error"] = "Choose a future date and capacity from 0–1000."; return RedirectToAction(nameof(DeliveryStuff), new { date }); }
        await using var transaction = await orders.LockAsync();
        var slot = await db.TimeSlots.FindAsync(timeSlotID);
        if (slot == null) return NotFound();
        var booked = await db.PreOrders.CountAsync(o => o.TimeSlotID == timeSlotID && o.DeliveryDate == date && o.Status != DeliveryStatus.Cancelled);
        if (booked > (capacity ?? slot.DefaultCapacity))
        { TempData["Error"] = "Capacity cannot be below existing bookings."; return RedirectToAction(nameof(DeliveryStuff), new { date }); }
        var item = await db.SlotCapacityOverrides.SingleOrDefaultAsync(o => o.TimeSlotID == timeSlotID && o.Date == date);
        if (!capacity.HasValue) { if (item != null) db.Remove(item); }
        else if (item == null) db.SlotCapacityOverrides.Add(new() { TimeSlotID = timeSlotID, Date = date, Capacity = capacity.Value });
        else item.Capacity = capacity.Value;
        await db.SaveChangesAsync(); await transaction.CommitAsync(); return RedirectToAction(nameof(DeliveryStuff), new { date });
    }
    public async Task<IActionResult> Orders()
    {
        ViewBag.Slots = await db.TimeSlots.Where(s => s.IsActive).ToListAsync();
        return View(await db.PreOrders.Include(o => o.Customer).Include(o => o.TimeSlot).Include(o => o.Products).ThenInclude(i => i.Options).OrderByDescending(o => o.OrderDate).ToListAsync());
    }
    [HttpPost] public async Task<IActionResult> OrderStatus(int id, DeliveryStatus status)
    {
        await using var transaction = await orders.LockAsync();
        var order = await db.PreOrders.Include(o => o.TimeSlot).SingleOrDefaultAsync(o => o.PreOrderID == id);
        if (order == null) return NotFound();
        var valid = (order.Status == DeliveryStatus.Pending && status == DeliveryStatus.Ongoing) ||
            (order.Status == DeliveryStatus.Ongoing && status == DeliveryStatus.Completed) ||
            (status == DeliveryStatus.Cancelled && orders.CanCancel(order));
        if (!valid) TempData["Error"] = "Invalid status transition. Cancellation requires more than 48 hours before delivery.";
        else { order.Status = status; if (status == DeliveryStatus.Cancelled) order.CancelledAt = clock.Now; await db.SaveChangesAsync(); await transaction.CommitAsync(); }
        return RedirectToAction(nameof(Orders));
    }
    [HttpPost] public async Task<IActionResult> ChangeDeliveryTime(int orderId, int timeSlotId)
    {
        try { await orders.MoveAsync(orderId, timeSlotId); TempData["Success"] = "Delivery slot updated."; }
        catch (InvalidOperationException e) { TempData["Error"] = e.Message; }
        return RedirectToAction(nameof(Orders));
    }
}

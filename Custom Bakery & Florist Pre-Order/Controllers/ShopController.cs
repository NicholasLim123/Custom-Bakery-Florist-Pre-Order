using System.Security.Claims;
using System.Text.Json;
using Custom_Bakery___Florist_Pre_Order.Data;
using Custom_Bakery___Florist_Pre_Order.Models;
using Custom_Bakery___Florist_Pre_Order.Services;
using Custom_Bakery___Florist_Pre_Order.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
namespace Custom_Bakery___Florist_Pre_Order.Controllers;
public class ShopController(AppDbContext db, OrderService orders, ShopClock clock) : Controller
{
    List<CartLine> ReadCart() => JsonSerializer.Deserialize<List<CartLine>>(HttpContext.Session.GetString("basket") ?? "[]") ?? [];
    void SaveCart(List<CartLine> cart) => HttpContext.Session.SetString("basket", JsonSerializer.Serialize(cart));
    int CustomerID => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    public async Task<IActionResult> Index(int? category, string? search)
    {
        var query = db.Products.Include(p => p.Category).Where(p => p.IsActive);
        if (category.HasValue) query = query.Where(p => p.CategoryID == category);
        if (!string.IsNullOrWhiteSpace(search)) query = query.Where(p => p.ProductName.Contains(search));
        ViewBag.Categories = await db.ProductCategories.ToListAsync();
        ViewBag.Category = category; ViewBag.Search = search;
        return View(await query.OrderBy(p => p.ProductName).ToListAsync());
    }
    public async Task<IActionResult> Customize(int id)
    {
        var product = await db.Products.Include(p => p.Category).SingleOrDefaultAsync(p => p.ProductID == id && p.IsActive);
        if (product == null) return NotFound();
        var groups = await db.ProductOptionGroups.Include(g => g.ProductOptions).Where(g => g.CategoryID == product.CategoryID).ToListAsync();
        return View(new CustomizeModel(product, groups, new CartLine { ProductID = id }));
    }
    [HttpPost]
    public async Task<IActionResult> Add(CartLine selection)
    {
        try
        {
            if (!ModelState.IsValid) throw new InvalidOperationException("Check the quantity and options.");
            await orders.PriceAsync([selection]);
            var cart = ReadCart();
            if (cart.Count >= 20) throw new InvalidOperationException("Your basket can contain up to 20 customized items.");
            cart.Add(selection); SaveCart(cart);
            TempData["Success"] = "Added to your basket.";
            return RedirectToAction(nameof(Cart));
        }
        catch (InvalidOperationException e) { TempData["Error"] = e.Message; return RedirectToAction(nameof(Customize), new { id = selection.ProductID }); }
    }
    public async Task<IActionResult> Cart()
    {
        var cart = ReadCart();
        try { return View(new CartModel(cart.Count == 0 ? [] : await orders.PriceAsync(cart))); }
        catch (InvalidOperationException e) { ViewBag.CartError = e.Message; return View(new CartModel([])); }
    }
    [HttpPost] public IActionResult Remove(int index)
    {
        var cart = ReadCart(); if (index >= 0 && index < cart.Count) cart.RemoveAt(index);
        SaveCart(cart); return RedirectToAction(nameof(Cart));
    }
    [HttpPost] public IActionResult Clear() { SaveCart([]); return RedirectToAction(nameof(Cart)); }

    [Authorize(Roles = "Customer")]
    public async Task<IActionResult> Checkout(DateOnly? date)
    {
        try
        {
            var form = new CheckoutModel { DeliveryDate = date ?? clock.Today.AddDays(2), SubmissionID = Guid.NewGuid() };
            HttpContext.Session.SetString("checkoutToken", form.SubmissionID.ToString());
            return View(new CheckoutPage(new(await orders.PriceAsync(ReadCart())), form, await orders.SlotsAsync(form.DeliveryDate)));
        }
        catch (InvalidOperationException e) { TempData["Error"] = e.Message; return RedirectToAction(nameof(Cart)); }
    }
    public async Task<IActionResult> Availability(DateOnly date) => Json(await orders.SlotsAsync(date));

    [HttpPost, Authorize(Roles = "Customer")]
    public async Task<IActionResult> Checkout(CheckoutModel form)
    {
        try
        {
            if (HttpContext.Session.GetString("checkoutToken") != form.SubmissionID.ToString())
                throw new InvalidOperationException("Checkout expired. Please reopen your basket.");
            if (!ModelState.IsValid)
                return View(new CheckoutPage(new(await orders.PriceAsync(ReadCart())), form, await orders.SlotsAsync(form.DeliveryDate)));
            var order = await orders.PlaceAsync(CustomerID, ReadCart(), form);
            SaveCart([]);
            TempData["Success"] = "Your pre-order is confirmed. Thank you!";
            return RedirectToAction(nameof(Details), new { id = order.PreOrderID });
        }
        catch (InvalidOperationException e)
        {
            ModelState.AddModelError("", e.Message);
            var cart = ReadCart();
            try { return View(new CheckoutPage(new(await orders.PriceAsync(cart)), form, await orders.SlotsAsync(form.DeliveryDate))); }
            catch (InvalidOperationException) { TempData["Error"] = e.Message; return RedirectToAction(nameof(Cart)); }
        }
    }
    [Authorize(Roles = "Customer")]
    public async Task<IActionResult> Orders() => View(await db.PreOrders.Include(o => o.TimeSlot).Include(o => o.Products).ThenInclude(i => i.Options)
        .Where(o => o.CustomerID == CustomerID).OrderByDescending(o => o.OrderDate).ToListAsync());
    [Authorize(Roles = "Customer")]
    public async Task<IActionResult> Details(int id)
    {
        var order = await db.PreOrders.Include(o => o.TimeSlot).Include(o => o.Products).ThenInclude(i => i.Options)
            .SingleOrDefaultAsync(o => o.PreOrderID == id && o.CustomerID == CustomerID);
        if (order == null) return NotFound();
        ViewBag.CanCancel = orders.CanCancel(order);
        return View(order);
    }
    [HttpPost, Authorize(Roles = "Customer")]
    public async Task<IActionResult> Cancel(int id)
    {
        try { await orders.CancelAsync(id, CustomerID); TempData["Success"] = "Your order was cancelled."; }
        catch (InvalidOperationException e) { TempData["Error"] = e.Message; }
        return RedirectToAction(nameof(Details), new { id });
    }
}

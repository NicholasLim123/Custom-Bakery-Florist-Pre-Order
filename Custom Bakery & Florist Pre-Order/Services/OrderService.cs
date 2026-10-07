using System.Data;
using Custom_Bakery___Florist_Pre_Order.Data;
using Custom_Bakery___Florist_Pre_Order.Enums;
using Custom_Bakery___Florist_Pre_Order.Models;
using Custom_Bakery___Florist_Pre_Order.ViewModels;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Data.SqlClient;
namespace Custom_Bakery___Florist_Pre_Order.Services;

public class OrderService(AppDbContext db, ShopClock clock)
{
    // All booking and capacity mutations share a database lock, including across app instances.
    public async Task<IDbContextTransaction> LockAsync()
    {
        var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        try
        {
            await db.Database.ExecuteSqlRawAsync("""
                DECLARE @result int;
                EXEC @result = sp_getapplock @Resource = 'BakeryDeliveryCapacity',
                    @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 10000;
                IF @result < 0 THROW 51000, 'Booking is busy. Please try again.', 1;
                """);
            return transaction;
        }
        catch (SqlException e) when (e.Number is 51000 or 1205)
        {
            await transaction.DisposeAsync();
            throw new InvalidOperationException("The shop is processing another booking. Please try again.", e);
        }
        catch { await transaction.DisposeAsync(); throw; }
    }

    public async Task<List<PricedLine>> PriceAsync(List<CartLine> cart)
    {
        if (cart.Count == 0 || cart.Count > 20) throw new InvalidOperationException("Your basket must contain 1–20 items.");
        var lines = new List<PricedLine>();
        foreach (var line in cart)
        {
            if (line.Quantity < 1 || line.Quantity > 99) throw new InvalidOperationException("Quantity must be between 1 and 99.");
            var product = await db.Products.Include(p => p.Category).SingleOrDefaultAsync(p => p.ProductID == line.ProductID && p.IsActive)
                ?? throw new InvalidOperationException("A product in your basket is no longer available.");
            var groups = await db.ProductOptionGroups.Include(g => g.ProductOptions).Where(g => g.CategoryID == product.CategoryID).ToListAsync();
            if (line.OptionIDs.Count != line.OptionIDs.Distinct().Count()) throw new InvalidOperationException("An option cannot be selected twice.");
            var options = groups.SelectMany(g => g.ProductOptions).Where(o => line.OptionIDs.Contains(o.OptionID)).ToList();
            if (options.Count != line.OptionIDs.Count) throw new InvalidOperationException("An option does not belong to this product.");
            foreach (var group in groups)
            {
                var count = options.Count(o => o.OptionGroupID == group.OptionGroupID);
                var singleChoice = group.GroupName.Equals("Size", StringComparison.OrdinalIgnoreCase) || group.GroupName.Equals("Flavour", StringComparison.OrdinalIgnoreCase);
                if ((singleChoice && count != 1) || count < group.MinSelections || count > group.MaxSelections || count > 3)
                    throw new InvalidOperationException($"Choose {group.MinSelections}–{group.MaxSelections} options for {group.GroupName}.");
            }
            if (product.Price < 0 || options.Any(o => o.Price < 0)) throw new InvalidOperationException("This product has invalid pricing. Please contact the shop.");
            lines.Add(new(line, product, options));
        }
        return lines;
    }

    public async Task<List<DeliverySlotViewModel>> SlotsAsync(DateOnly date)
    {
        var slots = await db.TimeSlots.Where(s => s.IsActive).OrderBy(s => s.StartTime).ToListAsync();
        var overrides = await db.SlotCapacityOverrides.Where(o => o.Date == date).ToListAsync();
        var counts = await db.PreOrders.Where(o => o.DeliveryDate == date && o.Status != DeliveryStatus.Cancelled)
            .GroupBy(o => o.TimeSlotID).Select(g => new { ID = g.Key, Count = g.Count() }).ToListAsync();
        return slots.Select(s => new DeliverySlotViewModel {
            TimeSlotID = s.TimeSlotID, Name = s.Name, StartTime = s.StartTime, EndTime = s.EndTime,
            Capacity = overrides.SingleOrDefault(o => o.TimeSlotID == s.TimeSlotID)?.Capacity ?? s.DefaultCapacity,
            OrdersTaken = counts.SingleOrDefault(c => c.ID == s.TimeSlotID)?.Count ?? 0
        }).ToList();
    }

    public async Task<PreOrder> PlaceAsync(int customerID, List<CartLine> cart, CheckoutModel form)
    {
        await using var transaction = await LockAsync();
        var existing = await db.PreOrders.SingleOrDefaultAsync(o => o.SubmissionID == form.SubmissionID);
        if (existing != null)
        {
            if (existing.CustomerID != customerID) throw new InvalidOperationException("Invalid order submission.");
            await transaction.CommitAsync();
            return existing;
        }
        if (form.SubmissionID == Guid.Empty) throw new InvalidOperationException("Please reopen checkout.");
        var customer = await db.Customers.FindAsync(customerID);
        if (customer?.Status != UserStatus.Active) throw new InvalidOperationException("Your account is not active.");
        var slot = await db.TimeSlots.SingleOrDefaultAsync(s => s.TimeSlotID == form.TimeSlotID && s.IsActive)
            ?? throw new InvalidOperationException("Choose an active delivery slot.");
        ValidateDate(form.DeliveryDate, slot);
        var capacity = (await SlotsAsync(form.DeliveryDate)).Single(s => s.TimeSlotID == slot.TimeSlotID);
        if (capacity.OrdersTaken >= capacity.Capacity) throw new InvalidOperationException("That delivery slot is now full. Please choose another.");
        var lines = await PriceAsync(cart);
        var order = new PreOrder {
            CustomerID = customerID, TimeSlotID = slot.TimeSlotID, DeliveryDate = form.DeliveryDate,
            DeliveryAddress = form.DeliveryAddress.Trim(), Phone = form.Phone.Trim(), Notes = form.Notes?.Trim(),
            OrderDate = clock.Now, SubmissionID = form.SubmissionID,
            Products = lines.Select(l => new PreOrderItem {
                ProductID = l.Product.ProductID, ProductName = l.Product.ProductName, Quantity = l.Selection.Quantity, BasePrice = l.Product.Price,
                Options = l.Options.Select(o => new PreOrderItemOption { OptionID = o.OptionID, OptionName = o.OptionName, BasePrice = o.Price }).ToList()
            }).ToList()
        };
        db.PreOrders.Add(order);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return order;
    }

    public void ValidateDate(DateOnly date, TimeSlot slot)
    {
        if (date < clock.Today.AddDays(2) || date.ToDateTime(slot.StartTime) < clock.Now.AddHours(48))
            throw new InvalidOperationException("Delivery must be at least 2 days and 48 hours from now.");
    }
    public bool CanCancel(PreOrder order) =>
        order.Status == DeliveryStatus.Pending && order.DeliveryDate.ToDateTime(order.TimeSlot.StartTime) > clock.Now.AddHours(48);

    public async Task CancelAsync(int orderID, int customerID)
    {
        await using var transaction = await LockAsync();
        var order = await db.PreOrders.Include(o => o.TimeSlot).SingleOrDefaultAsync(o => o.PreOrderID == orderID && o.CustomerID == customerID)
            ?? throw new InvalidOperationException("Order not found.");
        if (!CanCancel(order)) throw new InvalidOperationException("Only pending orders more than 48 hours before delivery can be cancelled.");
        order.Status = DeliveryStatus.Cancelled;
        order.CancelledAt = clock.Now;
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
    }

    public async Task MoveAsync(int orderID, int slotID)
    {
        await using var transaction = await LockAsync();
        var order = await db.PreOrders.FindAsync(orderID) ?? throw new InvalidOperationException("Order not found.");
        if (order.Status != DeliveryStatus.Pending) throw new InvalidOperationException("Only pending orders can be rescheduled.");
        var slot = await db.TimeSlots.SingleOrDefaultAsync(s => s.TimeSlotID == slotID && s.IsActive) ?? throw new InvalidOperationException("Slot not found.");
        ValidateDate(order.DeliveryDate, slot);
        if (order.TimeSlotID != slotID)
        {
            var capacity = (await SlotsAsync(order.DeliveryDate)).Single(s => s.TimeSlotID == slotID);
            if (capacity.OrdersTaken >= capacity.Capacity) throw new InvalidOperationException("The selected slot is full.");
            order.TimeSlotID = slotID;
            await db.SaveChangesAsync();
        }
        await transaction.CommitAsync();
    }
}

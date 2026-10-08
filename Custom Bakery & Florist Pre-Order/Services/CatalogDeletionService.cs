using Custom_Bakery___Florist_Pre_Order.Data;
using Microsoft.EntityFrameworkCore;
namespace Custom_Bakery___Florist_Pre_Order.Services;

public class CatalogDeletionService(AppDbContext db, OrderService orders, ThumbnailService thumbnails)
{
    public async Task DeleteAsync(string kind, int id)
    {
        string? thumbnail = null;
        await using var transaction = await orders.LockAsync();
        switch (kind)
        {
            case "slot":
                var slot = await db.TimeSlots.FindAsync(id) ?? throw new InvalidOperationException("Time slot not found.");
                if (await db.PreOrders.AnyAsync(o => o.TimeSlotID == id))
                    throw new InvalidOperationException("This time slot appears in an order and cannot be deleted. Turn off Active when it has no upcoming bookings instead.");
                db.SlotCapacityOverrides.RemoveRange(await db.SlotCapacityOverrides.Where(o => o.TimeSlotID == id).ToListAsync());
                db.TimeSlots.Remove(slot);
                break;
            case "product":
                var product = await db.Products.FindAsync(id) ?? throw new InvalidOperationException("Product not found.");
                if (await db.PreOrderItems.AnyAsync(i => i.ProductID == id))
                    throw new InvalidOperationException("This product appears in an order and cannot be deleted. Edit it and turn off availability instead.");
                thumbnail = product.Thumbnail;
                db.Products.Remove(product);
                break;
            case "category":
                var category = await db.ProductCategories.FindAsync(id) ?? throw new InvalidOperationException("Category not found.");
                if (await db.Products.AnyAsync(p => p.CategoryID == id) || await db.ProductOptionGroups.AnyAsync(g => g.CategoryID == id))
                    throw new InvalidOperationException("Move or delete this category’s products and option groups before deleting the category.");
                db.ProductCategories.Remove(category);
                break;
            case "group":
                var group = await db.ProductOptionGroups.Include(g => g.ProductOptions).SingleOrDefaultAsync(g => g.OptionGroupID == id)
                    ?? throw new InvalidOperationException("Option group not found.");
                if (await db.PreOrderItemOptions.AnyAsync(o => o.ProductOption.OptionGroupID == id))
                    throw new InvalidOperationException("This group contains options used in an order and cannot be deleted.");
                db.ProductOptions.RemoveRange(group.ProductOptions);
                db.ProductOptionGroups.Remove(group);
                break;
            case "option":
                var option = await db.ProductOptions.Include(o => o.ProductOptionGroup).SingleOrDefaultAsync(o => o.OptionID == id)
                    ?? throw new InvalidOperationException("Option not found.");
                if (await db.PreOrderItemOptions.AnyAsync(o => o.OptionID == id))
                    throw new InvalidOperationException("This option appears in an order and cannot be deleted.");
                var remaining = await db.ProductOptions.CountAsync(o => o.OptionGroupID == option.OptionGroupID && o.OptionID != id);
                if (remaining < option.ProductOptionGroup.MinSelections)
                    throw new InvalidOperationException("Deleting this option would leave too few choices for the group’s minimum selections. Adjust the group or delete the entire unused group instead.");
                db.ProductOptions.Remove(option);
                break;
            default:
                throw new InvalidOperationException("Unknown catalog item.");
        }
        try { await db.SaveChangesAsync(); await transaction.CommitAsync(); }
        catch (DbUpdateException error)
        {
            throw new InvalidOperationException("This item is still in use and cannot be deleted. Refresh the catalog and try again.", error);
        }
        if (thumbnail != null) thumbnails.Delete(thumbnail);
    }
}

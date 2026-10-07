using System.Security.Claims;
using Custom_Bakery___Florist_Pre_Order.Data;
using Custom_Bakery___Florist_Pre_Order.Enums;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
namespace Custom_Bakery___Florist_Pre_Order.Services;
public class AccountCookieEvents(AppDbContext db) : CookieAuthenticationEvents
{
    public override async Task ValidatePrincipal(CookieValidatePrincipalContext context)
    {
        var principal = context.Principal;
        var validID = int.TryParse(principal?.FindFirstValue(ClaimTypes.NameIdentifier), out var id);
        var valid = false;
        if (validID && principal!.IsInRole("Customer"))
        {
            var customer = await db.Customers.FindAsync(id);
            if (customer?.Status == UserStatus.Suspended && customer.SuspensionPeriod <= DateTime.UtcNow)
            { customer.Status = UserStatus.Active; customer.SuspensionPeriod = null; customer.LoginAttempts = 0; await db.SaveChangesAsync(); }
            valid = customer?.Status == UserStatus.Active;
        }
        else if (validID && principal!.IsInRole("Admin")) valid = await db.Admins.FindAsync(id) != null;
        if (!valid) { context.RejectPrincipal(); await context.HttpContext.SignOutAsync(); }
    }
}

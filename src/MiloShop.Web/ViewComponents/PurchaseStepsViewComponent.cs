using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiloShop.Web.ViewModels.Home;

namespace MiloShop.Web.ViewComponents;

public class PurchaseStepsViewComponent(MiloDbContext db, UserManager<ApplicationUser> users) : ViewComponent
{
    public async Task<IViewComponentResult> InvokeAsync()
    {
        var identity = HttpContext.User;
        var userId = identity.Identity?.IsAuthenticated == true ? users.GetUserId(identity) : null;
        if (userId is null)
            return View(new PurchaseProgress());

        var account = await db.Users.AsNoTracking()
            .Where(user => user.Id == userId)
            .Select(user => new
            {
                user.FullName,
                user.PhoneNumber,
                user.Address,
                HasItems = user.CartItems.Any(),
                HasUnavailableItems = user.CartItems.Any(item =>
                    item.Quantity <= 0 || !item.Product.IsActive || item.Product.StockQuantity < item.Quantity)
            })
            .SingleOrDefaultAsync(HttpContext.RequestAborted);

        if (account is null)
            return View(new PurchaseProgress());

        var hasDeliveryDetails = !string.IsNullOrWhiteSpace(account.FullName) &&
            !string.IsNullOrWhiteSpace(account.PhoneNumber) &&
            !string.IsNullOrWhiteSpace(account.Address);
        var cart = account.HasUnavailableItems ? PurchaseCartState.NeedsReview
            : account.HasItems ? PurchaseCartState.Ready : PurchaseCartState.Empty;
        return View(new PurchaseProgress(true, hasDeliveryDetails, cart));
    }
}

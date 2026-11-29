using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiloShop.Domain.Entities;
using MiloShop.Web.ViewModels.Dashboard;

namespace MiloShop.Web.Controllers;

[Route("Admin/Home/[action]/{id?}")]
[Authorize(Roles = "Admin")]
public class AdminHomeController(MiloDbContext db) : Controller
{
    [HttpGet("/Admin", Name = "AdminDashboard")]
    [HttpGet("/Admin/Home")]
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var totals = await db.Orders.GroupBy(_ => 1).Select(group => new
        {
            Count = group.Count(),
            Value = group.Sum(o => o.FinalAmount ?? o.TotalAmount - (o.DiscountAmount ?? 0m)),
            Pending = group.Count(o => o.Status == Order.PendingReviewStatus)
        }).SingleOrDefaultAsync(cancellationToken);
        var active = await db.Products.CountAsync(p => p.IsActive, cancellationToken);
        var recent = await db.Orders.OrderByDescending(o => o.OrderedAt).ThenByDescending(o => o.Id)
            .Take(5).Select(OrderSummary.FromOrder).ToListAsync(cancellationToken);
        var popular = await db.OrderItems.GroupBy(i => new { i.ProductId, i.Product!.Title })
            .OrderByDescending(g => g.Sum(i => i.Quantity)).ThenBy(g => g.Key.ProductId).Take(5)
            .Select(g => new PopularProduct(g.Key.ProductId, g.Key.Title, g.Sum(i => i.Quantity)))
            .ToListAsync(cancellationToken);
        return View(new AdminOverview(totals?.Count ?? 0, totals?.Value ?? 0m,
            totals?.Pending ?? 0, active, recent, popular));
    }
}

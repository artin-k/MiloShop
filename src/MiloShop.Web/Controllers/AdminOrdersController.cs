using MiloShop.Domain.Entities;
using MiloShop.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MiloShop.Web.Controllers
{
    [Route("Admin/Orders/[action]/{id?}")]
    [Authorize(Roles = "Admin")]
    [AutoValidateAntiforgeryToken]
    public class AdminOrdersController : Controller
    {
        private readonly MiloDbContext _context;

        public AdminOrdersController(MiloDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        [HttpGet("/Admin/Orders", Name = "AdminOrdersIndex")]
        public async Task<IActionResult> Index(bool pending = false, int page = 1)
        {
            var query = _context.Orders.AsNoTracking();
            if (pending) query = query.Where(o => o.Status == Order.PendingReviewStatus);
            const int pageSize = 25;
            var pages = Math.Max(1, (int)Math.Ceiling(await query.CountAsync() / (double)pageSize));
            page = Math.Clamp(page, 1, pages);
            var orders = await query.OrderByDescending(o => o.OrderedAt).ThenByDescending(o => o.Id)
                .Skip((page - 1) * pageSize).Take(pageSize).Include(o => o.Items).ToListAsync();
            var userIds = orders.Select(o => o.UserId).Distinct().ToList();
            ViewBag.OrderUsers = await _context.Users.AsNoTracking()
                .Where(user => userIds.Contains(user.Id)).ToDictionaryAsync(user => user.Id);
            ViewBag.Page = page;
            ViewBag.Pages = pages;
            ViewBag.Pending = pending;
            return View(orders);
        }

        [HttpPost]
        public async Task<IActionResult> Advance(int id, string fromStatus)
        {
            var next = Order.NextStatus(fromStatus);
            if (next is null) return BadRequest();
            var updated = await _context.Orders.Where(o => o.Id == id && o.Status == fromStatus)
                .ExecuteUpdateAsync(update => update.SetProperty(o => o.Status, next));
            TempData["DashboardNotice"] = updated == 1
                ? "وضعیت سفارش به‌روز شد." : "وضعیت سفارش تغییر کرده است. وضعیت فعلی را بررسی کنید.";
            return RedirectToAction(nameof(Details), new { id });
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var order = await _context.Orders
                .Include(o => o.Items)
                    .ThenInclude(oi => oi.Product)
                .AsNoTracking()
                .FirstOrDefaultAsync(o => o.Id == id);

            if (order == null) return NotFound();

            ViewBag.OrderUser = await _context.Users
                .AsNoTracking()
                .FirstOrDefaultAsync(user => user.Id == order.UserId);

            ViewData["Title"] = $"جزئیات سفارش #{order.Id}";
            return View(order);
        }
    }
}

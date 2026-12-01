using MiloShop.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiloShop.Infrastructure.Persistence;
using MiloShop.Domain.Entities;

namespace MiloShop.Web.Controllers
{
    [Route("Admin/Coupons/[action]/{id?}")]
    [Authorize(Roles = "Admin")]
    public class AdminCouponsController : Controller
    {
        private readonly MiloDbContext _context;

        public AdminCouponsController(MiloDbContext context)
        {
            _context = context;
        }

        [HttpGet("/Admin/Coupons", Name = "AdminCouponsIndex")]
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            ViewData["Title"] = "Coupons";
            var items = await _context.Coupons
                .AsNoTracking()
                .OrderByDescending(x => x.Id)
                .ToListAsync();

            return View(items);
        }

        [HttpGet]
        public IActionResult Create()
        {
            ViewData["Title"] = "Create Coupon";
            return View("Form", new Coupon());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Coupon model, string? expiryDate = null)
        {
            ApplyExpiry(model, expiryDate);
            await ValidateCouponAsync(model, null);

            if (!ModelState.IsValid)
            {
                ViewData["Title"] = "Create Coupon";
                return View("Form", model);
            }

            model.Code = NormalizeCode(model.Code);
            _context.Coupons.Add(model);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var item = await _context.Coupons.FindAsync(id);
            if (item == null) return NotFound();

            ViewData["Title"] = "Edit Coupon";
            return View("Form", item);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Coupon model, string? expiryDate = null)
        {
            if (id != model.Id) return BadRequest();

            ApplyExpiry(model, expiryDate);
            await ValidateCouponAsync(model, id);

            if (!ModelState.IsValid)
            {
                ViewData["Title"] = "Edit Coupon";
                return View("Form", model);
            }

            var item = await _context.Coupons.FindAsync(id);
            if (item == null) return NotFound();

            item.Code = NormalizeCode(model.Code);
            item.Type = model.Type;
            item.Value = model.Value;
            item.ExpireAt = model.ExpireAt;
            item.UsageLimit = model.UsageLimit;
            item.MinOrderAmount = model.MinOrderAmount;
            item.IsActive = model.IsActive;

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var item = await _context.Coupons.FindAsync(id);
            if (item == null) return NotFound();

            if (await _context.Offers.AnyAsync(o => o.CouponId == id))
            {
                TempData["DashboardNotice"] = "این کد به پیشنهاد متصل است. برای توقف استفاده، آن را غیرفعال کنید.";
                return RedirectToAction(nameof(Index));
            }

            _context.Coupons.Remove(item);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        private void ApplyExpiry(Coupon model, string? expiryDate)
        {
            if (string.IsNullOrWhiteSpace(expiryDate)) return;
            if (JalaliDate.TryDate(expiryDate, out var date)) model.ExpireAt = date;
            else ModelState.AddModelError("ExpiryDate", "تاریخ شمسی معتبر وارد کنید.");
        }

        private static string NormalizeCode(string? code)
        {
            return (code ?? string.Empty).Trim().ToUpper();
        }

        private async Task ValidateCouponAsync(Coupon model, int? existingId)
        {
            var code = NormalizeCode(model.Code);
            if (string.IsNullOrWhiteSpace(code))
            {
                ModelState.AddModelError(nameof(Coupon.Code), "کد را وارد کنید.");
            }
            else
            {
                var exists = await _context.Coupons.AnyAsync(c => c.Code == code && (!existingId.HasValue || c.Id != existingId.Value));
                if (exists)
                {
                    ModelState.AddModelError(nameof(Coupon.Code), "این کد قبلاً ثبت شده است.");
                }
            }

            if (model.Type == CouponType.Percent)
            {
                if (model.Value <= 0 || model.Value > 100)
                {
                    ModelState.AddModelError(nameof(Coupon.Value), "درصد باید بیشتر از صفر و حداکثر ۱۰۰ باشد.");
                }
            }
            else
            {
                if (model.Value <= 0)
                {
                    ModelState.AddModelError(nameof(Coupon.Value), "مبلغ تخفیف باید بیشتر از صفر باشد.");
                }
            }

            if (model.UsageLimit.HasValue && model.UsageLimit.Value < 0)
            {
                ModelState.AddModelError(nameof(Coupon.UsageLimit), "حد دفعات استفاده نمی‌تواند منفی باشد.");
            }

            if (model.MinOrderAmount.HasValue && model.MinOrderAmount.Value < 0)
            {
                ModelState.AddModelError(nameof(Coupon.MinOrderAmount), "حداقل خرید نمی‌تواند منفی باشد.");
            }
        }
    }
}

using MiloShop.Web.ViewModels.Admin;
using MiloShop.Web.Models;
using System.Globalization;
using Microsoft.Data.SqlClient;
using MiloShop.Infrastructure.Persistence;
using MiloShop.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace MiloShop.Web.Controllers
{
    [Route("Admin/Offers/[action]/{id?}")]
    [Authorize(Roles = "Admin")]
    public class AdminOffersController : Controller
    {
        private readonly MiloDbContext _context;
        private readonly IWebHostEnvironment _env;

        public AdminOffersController(MiloDbContext context, IWebHostEnvironment env)
        {
            _context = context;
            _env = env;
        }

        [HttpGet("/Admin/Offers", Name = "AdminOffersIndex")]
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            ViewData["Title"] = "Offers";

            var items = await _context.Offers
                .AsNoTracking()
                .Include(o => o.Product)
                .Include(o => o.Coupon)
                .OrderByDescending(o => o.Id)
                .ToListAsync();

            return View(items);
        }

        [HttpGet]
        public IActionResult Create() => View("Discount", new DiscountOfferForm());

        [HttpGet]
        public IActionResult Calendar(int? year, int? month)
        {
            var calendar = new PersianCalendar();
            var today = JalaliDate.TehranTime(DateTime.UtcNow);
            var y = year ?? calendar.GetYear(today);
            var m = month ?? calendar.GetMonth(today);
            if (y < 1 || y >= calendar.GetYear(DateTime.MaxValue) || m < 1 || m > 12)
                return BadRequest();
            var first = calendar.ToDateTime(y, m, 1, 0, 0, 0, 0);
            return Json(new { year = y, month = m, offset = ((int)first.DayOfWeek + 1) % 7,
                days = calendar.GetDaysInMonth(y, m), today = JalaliDate.Format(today) });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Publish(DiscountOfferForm form)
        {
            var now = DateTime.UtcNow;
            var code = (form.Code ?? "").Trim().ToUpperInvariant();
            if (form.Value is not > 0 || form.Value > 9999999999999999.99m ||
                decimal.Round(form.Value.Value, 2) != form.Value ||
                !Enum.IsDefined(form.Type) || (form.Type == CouponType.Percent && form.Value > 100))
                ModelState.AddModelError(nameof(form.Value), "مقدار تخفیف معتبر وارد کنید (درصد تا ۱۰۰، حداکثر دو رقم اعشار).");
            if (!JalaliDate.TryUtc(form.DeadlineDate, form.DeadlineTime, out var deadline) || deadline <= now)
                ModelState.AddModelError(nameof(form.DeadlineDate), "تاریخ شمسی و ساعت پایان باید معتبر و در آینده باشد.");
            if (!ModelState.IsValid) return View("Discount", form);

            // Serialize publication against the same code, including previously standalone coupons.
            await using var tx = _context.Database.IsRelational()
                ? await _context.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable)
                : null;
            Offer? offer = null;
            if (form.Id != 0)
            {
                offer = await _context.Offers.Include(o => o.Coupon)
                    .SingleOrDefaultAsync(o => o.Id == form.Id && o.Kind == OfferKind.Coupon);
                if (offer?.Coupon is null) return NotFound();
                if (await _context.Offers.AnyAsync(o => o.Id != offer.Id && o.CouponId == offer.CouponId))
                    return RedirectToAction(nameof(Advanced), new { id = offer.Id });
                if (deadline <= offer.StartsAt)
                    ModelState.AddModelError(nameof(form.DeadlineDate), "پایان باید پس از شروع پیشنهاد باشد.");
            }
            var existing = await _context.Coupons.SingleOrDefaultAsync(c => c.Code == code);
            if (existing != null && existing.Id != offer?.CouponId)
            {
                if (offer != null || await _context.Offers.AnyAsync(o => o.CouponId == existing.Id))
                    ModelState.AddModelError(nameof(form.Code), "این کد قبلاً استفاده شده است. پیشنهاد قبلی را ویرایش کنید یا کد دیگری وارد کنید.");
                else if (existing.Type != form.Type || existing.Value != form.Value)
                    ModelState.AddModelError(nameof(form.Value), "این کد از قبل ثبت شده است. نوع و مقدار تخفیف را مطابق کد موجود وارد کنید.");
            }
            var coupon = offer?.Coupon ?? existing ?? new Coupon();
            if (!coupon.IsActive || (coupon.UsageLimit.HasValue && coupon.UsedCount >= coupon.UsageLimit))
                ModelState.AddModelError(nameof(form.Code), "این کد غیرفعال است یا ظرفیت استفاده از آن تمام شده است.");
            if (coupon.ExpireAt?.Date < deadline.AddTicks(-1).Date)
                ModelState.AddModelError(nameof(form.DeadlineDate), "اعتبار کد قبل از این مهلت تمام می‌شود. مهلت را کوتاه‌تر کنید یا اعتبار کد را تغییر دهید.");
            if (!ModelState.IsValid) return View("Discount", form);

            coupon.Code = code;
            coupon.Type = form.Type;
            coupon.Value = form.Value!.Value;
            if (offer is null)
            {
                offer = new Offer { Kind = OfferKind.Coupon, StartsAt = now, Coupon = coupon, Title = "تخفیف ویژهٔ میلو" };
                _context.Offers.Add(offer);
            }
            offer.EndsAt = deadline;
            offer.IsActive = true;
            try
            {
                await _context.SaveChangesAsync();
                if (tx != null) await tx.CommitAsync();
            }
            catch (DbUpdateException e) when (e.InnerException is SqlException { Number: 1205 or 2601 or 2627 })
            {
                ModelState.AddModelError(nameof(form.Code), "این کد هم‌زمان در حال تغییر بود. فهرست پیشنهادها را بررسی کنید و دوباره تلاش کنید.");
                return View("Discount", form);
            }
            TempData["DashboardNotice"] = "پیشنهاد تخفیف ذخیره شد.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Advanced(int? id)
        {
            if (id.HasValue) return await AdvancedEdit(id.Value);
            await FillLookups();
            var local = JalaliDate.TehranTime(DateTime.UtcNow);
            return View("Advanced", new OfferEditVm { Kind = OfferKind.Product,
                StartDate = JalaliDate.Format(local), StartTime = local.ToString("HH:mm"), EndTime = "23:59" });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(OfferEditVm vm)
        {
            await ValidateOffer(vm);

            var uploadedUrl = ModelState.IsValid ? await SaveOfferBannerAsync(vm.BannerFile) : null;
            if (!ModelState.IsValid)
            {
                ViewData["Title"] = "Create Offer";
                await FillLookups();
                return View("Advanced", vm);
            }

            var bannerUrl = uploadedUrl ?? (string.IsNullOrWhiteSpace(vm.BannerImageUrl) ? null : vm.BannerImageUrl.Trim());

            var offer = new Offer
            {
                Kind = vm.Kind,
                Title = vm.Title.Trim(),
                IsActive = vm.IsActive,
                StartsAt = vm.StartsAt,
                EndsAt = vm.EndsAt,
                BannerImageUrl = bannerUrl,

                ProductId = vm.Kind == OfferKind.Product ? vm.ProductId : null,
                ProductPercentOff = vm.Kind == OfferKind.Product ? vm.ProductPercentOff : null,
                OfferPrice = vm.Kind == OfferKind.Product ? vm.OfferPrice : null,

                CouponId = vm.Kind == OfferKind.Coupon ? vm.CouponId : null,
            };

            _context.Offers.Add(offer);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var offer = await _context.Offers.Include(o => o.Coupon).AsNoTracking()
                .SingleOrDefaultAsync(o => o.Id == id);
            if (offer is null) return NotFound();
            if (offer.Coupon is null || offer.Kind != OfferKind.Coupon || offer.EndsAt == null ||
                offer.StartsAt > DateTime.UtcNow || await _context.Offers.AnyAsync(o => o.Id != id && o.CouponId == offer.CouponId))
                return await AdvancedEdit(id);
            var local = JalaliDate.TehranTime(offer.EndsAt.Value);
            return View("Discount", new DiscountOfferForm { Id = id, Code = offer.Coupon.Code,
                Type = offer.Coupon.Type, Value = offer.Coupon.Value,
                DeadlineDate = JalaliDate.Format(local), DeadlineTime = local.ToString("HH:mm") });
        }

        private async Task<IActionResult> AdvancedEdit(int id)
        {
            var offer = await _context.Offers
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.Id == id);

            if (offer == null) return NotFound();

            ViewData["Title"] = "Edit Offer";
            await FillLookups();

            var vm = new OfferEditVm
            {
                Id = offer.Id,
                Kind = offer.Kind,
                Title = offer.Title,
                IsActive = offer.IsActive,
                StartsAt = offer.StartsAt,
                EndsAt = offer.EndsAt,
                BannerImageUrl = offer.BannerImageUrl,

                ProductId = offer.ProductId,
                ProductPercentOff = offer.ProductPercentOff,
                OfferPrice = offer.OfferPrice,

                CouponId = offer.CouponId
            };

            var start = JalaliDate.TehranTime(vm.StartsAt);
            vm.StartDate = JalaliDate.Format(start);
            vm.StartTime = start.ToString("HH:mm");
            if (vm.EndsAt is DateTime end)
            {
                var localEnd = JalaliDate.TehranTime(end);
                vm.EndDate = JalaliDate.Format(localEnd);
                vm.EndTime = localEnd.ToString("HH:mm");
            }
            return View("Advanced", vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, OfferEditVm vm)
        {
            if (id != vm.Id) return BadRequest();

            await ValidateOffer(vm);

            var offer = await _context.Offers.FirstOrDefaultAsync(x => x.Id == id);
            if (offer == null) return NotFound();

            if (offer.Kind == OfferKind.Coupon && (vm.Kind != OfferKind.Coupon || vm.CouponId != offer.CouponId))
                ModelState.AddModelError(nameof(vm.CouponId), "برای تغییر کد، پیشنهاد قبلی را متوقف و یک پیشنهاد جدید بسازید.");
            var uploadedUrl = ModelState.IsValid ? await SaveOfferBannerAsync(vm.BannerFile) : null;
            if (!ModelState.IsValid)
            {
                ViewData["Title"] = "Edit Offer";
                await FillLookups();
                return View("Advanced", vm);
            }

            var finalBannerImageUrl = uploadedUrl;
            if (string.IsNullOrWhiteSpace(finalBannerImageUrl))
            {
                finalBannerImageUrl = string.IsNullOrWhiteSpace(vm.BannerImageUrl)
                    ? offer.BannerImageUrl
                    : vm.BannerImageUrl.Trim();
            }

            offer.Kind = vm.Kind;
            offer.Title = vm.Title.Trim();
            offer.IsActive = vm.IsActive;
            offer.StartsAt = vm.StartsAt;
            offer.EndsAt = vm.EndsAt;
            offer.BannerImageUrl = finalBannerImageUrl;

            if (vm.Kind == OfferKind.Product)
            {
                offer.ProductId = vm.ProductId;
                offer.ProductPercentOff = vm.ProductPercentOff;
                offer.OfferPrice = vm.OfferPrice;
                offer.CouponId = null;
            }
            else
            {
                offer.CouponId = vm.CouponId;
                offer.ProductId = null;
                offer.ProductPercentOff = null;
                offer.OfferPrice = null;
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var offer = await _context.Offers.FindAsync(id);
            if (offer == null) return NotFound();

            // Keep the link so retiring a campaign cannot turn its code into a standalone coupon.
            if (offer.Kind == OfferKind.Coupon) offer.IsActive = false;
            else _context.Offers.Remove(offer);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        private async Task FillLookups()
        {
            var products = await _context.Products
                .AsNoTracking()
                .OrderByDescending(p => p.Id)
                .Select(p => new { p.Id, p.Title })
                .Take(200)
                .ToListAsync();

            var coupons = await _context.Coupons
                .AsNoTracking()
                .OrderByDescending(c => c.Id)
                .Select(c => new { c.Id, c.Code })
                .Take(200)
                .ToListAsync();

            ViewBag.Products = new SelectList(products, "Id", "Title");
            ViewBag.Coupons = new SelectList(coupons, "Id", "Code");
        }

        private async Task ValidateOffer(OfferEditVm vm)
        {
            // Title
            if (string.IsNullOrWhiteSpace(vm.Title))
                ModelState.AddModelError(nameof(vm.Title), "عنوان پیشنهاد را وارد کنید.");

            if (vm.StartDate != null || vm.StartTime != null)
            {
                if (JalaliDate.TryUtc(vm.StartDate, vm.StartTime, out var start)) vm.StartsAt = start;
                else ModelState.AddModelError(nameof(vm.StartDate), "تاریخ و ساعت شروع معتبر وارد کنید.");
            }
            if (vm.EndDate != null)
            {
                if (JalaliDate.TryUtc(vm.EndDate, vm.EndTime, out var end)) vm.EndsAt = end;
                else ModelState.AddModelError(nameof(vm.EndDate), "تاریخ و ساعت پایان معتبر وارد کنید.");
            }
            // Times
            if (vm.EndsAt.HasValue && vm.EndsAt.Value <= vm.StartsAt)
                ModelState.AddModelError(nameof(vm.EndsAt), "پایان پیشنهاد باید بعد از شروع باشد.");

            // Kind rules
            if (vm.Kind == OfferKind.Product)
            {
                if (!vm.ProductId.HasValue)
                    ModelState.AddModelError(nameof(vm.ProductId), "محصول را انتخاب کنید.");

                if (vm.ProductPercentOff.HasValue && (vm.ProductPercentOff < 1 || vm.ProductPercentOff > 100))
                    ModelState.AddModelError(nameof(vm.ProductPercentOff), "درصد باید بین ۱ تا ۱۰۰ باشد.");

                if (vm.OfferPrice.HasValue && vm.OfferPrice <= 0)
                    ModelState.AddModelError(nameof(vm.OfferPrice), "قیمت پیشنهادی باید بیشتر از صفر باشد.");

                if (vm.ProductPercentOff.HasValue && vm.OfferPrice.HasValue)
                    ModelState.AddModelError(nameof(vm.OfferPrice), "فقط یکی از درصد یا قیمت پیشنهادی را تعیین کنید.");
            }
            else
            {
                if (!vm.CouponId.HasValue)
                    ModelState.AddModelError(nameof(vm.CouponId), "کد تخفیف را انتخاب کنید.");

                // optional: ensure coupon exists + active
                var couponExists = await _context.Coupons.AnyAsync(c => c.Id == vm.CouponId);
                if (!couponExists)
                    ModelState.AddModelError(nameof(vm.CouponId), "کد انتخاب‌شده پیدا نشد.");
            }
        }

        private async Task<string?> SaveOfferBannerAsync(IFormFile? file)
        {
            if (file == null || file.Length == 0) return null;

            // basic validation
            var allowed = new[] { ".jpg", ".jpeg", ".png", ".webp" };
            var ext = Path.GetExtension(file.FileName).ToLowerInvariant();

            if (!allowed.Contains(ext))
            {
                ModelState.AddModelError("BannerFile", "Only jpg, jpeg, png, webp are allowed.");
                return null;
            }

            const long maxBytes = 2 * 1024 * 1024; // 2MB
            if (file.Length > maxBytes)
            {
                ModelState.AddModelError("BannerFile", "Max file size is 2MB.");
                return null;
            }

            var folder = Path.Combine(_env.WebRootPath, "images", "offers");
            Directory.CreateDirectory(folder);

            var safeName = $"{Guid.NewGuid():N}{ext}";
            var fullPath = Path.Combine(folder, safeName);

            await using (var stream = new FileStream(fullPath, FileMode.Create))
            {
                await file.CopyToAsync(stream);
            }

            // return public url
            return $"/images/offers/{safeName}";
        }

    }
}

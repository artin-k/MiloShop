using MiloShop.Web.ViewModels.Admin;
using MiloShop.Infrastructure.Persistence;
using MiloShop.Domain.Entities;
using MiloShop.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MiloShop.Web.Controllers
{
    [Route("Admin/Products/[action]/{id?}")]
    [Authorize(Roles = "Admin")]
    [AutoValidateAntiforgeryToken]
    public class AdminProductsController : Controller
    {
        private readonly MiloDbContext _context;
        private readonly IProductImageStorage _imageStorage;

        public AdminProductsController(MiloDbContext context, IProductImageStorage imageStorage)
        {
            _context = context;
            _imageStorage = imageStorage;
        }

        [HttpGet("/Admin/Products", Name = "AdminProductsIndex")]
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            ViewData["Title"] = "محصولات";

            var products = await _context.Products
                .Include(p => p.Category)
                .AsNoTracking()
                .OrderByDescending(p => p.Id)
                .ToListAsync();

            return View(products);
        }

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            ViewData["Title"] = "افزودن محصول";
            ViewBag.Categories = await _context.Categories.AsNoTracking().OrderByDescending(c => c.Id).ToListAsync();
            return View(new ProductUpsertVm());
        }

        [HttpPost]
        [RequestSizeLimit(52_000_000)] // One main image and up to four 5 MB detail photos.
        public async Task<IActionResult> Create(ProductUpsertVm vm)
        {
            ViewBag.Categories = await _context.Categories.AsNoTracking().OrderByDescending(c => c.Id).ToListAsync();

            if (vm.ImageFile == null)
                ModelState.AddModelError(nameof(vm.ImageFile), "تصویر محصول الزامی است.");

            if (!ValidateGallery([], vm))
            {
                ViewData["Title"] = "افزودن محصول";
                return View(vm);
            }

            var product = new Product
            {
                Title = vm.Title,
                ShortDescription = vm.ShortDescription,
                Description = vm.Description,
                CategoryId = vm.CategoryId,
                Price = vm.Price,
                SalePrice = vm.SalePrice,
                StockQuantity = vm.StockQuantity,
                Brand = vm.Brand,
                Material = vm.Material,
                IsActive = vm.IsActive,
                HomepagePlacement = vm.HomepagePlacement,
                IsSpecialOffer = vm.IsSpecialOffer,

                Slug = Slugify(vm.Title),
                Sku = $"SKU-{Guid.NewGuid().ToString("N")[..8].ToUpper()}",
                CreatedAt = DateTime.UtcNow
            };

            _context.Products.Add(product);
            await SaveImagesAsync(product, vm);

            return RedirectToAction(nameof(Index));
        }


        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var p = await _context.Products.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
            if (p == null) return NotFound();

            ViewData["Title"] = "ویرایش محصول";
            ViewBag.Categories = await _context.Categories.AsNoTracking()
                .OrderByDescending(c => c.Id).ToListAsync();

            var vm = new ProductUpsertVm
            {
                Id = p.Id,
                Title = p.Title,
                ShortDescription = p.ShortDescription,
                Description = p.Description,
                CategoryId = p.CategoryId,
                Price = p.Price,
                SalePrice = p.SalePrice,
                StockQuantity = p.StockQuantity,
                Brand = p.Brand,
                Material = p.Material,
                IsActive = p.IsActive,
                HomepagePlacement = p.HomepagePlacement,
                IsSpecialOffer = p.IsSpecialOffer,
                ExistingGallery = p.GalleryImages,
                ImageUrl = p.ImageUrl
            };

            return View(vm);
        }


        [HttpPost]
        [RequestSizeLimit(52_000_000)] // One main image and up to four 5 MB detail photos.
        public async Task<IActionResult> Edit(int id, ProductUpsertVm vm)
        {
            if (id != vm.Id) return BadRequest();

            var existing = await _context.Products.FirstOrDefaultAsync(x => x.Id == id);
            if (existing == null) return NotFound();

            ViewBag.Categories = await _context.Categories.AsNoTracking()
                .OrderByDescending(c => c.Id).ToListAsync();

            vm.ImageUrl = existing.ImageUrl;
            vm.ExistingGallery = existing.GalleryImages;
            if (!ValidateGallery(existing.GalleryImages, vm))
            {
                ViewData["Title"] = "ویرایش محصول";
                return View(vm);
            }

            existing.HomepagePlacement = vm.HomepagePlacement;
            existing.Title = vm.Title;
            existing.ShortDescription = vm.ShortDescription;
            existing.Description = vm.Description;
            existing.CategoryId = vm.CategoryId;
            existing.Price = vm.Price;
            existing.SalePrice = vm.SalePrice;
            existing.StockQuantity = vm.StockQuantity;
            existing.Brand = vm.Brand;
            existing.Material = vm.Material;
            existing.IsActive = vm.IsActive;
            existing.IsSpecialOffer = vm.IsSpecialOffer;

            existing.UpdatedAt = DateTime.UtcNow;
            try
            {
                await SaveImagesAsync(existing, vm);
            }
            catch (DbUpdateConcurrencyException)
            {
                ModelState.AddModelError("", "تصاویر این محصول تغییر کرده‌اند. صفحه را دوباره باز کنید.");
                return View(vm);
            }
            return RedirectToAction(nameof(Index));
        }


        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            var existing = await _context.Products.FindAsync(id);
            if (existing == null) return NotFound();

            _context.Products.Remove(existing);
            await _context.SaveChangesAsync();

            _imageStorage.DeleteIfExists(existing.ImageUrl);
            foreach (var image in existing.GalleryImages) _imageStorage.DeleteIfExists(image);
            return RedirectToAction(nameof(Index));
        }

        private bool ValidateGallery(IEnumerable<string> gallery, ProductUpsertVm vm)
        {
            if (gallery.Except(vm.RemoveImages).Count() + vm.GalleryFiles.Count > 4)
                ModelState.AddModelError(nameof(vm.GalleryFiles), "حداکثر چهار عکس تکمیلی انتخاب کنید.");
            return ModelState.IsValid;
        }

        private async Task SaveImagesAsync(Product product, ProductUpsertVm vm)
        {
            var removed = product.GalleryImages.Intersect(vm.RemoveImages).ToList();
            var uploaded = new List<string>();
            async Task<string> Upload(IFormFile file)
            {
                await using var stream = file.OpenReadStream();
                var path = await _imageStorage.SaveAsync(stream, Path.GetExtension(file.FileName), HttpContext.RequestAborted);
                uploaded.Add(path);
                return path;
            }

            try
            {
                if (vm.ImageFile is not null)
                {
                    if (product.ImageUrl.Length > 0) removed.Add(product.ImageUrl);
                    product.ImageUrl = await Upload(vm.ImageFile);
                    product.MainImagePath = product.ImageUrl;
                }
                var gallery = product.GalleryImages.Except(removed).ToList();
                foreach (var file in vm.GalleryFiles) gallery.Add(await Upload(file));
                product.GalleryImages = gallery;
                await _context.SaveChangesAsync();
            }
            catch
            {
                foreach (var path in uploaded) _imageStorage.DeleteIfExists(path);
                throw;
            }
            foreach (var path in removed) _imageStorage.DeleteIfExists(path);
        }

        private static string Slugify(string input)
        {
            if (string.IsNullOrWhiteSpace(input)) return Guid.NewGuid().ToString("N");
            input = input.Trim().ToLowerInvariant();
            input = System.Text.RegularExpressions.Regex.Replace(input, @"\s+", "-");
            input = System.Text.RegularExpressions.Regex.Replace(input, @"[^a-z0-9\-]+", "");
            input = System.Text.RegularExpressions.Regex.Replace(input, @"-+", "-").Trim('-');
            return string.IsNullOrWhiteSpace(input) ? Guid.NewGuid().ToString("N") : input;
        }
    }
}

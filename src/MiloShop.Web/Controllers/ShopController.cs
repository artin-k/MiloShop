using MiloShop.Infrastructure.Persistence;
using MiloShop.Domain.Entities;
using MiloShop.Web.ViewModels.Shop;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiloShop.Application.Catalog;

namespace MiloShop.Web.Controllers
{

    [Route("Shop")]
    public class ShopController : Controller
    {
        private readonly MiloDbContext _context;
        private readonly ICatalogQueries _catalog;
        public ShopController(MiloDbContext context, ICatalogQueries catalog)
        {
            _context = context;
            _catalog = catalog;
        }

        [HttpGet("", Name = "ShopIndex")]
        public async Task<IActionResult> Index(
            string? q,
            string? sort,
            decimal? minPrice,
            decimal? maxPrice,
            int? categoryId, string? brand = null, string? material = null, int page = 1,
            string? theme = null, string? selection = null)
        {
            q = string.IsNullOrWhiteSpace(q) ? null : q.Trim();
            var invalidPrice = ModelState[nameof(minPrice)]?.Errors.Count > 0 ||
                ModelState[nameof(maxPrice)]?.Errors.Count > 0 || minPrice < 0 || maxPrice < 0;
            var priceError = invalidPrice ? "قیمت را به تومان و با عدد نامنفی وارد کنید."
                : minPrice > maxPrice ? "سقف قیمت باید بیشتر از حداقل قیمت یا برابر با آن باشد." : null;

            var shoppingTheme = ShoppingTheme.Find(theme);
            ShelfSelection? shelfSelection = selection switch
            {
                "picks" => ShelfSelection.Picks,
                "bestsellers" => ShelfSelection.Bestsellers,
                _ => null
            };
            sort = sort is "cheap" or "expensive" or "new" ? sort
                : shelfSelection == ShelfSelection.Bestsellers ? "popular" : "new";
            var result = await _catalog.GetCatalogAsync(new CatalogFilter(q, sort, minPrice, maxPrice,
                categoryId, brand, material, page, shoppingTheme?.Key, shelfSelection));
            var model = new ShopViewModel
            {
                PriceError = priceError,
                Products = result.Products,
                Ratings = result.Ratings,
                Categories = result.Categories,
                Brands = result.Brands, Materials = result.Materials,
                SelectedBrand = brand, SelectedMaterial = material,
                TotalCount = result.TotalCount, Page = result.Page, PageSize = result.PageSize,
                Query = q,
                Sort = sort,
                MinPrice = minPrice,
                MaxPrice = maxPrice,
                CategoryId = categoryId,
                Theme = shoppingTheme,
                Selection = shelfSelection
            };

            return View(model);
        }


        [HttpGet("Search")]
        public async Task<IActionResult> Search(string term)
        {
            if (string.IsNullOrWhiteSpace(term))
                return Json(new List<object>());

            var products = await _catalog.SearchAsync(term);
            return Json(products.Select(p => new { p.Id, p.Title, p.ImageUrl }));
        }

        [HttpGet("GetProduct/{id}")]
        public async Task<IActionResult> GetProduct(int id)
        {
            var product = await _catalog.GetProductAsync(id);

            if (product == null) return NotFound();

            var result = new
            {
                id = product.Id,
                title = product.Title ?? "",
                description = product.Description ?? "",
                imageUrl = string.IsNullOrEmpty(product.ImageUrl) ? Url.Content("~/images/1.webp") : product.ImageUrl,
                price = product.SalePrice ?? product.Price,
                isActive = product.IsActive,
                brand = product.Brand ?? "",
                material = product.Material ?? "",
                CategoryName = product.Category?.Name ?? "",
                Opinions = (object?)(product.Reviews?
                    .Select(r => new
                    {
                        r.UserName,
                        r.Rating,
                        r.Comment,
                        r.CreatedAt
                    })
                    .ToList()
                    .Cast<object>()
                    .ToList()) ?? new List<object>()
            };

            return Json(result);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddOpinion([FromForm] int ProductId, [FromForm] int Rating, [FromForm] string Comment)
        {
            var product = await _context.Products.FindAsync(ProductId);
            if (product == null) return Json(new { success = false, message = "Product not found." });

            var review = new Review
            {
                ProductId = ProductId,
                UserName = "Guest", // replace with current user if auth exists
                Rating = Rating,
                Comment = Comment,
                CreatedAt = DateTime.UtcNow
            };

            _context.Reviews.Add(review);
            await _context.SaveChangesAsync();

            return Json(new { success = true, productId = ProductId });
        }

    }

}


using Microsoft.EntityFrameworkCore;
using MiloShop.Application.Catalog;
using MiloShop.Domain.Entities;
using MiloShop.Infrastructure.Persistence;

namespace MiloShop.Infrastructure.Services;

public class CatalogQueries(MiloDbContext db) : ICatalogQueries
{
    public Task<List<ProductTestimonial>> GetTestimonialsAsync() => db.Reviews.AsNoTracking()
        .Where(r => r.HomepagePlacement != HomepagePlacement.Hidden && r.Product.IsActive && r.Comment.Trim() != "" && r.Rating >= 1 && r.Rating <= 5)
        .OrderByDescending(r => r.HomepagePlacement == HomepagePlacement.Featured)
        .ThenByDescending(r => r.CreatedAt).ThenByDescending(r => r.Id)
        .Take(6)
        .Select(r => new ProductTestimonial(r.Comment, r.UserName, r.Rating, r.ProductId,
            r.Product.Title, r.Product.Slug, r.Product.ImageUrl, r.Product.Category!.Name, r.Product.Category.Icon))
        .ToListAsync();

    private IQueryable<Product> PhotographedProducts => db.Products.AsNoTracking()
        .Where(p => p.IsActive && p.StockQuantity > 0 && p.HomepagePlacement != HomepagePlacement.Hidden
            && p.ImageUrl.Trim() != "");

    private static IQueryable<GalleryPhoto> SelectPhotos(IQueryable<Product> products) =>
        products.Select(p => new GalleryPhoto(p.Id, p.Slug, p.Title, p.ShortDescription, p.ImageUrl));

    public Task<List<GalleryPhoto>> GetGalleryOptionsAsync() =>
        SelectPhotos(PhotographedProducts.OrderBy(p => p.Title).ThenBy(p => p.Id)).ToListAsync();

    public async Task<List<GalleryPhoto>> GetGalleryPhotosAsync(ProductGallery gallery)
    {
        if (gallery.Mode == GalleryMode.Hidden) return [];
        if (gallery.Mode == GalleryMode.Curated)
        {
            var ids = gallery.ProductIds;
            if (ids.Length == 0) return [];
            var photos = await SelectPhotos(PhotographedProducts.Where(p => ids.Contains(p.Id))).ToDictionaryAsync(p => p.Id);
            return ids.Where(photos.ContainsKey).Select(id => photos[id]).ToList();
        }

        return await SelectPhotos(PhotographedProducts
            .OrderByDescending(p => p.HomepagePlacement == HomepagePlacement.Featured)
            .ThenByDescending(p => p.CreatedAt).ThenByDescending(p => p.Id)
            .Take(ProductGallery.Capacity)).ToListAsync();
    }

    public async Task<HomePage> GetHomeAsync()
    {
        var products = await db.Products.AsNoTracking()
            .Include(p => p.Category)
            .Where(p => p.IsActive && p.StockQuantity > 0)
            .Where(p => p.HomepagePlacement != HomepagePlacement.Hidden)
            .OrderByDescending(p => p.HomepagePlacement == HomepagePlacement.Featured)
            .ThenByDescending(p => p.CreatedAt).ThenByDescending(p => p.Id).Take(8).ToListAsync();
        var categoryRows = await db.Categories.AsNoTracking()
            .OrderBy(c => c.Name).ThenBy(c => c.Id)
            .Select(c => new
            {
                Category = c,
                AvailableProductCount = c.Products.Count(p => p.IsActive && p.StockQuantity > 0)
            }).ToListAsync();
        var now = DateTime.UtcNow;
        var coupon = await db.AvailableCoupons(now).AsNoTracking()
            .OrderByDescending(c => db.Offers.Where(o => o.Kind == OfferKind.Coupon && o.CouponId == c.Id
                && o.IsActive && o.StartsAt <= now && o.EndsAt > now).Max(o => (int?)o.Id))
            .ThenByDescending(c => db.Offers.Any(o => o.Kind == OfferKind.Coupon && o.CouponId == c.Id))
            .ThenByDescending(c => c.CreatedAt).ThenByDescending(c => c.Id).FirstOrDefaultAsync();
        var windows = coupon is null ? [] : await db.Offers.AsNoTracking()
            .Where(o => o.CouponId == coupon.Id && o.Kind == OfferKind.Coupon && o.IsActive
                && (o.EndsAt == null || o.EndsAt > now))
            .OrderBy(o => o.StartsAt).ToListAsync();
        var campaign = windows.Where(o => o.StartsAt <= now)
            .OrderByDescending(o => o.CreatedAt).ThenByDescending(o => o.Id).FirstOrDefault();
        var offer = await db.Offers.AsNoTracking().Include(o => o.Product).Include(o => o.Coupon)
            .Where(o => o.IsActive && o.StartsAt <= now && (!o.EndsAt.HasValue || o.EndsAt > now))
            .OrderByDescending(o => o.CreatedAt).FirstOrDefaultAsync();
        return new HomePage(products, categoryRows.Select(row => row.Category).ToList(), offer, coupon)
        {
            CouponEndsAt = coupon is null ? null : CouponAvailability.GetDeadline(coupon, windows, now),
            CouponTitle = campaign?.Title,
            Collections = categoryRows.Select(row => new CategoryCollection(row.Category.Id,
                row.Category.Name, row.Category.Description, row.AvailableProductCount, row.Category.Icon, row.Category.ImageUrl)).ToList()
        };
    }

    public async Task<CatalogPage> GetCatalogAsync(CatalogFilter filter)
    {
        var query = db.Products.AsNoTracking().Include(p => p.Category)
            .Where(p => p.IsActive && p.StockQuantity > 0);
        if (!string.IsNullOrWhiteSpace(filter.Query))
            query = query.Where(p => p.Title.Contains(filter.Query) || p.Description.Contains(filter.Query)
                || (p.ShortDescription != null && p.ShortDescription.Contains(filter.Query)));
        if (filter.CategoryId.HasValue) query = query.Where(p => p.CategoryId == filter.CategoryId);
        if (filter.MinPrice.HasValue) query = query.Where(p => (p.SalePrice ?? p.Price) >= filter.MinPrice);
        if (filter.MaxPrice.HasValue) query = query.Where(p => (p.SalePrice ?? p.Price) <= filter.MaxPrice);
        if (!string.IsNullOrWhiteSpace(filter.Brand)) query = query.Where(p => p.Brand == filter.Brand);
        if (!string.IsNullOrWhiteSpace(filter.Material)) query = query.Where(p => p.Material == filter.Material);
        var total = await query.CountAsync();
        const int pageSize = 24;
        var page = Math.Clamp(filter.Page, 1, Math.Max(1, (int)Math.Ceiling(total / (double)pageSize)));
        query = filter.Sort switch
        {
            "cheap" => query.OrderBy(p => p.SalePrice ?? p.Price).ThenBy(p => p.Id),
            "expensive" => query.OrderByDescending(p => p.SalePrice ?? p.Price).ThenBy(p => p.Id),
            _ => query.OrderByDescending(p => p.CreatedAt).ThenByDescending(p => p.Id)
        };
        var available = db.Products.AsNoTracking().Where(p => p.IsActive && p.StockQuantity > 0);
        return new CatalogPage(await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(),
            await db.Categories.AsNoTracking().OrderBy(c => c.Name).ToListAsync())
        {
            TotalCount = total, Page = page, PageSize = pageSize,
            Brands = await available.Where(p => p.Brand != null && p.Brand != "").Select(p => p.Brand!).Distinct().OrderBy(b => b).ToListAsync(),
            Materials = await available.Where(p => p.Material != null && p.Material != "").Select(p => p.Material!).Distinct().OrderBy(m => m).ToListAsync()
        };
    }

    public Task<Product?> GetProductAsync(int id) => db.Products.AsNoTracking()
        .Include(p => p.Category).Include(p => p.Reviews).FirstOrDefaultAsync(p => p.Id == id && p.IsActive);

    public Task<List<Product>> SearchAsync(string term) => db.Products.AsNoTracking()
        .Where(p => p.IsActive && p.StockQuantity > 0 && (p.Title.Contains(term)
            || p.Description.Contains(term) || (p.ShortDescription != null && p.ShortDescription.Contains(term))))
        .OrderBy(p => p.Title).Take(5).ToListAsync();
}

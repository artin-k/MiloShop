using System.Linq.Expressions;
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

    public Task<List<GalleryPhoto>> GetGalleryOptionsAsync() =>
        HomepageProducts.OrderBy(p => p.Title).ThenBy(p => p.Id)
            .Select(p => new GalleryPhoto(p.Id, p.Slug, p.Title, p.ImageUrl)).ToListAsync();

    private IQueryable<Product> AvailableProducts => db.Products.AsNoTracking()
        .Where(p => p.IsActive && p.StockQuantity > 0);

    private IQueryable<Product> HomepageProducts => AvailableProducts
        .Where(p => p.HomepagePlacement != HomepagePlacement.Hidden);

    private static IQueryable<Product> ApplyTheme(IQueryable<Product> products, ShoppingTheme theme)
    {
        Expression<Func<Product, bool>> matches = p => false;
        var product = matches.Parameters[0];
        foreach (var term in theme.Terms)
        {
            Expression<Func<Product, bool>> containsTerm = p => p.Title.Contains(term) ||
                (p.Category != null && p.Category.Name.Contains(term));
            matches = Expression.Lambda<Func<Product, bool>>(
                Expression.OrElse(matches.Body, Expression.Invoke(containsTerm, product)), product);
        }
        return products.Where(matches);
    }

    public async Task<List<ShoppingTheme>> GetShoppingThemesAsync(ProductGallery gallery)
    {
        if (gallery.Mode == GalleryMode.Hidden) return [];

        var themes = new List<(ShoppingTheme Theme, int FeaturedRank, string Preview)>();
        foreach (var theme in ShoppingTheme.All)
        {
            var products = ApplyTheme(HomepageProducts, theme);
            var rank = 0;
            if (gallery.Mode == GalleryMode.Curated)
            {
                var picks = await products.Where(p => gallery.ProductIds.Contains(p.Id))
                    .Select(p => p.Id).ToListAsync();
                rank = Array.FindIndex(gallery.ProductIds, picks.Contains);
                if (rank == -1) continue;
            }

            // Require enough stock to make a theme useful. Suppress themes
            // that would send shoppers to the same set of products.
            var ids = await products.OrderBy(p => p.Id).Select(p => p.Id).Take(25).ToListAsync();
            if (ids.Count >= 2)
                themes.Add((theme, rank, string.Join(",", ids)));
        }
        return themes.OrderBy(theme => theme.FeaturedRank).DistinctBy(theme => theme.Preview)
            .Select(theme => theme.Theme).ToList();
    }

    private IQueryable<Product> SearchProducts(IQueryable<Product> products, string term) =>
        products.Where(p => p.Sku == term || p.Title.Contains(term) || p.Description.Contains(term)
            || (p.ShortDescription != null && p.ShortDescription.Contains(term))
            || db.Categories.Any(category => category.Id == p.CategoryId && category.Name.Contains(term)));

    private IQueryable<Product> RankBestsellers(IQueryable<Product> products)
    {
        var now = DateTime.UtcNow;
        var since = now.AddDays(-90);
        var sales = db.OrderItems
            .Where(item => item.Quantity > 0 && item.Order!.Status == Order.DeliveredStatus
                && item.Order.OrderedAt >= since && item.Order.OrderedAt <= now)
            .GroupBy(item => item.ProductId)
            .Select(group => new { Id = group.Key, Units = group.Sum(item => (long)item.Quantity) });
        return from product in products
               join sale in sales on product.Id equals sale.Id
               orderby sale.Units descending, product.Id
               select product;
    }

    public async Task<List<ShelfSection>> GetShelfSectionsAsync()
    {
        var products = HomepageProducts.Include(p => p.Category);
        var arrivals = await products.OrderByDescending(p => p.CreatedAt).ThenByDescending(p => p.Id).Take(4).ToListAsync();
        if (arrivals.Count == 0) return [];

        var sections = new List<ShelfSection> { new(ShelfSelection.New, arrivals) };
        var picks = await products.Where(p => p.HomepagePlacement == HomepagePlacement.Featured)
            .OrderByDescending(p => p.CreatedAt).ThenByDescending(p => p.Id).Take(4).ToListAsync();
        AddSection(ShelfSelection.Picks, picks);

        var budget = await products.OrderBy(p => p.SalePrice ?? p.Price).ThenBy(p => p.Id).Take(4).ToListAsync();
        AddSection(ShelfSelection.Budget, budget);

        var bestsellers = await RankBestsellers(products).Take(4).ToListAsync();
        AddSection(ShelfSelection.Bestsellers, bestsellers);
        var ratings = await GetRatingsAsync(sections.SelectMany(section => section.Products));
        return sections.Select(section => section with { Ratings = ratings }).ToList();

        void AddSection(ShelfSelection selection, List<Product> candidates)
        {
            if (candidates.Count >= 2 && sections.All(section =>
                !section.Products.Select(p => p.Id).ToHashSet().SetEquals(candidates.Select(p => p.Id))))
                sections.Add(new ShelfSection(selection, candidates));
        }
    }

    public async Task<HomePage> GetHomeAsync(bool includeStudioProducts = true)
    {
        var products = includeStudioProducts ? await HomepageProducts.Include(p => p.Category)
            .OrderByDescending(p => p.HomepagePlacement == HomepagePlacement.Featured)
            .ThenByDescending(p => p.CreatedAt).ThenByDescending(p => p.Id).Take(8).ToListAsync() : [];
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
        var query = AvailableProducts.Include(p => p.Category).AsQueryable();
        if (ShoppingTheme.Find(filter.Theme) is { } theme) query = ApplyTheme(query, theme);
        query = filter.Selection switch
        {
            ShelfSelection.Picks => query.Where(p => p.HomepagePlacement == HomepagePlacement.Featured),
            ShelfSelection.Bestsellers => RankBestsellers(query),
            _ => query
        };
        if (!string.IsNullOrWhiteSpace(filter.Query))
            query = SearchProducts(query, filter.Query);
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
            _ when filter.Selection == ShelfSelection.Bestsellers && filter.Sort != "new" => query,
            _ => query.OrderByDescending(p => p.CreatedAt).ThenByDescending(p => p.Id)
        };
        var available = AvailableProducts;
        var pageProducts = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
        return new CatalogPage(pageProducts,
            await db.Categories.AsNoTracking().OrderBy(c => c.Name).ToListAsync())
        {
            Ratings = await GetRatingsAsync(pageProducts),
            TotalCount = total, Page = page, PageSize = pageSize,
            Brands = await available.Where(p => p.Brand != null && p.Brand != "").Select(p => p.Brand!).Distinct().OrderBy(b => b).ToListAsync(),
            Materials = await available.Where(p => p.Material != null && p.Material != "").Select(p => p.Material!).Distinct().OrderBy(m => m).ToListAsync()
        };
    }

    private async Task<Dictionary<int, ProductRating>> GetRatingsAsync(IEnumerable<Product> products)
    {
        var ids = products.Select(p => p.Id).Distinct().ToArray();
        if (ids.Length == 0) return [];
        return await db.Reviews.Where(r => ids.Contains(r.ProductId) && r.Rating >= 1 && r.Rating <= 5)
            .GroupBy(r => r.ProductId)
            .Select(g => new { Id = g.Key, Count = g.Count(), Average = g.Average(r => (double)r.Rating) })
            .ToDictionaryAsync(r => r.Id, r => new ProductRating(r.Count, r.Average));
    }

    public Task<Product?> GetProductAsync(int id) => db.Products.AsNoTracking()
        .Include(p => p.Category).Include(p => p.Reviews).FirstOrDefaultAsync(p => p.Id == id && p.IsActive);

    public Task<List<Product>> SearchAsync(string term) => SearchProducts(AvailableProducts, term)
        .OrderBy(p => p.Title).ThenBy(p => p.Id).Take(5).ToListAsync();
}

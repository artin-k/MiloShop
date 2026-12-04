using MiloShop.Domain.Entities;

namespace MiloShop.Application.Catalog;

public record CatalogFilter(string? Query = null, string? Sort = null,
    decimal? MinPrice = null, decimal? MaxPrice = null, int? CategoryId = null,
    string? Brand = null, string? Material = null, int Page = 1,
    string? Theme = null, ShelfSelection? Selection = null);

public record ProductRating(int Count, double Average);

public record CatalogPage(List<Product> Products, List<Category> Categories)
{
    public IReadOnlyDictionary<int, ProductRating> Ratings { get; init; } = new Dictionary<int, ProductRating>();
    public List<string> Brands { get; init; } = [];
    public List<string> Materials { get; init; } = [];
    public int TotalCount { get; init; }
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 24;
}
public record CategoryCollection(int Id, string Name, string Description, int AvailableProductCount, string? Icon = null, string? ImageUrl = null);

public record ProductTestimonial(string Comment, string UserName, int Rating, int ProductId,
    string ProductTitle, string Slug, string ImageUrl, string? CategoryName, string? CategoryIcon = null);

public record HomePage(List<Product> Products, List<Category> Categories, Offer? Offer, Coupon? Coupon)
{
    public DateTime? CouponEndsAt { get; init; }
    public string? CouponTitle { get; init; }
    public List<CategoryCollection> Collections { get; init; } = [];
}

/// <summary>Read operations used by the storefront. Persistence belongs in Infrastructure.</summary>
public interface ICatalogQueries
{
    Task<List<ProductTestimonial>> GetTestimonialsAsync();
    Task<HomePage> GetHomeAsync(bool includeStudioProducts = true);
    Task<List<ShoppingTheme>> GetShoppingThemesAsync(ProductGallery gallery);
    Task<List<ShelfSection>> GetShelfSectionsAsync();
    Task<List<GalleryPhoto>> GetGalleryOptionsAsync();
    Task<CatalogPage> GetCatalogAsync(CatalogFilter filter);
    Task<Product?> GetProductAsync(int id);
    Task<List<Product>> SearchAsync(string term);
}

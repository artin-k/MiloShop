using System.Globalization;
using MiloShop.Domain.Entities;
using MiloShop.Application.Catalog;

namespace MiloShop.Web.ViewModels.Shop;

public class ShopViewModel
{
    public List<Product> Products { get; set; } = [];
    public List<Category> Categories { get; set; } = [];
    public List<string> Brands { get; set; } = [];
    public List<string> Materials { get; set; } = [];
    public string? Query { get; set; }
    public string Sort { get; set; } = "new";
    public decimal? MinPrice { get; set; }
    public decimal? MaxPrice { get; set; }
    public int? CategoryId { get; set; }
    public string? SelectedBrand { get; set; }
    public string? SelectedMaterial { get; set; }
    public ShoppingTheme? Theme { get; set; }
    public ShelfSelection? Selection { get; set; }
    public string? SelectionKey => Selection?.ToString().ToLowerInvariant();
    public IReadOnlyDictionary<int, ProductRating> Ratings { get; init; } = new Dictionary<int, ProductRating>();
    public string? SelectionTitle => Selection is { } selection ? ShelfSection.TitleFor(selection) : null;
    public string? PriceError { get; set; }
    public int TotalCount { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 24;
    public int PageCount => (int)Math.Ceiling(TotalCount / (double)PageSize);

    public Dictionary<string, string> FilterRoute(string? without = null, int page = 1)
    {
        var route = new Dictionary<string, string>();
        Add("q", Query);
        Add("theme", Theme?.Key);
        Add("selection", SelectionKey);
        var defaultSort = Selection == ShelfSelection.Bestsellers ? "popular" : "new";
        Add("sort", Sort == defaultSort || (Sort == "new" && without == "selection") ? null : Sort);
        Add("categoryId", CategoryId?.ToString(CultureInfo.InvariantCulture));
        Add("brand", SelectedBrand);
        Add("material", SelectedMaterial);
        Add("minPrice", MinPrice?.ToString(CultureInfo.InvariantCulture));
        Add("maxPrice", MaxPrice?.ToString(CultureInfo.InvariantCulture));
        if (page > 1) Add("page", page.ToString(CultureInfo.InvariantCulture));
        return route;

        void Add(string key, string? value)
        {
            if (key != without && !string.IsNullOrEmpty(value))
                route.Add(key, value);
        }
    }

    public Dictionary<string, string> CategoryRoute(int? categoryId)
    {
        var route = FilterRoute(without: "categoryId");
        if (categoryId.HasValue)
            route.Add("categoryId", categoryId.Value.ToString(CultureInfo.InvariantCulture));
        return route;
    }
}

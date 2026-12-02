using MiloShop.Application.Common.Interfaces;

namespace MiloShop.Application.Catalog;

public record GalleryPhoto(int Id, string Slug, string Title, string? Caption, string ImageUrl);

public enum GalleryMode { Automatic, Curated, Hidden }

public record ProductGallery(GalleryMode Mode, int[] ProductIds)
{
    public const int Capacity = 6;
    private const string ModeKey = "Home.GalleryMode";
    private const string ProductsKey = "Home.GalleryProducts";

    public static async Task<ProductGallery> LoadAsync(ISiteSettingsService settings)
    {
        var values = await settings.GetManyAsync(ModeKey, ProductsKey);
        var mode = Enum.TryParse<GalleryMode>(values[ModeKey], out var saved) && Enum.IsDefined(saved)
            ? saved : GalleryMode.Automatic;
        var ids = (values[ProductsKey] ?? "").Split(',')
            .Select(value => int.TryParse(value, out var id) ? id : 0)
            .Where(id => id > 0).Distinct().Take(Capacity).ToArray();
        return new(mode, ids);
    }

    public Task SaveAsync(ISiteSettingsService settings) => settings.SetManyAsync(new()
    {
        [ModeKey] = Mode.ToString(),
        [ProductsKey] = string.Join(",", ProductIds)
    });
}

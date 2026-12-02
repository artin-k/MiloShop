using FluentAssertions;
using MiloShop.Application.Catalog;
using MiloShop.Domain.Entities;
using MiloShop.Infrastructure.Services;
using MiloShop.Tests.Common;

namespace MiloShop.Tests.Services;

public class ProductGalleryTests
{
    [Fact]
    public async Task AutomaticGallerySelectsFeaturedThenRecentAndOnlyUsesDisplayablePhotos()
    {
        await using var db = TestDbContextFactory.Create();
        var category = new Category { Name = "Pens" };
        var products = Enumerable.Range(1, 12).Select(i => new Product
        {
            Category = category, Title = $"Pen {i}", Sku = $"P{i}", Slug = $"pen-{i}",
            ImageUrl = i == 12 ? " " : $"/photos/{i}.webp",
            IsActive = i != 11, StockQuantity = i == 10 ? 0 : 1,
            HomepagePlacement = i switch { 1 => HomepagePlacement.Featured, 9 => HomepagePlacement.Hidden, _ => HomepagePlacement.Automatic },
            CreatedAt = DateTime.UnixEpoch.AddDays(i)
        }).ToArray();
        db.Products.AddRange(products);
        await db.SaveChangesAsync();

        var gallery = await ProductGallery.LoadAsync(new SiteSettingsService(db));
        var catalog = new CatalogQueries(db);
        var photos = await catalog.GetGalleryPhotosAsync(gallery);
        photos.Select(p => p.Slug).Should().Equal("pen-1", "pen-8", "pen-7", "pen-6", "pen-5", "pen-4");
        (await catalog.GetGalleryOptionsAsync()).Should().HaveCount(8);
    }

    [Fact]
    public async Task CuratedGalleryKeepsAdminOrderAcrossModeChangesAndSkipsMissingProducts()
    {
        await using var db = TestDbContextFactory.Create();
        var category = new Category { Name = "Paper" };
        var a = new Product { Category = category, Sku = "a", Slug = "a", Title = "A", StockQuantity = 1, ImageUrl = "/a.webp" };
        var b = new Product { Category = category, Sku = "b", Slug = "b", Title = "B", StockQuantity = 1, ImageUrl = "/b.webp" };
        db.Products.AddRange(a, b);
        await db.SaveChangesAsync();
        var settings = new SiteSettingsService(db);
        var catalog = new CatalogQueries(db);
        await new ProductGallery(GalleryMode.Hidden, [b.Id, 999, a.Id]).SaveAsync(settings);
        var hidden = await ProductGallery.LoadAsync(settings);
        (await catalog.GetGalleryPhotosAsync(hidden)).Should().BeEmpty();

        await (hidden with { Mode = GalleryMode.Curated }).SaveAsync(settings);
        var manual = await ProductGallery.LoadAsync(settings);
        (await catalog.GetGalleryPhotosAsync(manual)).Select(p => p.Id).Should().Equal(b.Id, a.Id);

        b.StockQuantity = 0;
        a.ImageUrl = "/new.webp";
        await db.SaveChangesAsync();
        (await catalog.GetGalleryPhotosAsync(manual)).Should().ContainSingle().Which.ImageUrl.Should().Be("/new.webp");
    }
}

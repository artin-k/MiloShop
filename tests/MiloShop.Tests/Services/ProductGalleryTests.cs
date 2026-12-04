using FluentAssertions;
using MiloShop.Application.Catalog;
using MiloShop.Domain.Entities;
using MiloShop.Infrastructure.Services;
using MiloShop.Tests.Common;

namespace MiloShop.Tests.Services;

public class ProductGalleryTests
{
    [Fact]
    public async Task GalleryAndShopUseTheSameThemesWithoutRepeatingIdenticalSelections()
    {
        await using var db = TestDbContextFactory.Create();
        var study = new Category { Name = "دفتر" };
        var gifts = new Category { Name = "هدیه" };
        db.Products.AddRange(
            Product("دفتر طراحی اول", study),
            Product("دفتر طراحی دوم", study),
            Product("بسته هدیه اول", gifts),
            Product("بسته هدیه دوم", gifts),
            Product("فیگور کمیاب", new Category { Name = "متفرقه" }),
            Product("فیگور ناموجود", new Category { Name = "کلکسیون" }, stock: 0));
        await db.SaveChangesAsync();

        var catalog = new CatalogQueries(db);
        var gallery = await ProductGallery.LoadAsync(new SiteSettingsService(db));
        var themes = await catalog.GetShoppingThemesAsync(gallery);
        themes.Select(theme => theme.Key).Should().Equal("study", "gifts");

        var result = await catalog.GetCatalogAsync(new CatalogFilter(Theme: "gifts"));
        result.TotalCount.Should().Be(2);
        result.Products.Should().OnlyContain(p => p.CategoryId == gifts.Id);
        (await catalog.GetCatalogAsync(new CatalogFilter(Theme: "gifts", Query: "اول"))).Products
            .Should().ContainSingle().Which.Title.Should().Be("بسته هدیه اول");
    }

    [Fact]
    public async Task CuratedGalleryRespectsTheSavedOrderAndOmitsUnavailableThemes()
    {
        await using var db = TestDbContextFactory.Create();
        var study = new Category { Name = "دفتر" };
        var gifts = new Category { Name = "هدیه" };
        var studyPick = Product("الف", study);
        var giftPick = Product("ب", gifts);
        var hiddenPick = Product("فیگور", new Category { Name = "فیگور" });
        hiddenPick.HomepagePlacement = HomepagePlacement.Hidden;
        db.Products.AddRange(studyPick, giftPick, hiddenPick, Product("پ", study), Product("ت", gifts));
        await db.SaveChangesAsync();

        var settings = new SiteSettingsService(db);
        var catalog = new CatalogQueries(db);
        await new ProductGallery(GalleryMode.Hidden, [giftPick.Id, hiddenPick.Id, 999, studyPick.Id]).SaveAsync(settings);
        var gallery = await ProductGallery.LoadAsync(settings);
        (await catalog.GetShoppingThemesAsync(gallery)).Should().BeEmpty();

        await (gallery with { Mode = GalleryMode.Curated }).SaveAsync(settings);
        var curated = await ProductGallery.LoadAsync(settings);
        (await catalog.GetShoppingThemesAsync(curated)).Select(theme => theme.Key).Should().Equal("gifts", "study");
        (await catalog.GetGalleryOptionsAsync()).Should().NotContain(p => p.Id == hiddenPick.Id);

        giftPick.StockQuantity = 0;
        await db.SaveChangesAsync();
        (await catalog.GetShoppingThemesAsync(curated)).Select(theme => theme.Key).Should().Equal("study");
    }

    private static Product Product(string title, Category category, int stock = 1)
    {
        var key = Guid.NewGuid().ToString("N");
        return new Product { Title = title, Category = category, Sku = key, Slug = key, StockQuantity = stock };
    }
}

using MiloShop.Application.Catalog;
using MiloShop.Domain.Entities;

namespace MiloShop.Web.ViewModels.Shop;

public record ProductCardModel(Product Product, ProductRating? Rating = null, bool IsBestseller = false, bool IsDetail = false)
{
    public decimal Price => Product.SalePrice ?? Product.Price;
    public decimal Discount => Product.Price > 0 && Price < Product.Price
        ? Math.Floor(100m * (Product.Price - Price) / Product.Price) : 0;
    public string[] Images => Product.GalleryImages.Prepend(Product.ImageUrl)
        .Where(path => !string.IsNullOrWhiteSpace(path)).Distinct().ToArray();
}

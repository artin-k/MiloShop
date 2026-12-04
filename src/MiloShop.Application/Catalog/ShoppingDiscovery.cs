using MiloShop.Domain.Entities;

namespace MiloShop.Application.Catalog;

public record ShoppingTheme(string Key, string Title, string Caption, string ImageUrl, string[] Terms)
{
    public static IReadOnlyList<ShoppingTheme> All { get; } =
    [
        new("study", "میز مطالعهٔ رویایی", "دفتر، پلنر و ابزار مطالعه", "/images/studio/desk-1-360.webp",
            ["دفتر", "پلنر", "برنامه‌ریز", "مطالعه", "notebook", "planner"]),
        new("creative", "وقت خلاقیت", "ابزار طراحی، نقاشی و کاردستی", "/images/studio/desk-2-360.webp",
            ["آبرنگ", "مداد رنگی", "مدادرنگی", "نقاشی", "طراحی", "کاردستی", "sketch", "paint"]),
        new("collectibles", "دنیای کلکسیونرها", "فیگور و اشیای کلکسیونی", "/images/home/trend-toys1.jpg",
            ["فیگور", "کلکسیون", "collectible", "figurine", "figure"]),
        new("gifts", "هدیه‌های کوچولو", "هدیه و بسته‌های آماده", "/images/home/promo-brands.jpg",
            ["هدیه", "کادو", "gift"]),
        new("everyday", "همراه هر روز", "قلم و نوشت‌افزار روزمره", "/images/shop/stationery-480.webp",
            ["خودکار", "روان‌نویس", "روان نویس", "جامدادی", "ballpoint", "pencil case"])
    ];

    public static ShoppingTheme? Find(string? key) => All.FirstOrDefault(theme => theme.Key == key);
}

public enum ShelfSelection { New, Picks, Budget, Bestsellers }

public record ShelfSection(ShelfSelection Selection, IReadOnlyList<Product> Products)
{
    public IReadOnlyDictionary<int, ProductRating> Ratings { get; init; } = new Dictionary<int, ProductRating>();
    public string Key => Selection.ToString().ToLowerInvariant();
    public string Title => TitleFor(Selection);

    public static string TitleFor(ShelfSelection selection) => selection switch
    {
        ShelfSelection.Picks => "انتخاب میلو",
        ShelfSelection.Budget => "اقتصادی‌ها",
        ShelfSelection.Bestsellers => "پرفروش‌ها",
        _ => "تازه‌رسیده‌ها"
    };
}

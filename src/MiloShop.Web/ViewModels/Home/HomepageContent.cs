namespace MiloShop.Web.ViewModels.Home;

public record HomepageField(string Group, string Key, string Label, string Default, bool IsIcon = false, bool IsVisibility = false);

public static class HomepageContent
{
    public const int FeatureCount = 6;
    public static readonly IReadOnlyList<HomepageField> Fields = [
        new("راهنمای خرید", "FeaturesVisibility", "نمایش بخش", "visible", IsVisibility: true),
        new("محصولات", "ProductsVisibility", "نمایش بخش", "visible", IsVisibility: true),
        new("مزایای خرید", "DeskVisibility", "نمایش بخش", "visible", IsVisibility: true),
        new("مراحل خرید", "ClosingVisibility", "نمایش بخش", "visible", IsVisibility: true),
        new("دیدگاه‌ها", "ReviewsVisibility", "نمایش بخش", "visible", IsVisibility: true),
        new("بنر", "HeroTitle", "عنوان", "ایده‌هایت را بنویس."),
        new("بنر", "HeroAccent", "ادامه عنوان", "رویاهایت را شکل بده."),
        new("بنر", "HeroShop", "دکمه فروشگاه", "کشف نوشت‌افزار ←"),
        new("بنر", "HeroCollections", "دکمه مجموعه‌ها", "دیدن مجموعه‌ها"),
        new("محصولات", "ProductsLabel", "زیرعنوان", "تازه روی میز میلو"),
        new("محصولات", "ProductsTitle", "عنوان", "انتخاب بعدی شما، همین‌جاست."),
        new("مزایای خرید", "BenefitsTitle", "عنوان بخش", "چرا از میلو خرید کنیم؟"),
        new("مزایای خرید", "DeliveryTitle", "عنوان ارسال", "ارسال سریع"),
        new("مزایای خرید", "DeliveryText", "توضیح ارسال", "سفارشت را آماده می‌کنیم و به نشانی دلخواهت می‌فرستیم."),
        new("مزایای خرید", "PriceTitle", "عنوان قیمت", "خرید با کمترین قیمت"),
        new("مزایای خرید", "PriceText", "توضیح قیمت", "از ارزان‌ترین‌ها شروع کن و با بودجه‌ات انتخاب کن."),
        new("مزایای خرید", "QualityTitle", "عنوان کیفیت", "نوشت‌افزار باکیفیت"),
        new("مزایای خرید", "QualityText", "توضیح کیفیت", "جنس و برند هر محصول را پیش از خرید بررسی کن."),
        new("مجموعه‌ها", "CollectionsTitle", "عنوان", "مجموعه‌های نوشت‌افزار"),
        new("دیدگاه‌ها", "ReviewsTitle", "عنوان", "از نگاه مشتریان میلو"),
        new("راهنمای خرید", "FeaturesTitle", "عنوان", "هر میز، یک دنیای متفاوت."),
        new("راهنمای خرید", "FeaturesIntro", "توضیحات", "از یادداشت روزانه تا اولین طرح، از کاری شروع کن که دوستش داری."),
        new("کارت 1", "Feature1Icon", "نماد", "notebook", true),
        new("کارت 1", "Feature1Title", "عنوان", "نوشتن و یادداشت"),
        new("کارت 1", "Feature1Description", "توضیحات", "دفترها را برای کلاس، ژورنال یا یادداشت‌های روزانه‌ات ببین."),
        new("کارت 1", "Feature1Query", "عبارت جستجو", "دفتر"),
        new("کارت 2", "Feature2Icon", "نماد", "pen", true),
        new("کارت 2", "Feature2Title", "عنوان", "طراحی و ایده‌پردازی"),
        new("کارت 2", "Feature2Description", "توضیحات", "برای اتودهای سریع و طرح‌های دقیق، ابزار طراحی انتخاب کن."),
        new("کارت 2", "Feature2Query", "عبارت جستجو", "طراحی"),
        new("کارت 3", "Feature3Icon", "نماد", "desk", true),
        new("کارت 3", "Feature3Title", "عنوان", "میز منظم، فکر آزاد"),
        new("کارت 3", "Feature3Description", "توضیحات", "با یک جامدادی، قلم‌ها و خرده‌ریزهای میزت را کنار هم نگه دار."),
        new("کارت 3", "Feature3Query", "عبارت جستجو", "جامدادی"),
        new("کارت 4", "Feature4Icon", "نماد", "planner", true),
        new("کارت 4", "Feature4Title", "عنوان", "برنامه‌ریزی"),
        new("کارت 4", "Feature4Description", "توضیحات", "برای قرارها، کارهای هفته و پیگیری هدف‌هایت پلنر پیدا کن."),
        new("کارت 4", "Feature4Query", "عبارت جستجو", "پلنر"),
        new("کارت 5", "Feature5Icon", "نماد", "art", true),
        new("کارت 5", "Feature5Title", "عنوان", "رنگ و نقاشی"),
        new("کارت 5", "Feature5Description", "توضیحات", "مدادرنگی‌های مجموعه را برای رنگ‌آمیزی و تجربه با رنگ ببین."),
        new("کارت 5", "Feature5Query", "عبارت جستجو", "مدادرنگی"),
        new("کارت 6", "Feature6Icon", "نماد", "gift", true),
        new("کارت 6", "Feature6Title", "عنوان", "هدیه‌های کوچک"),
        new("کارت 6", "Feature6Description", "توضیحات", "برای کسی که کاغذ و قلم را دوست دارد، هدیه انتخاب کن."),
        new("کارت 6", "Feature6Query", "عبارت جستجو", "هدیه"),
    ];

    public static async Task<Dictionary<string, string>> LoadAsync(ISiteSettingsService settings)
    {
        var stored = await settings.GetManyAsync(Fields.Select(field => "Home." + field.Key).ToArray());
        return Fields.ToDictionary(field => field.Key, field => stored["Home." + field.Key] ?? field.Default);
    }
}

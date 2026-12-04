using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MiloShop.Application.Catalog;
using MiloShop.Web.ViewModels.Home;

namespace MiloShop.Web.Controllers;

[Authorize(Roles = "Admin")]
[AutoValidateAntiforgeryToken]
[Route("Admin/Gallery")]
public class AdminGalleryController(ISiteSettingsService settings, ICatalogQueries catalog) : Controller
{
    [HttpGet(Name = "AdminGalleryIndex")]
    public async Task<IActionResult> Index()
    {
        var gallery = await ProductGallery.LoadAsync(settings);
        return View(new GalleryEditor
        {
            Mode = gallery.Mode,
            Slots = gallery.ProductIds.Select(id => (int?)id).ToArray(),
            Options = await catalog.GetGalleryOptionsAsync()
        });
    }

    [HttpPost]
    public async Task<IActionResult> Save([Bind("Mode,Slots")] GalleryEditor model)
    {
        model.Options = await catalog.GetGalleryOptionsAsync();
        var ids = model.Slots.OfType<int>().ToArray();
        if (model.Slots.Length > ProductGallery.Capacity || ids.Distinct().Count() != ids.Length)
            ModelState.AddModelError("", "هر محصول را فقط در یک جایگاه انتخاب کنید.");
        if (model.Mode == GalleryMode.Curated && ids.Length == 0)
            ModelState.AddModelError("", "برای نمایش دستی، حداقل یک محصول انتخاب کنید.");
        if (ids.Except(model.Options.Select(photo => photo.Id)).Any())
            ModelState.AddModelError("", "یکی از محصولات دیگر قابل نمایش نیست. جایگاه آن را خالی بگذارید یا محصول دیگری انتخاب کنید.");

        var gallery = new ProductGallery(model.Mode, ids);
        if (ModelState.IsValid && model.Mode == GalleryMode.Curated &&
            (await catalog.GetShoppingThemesAsync(gallery)).Count == 0)
            ModelState.AddModelError("", "محصولات انتخاب‌شده به مجموعه‌ای با دست‌کم دو محصول موجود مربوط نیستند.");

        if (!ModelState.IsValid) return View("Index", model);

        await gallery.SaveAsync(settings);
        TempData["DashboardNotice"] = "تنظیمات گالری ذخیره شد.";
        return RedirectToAction(nameof(Index));
    }
}

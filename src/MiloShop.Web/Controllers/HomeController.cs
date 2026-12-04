using MiloShop.Application.Catalog;
using MiloShop.Web.ViewModels.Home;
using MiloShop.Web.Models;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;

namespace MiloShop.Web.Controllers
{

    public class HomeController : Controller
    {
        private readonly ICatalogQueries _catalog;
        private readonly ISiteSettingsService _settings;
        public HomeController(ICatalogQueries catalog, ISiteSettingsService settings)
        {
            _catalog = catalog;
            _settings = settings;
        }

        [ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
        [HttpGet("")]
        public async Task<IActionResult> Index()
        {
            var model = await BuildPageAsync(includeStudioProducts: false);
            model.Content = await HomepageContent.LoadAsync(_settings);
            model.Gallery = await _catalog.GetShoppingThemesAsync(await ProductGallery.LoadAsync(_settings));
            if (model.Content["ProductsVisibility"] == "visible")
                model.Shelf = await _catalog.GetShelfSectionsAsync();
            if (model.Content["ReviewsVisibility"] == "visible")
                model.Testimonials = await _catalog.GetTestimonialsAsync();
            return View(model);
        }

        [ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
        [HttpGet("Studio")]
        public async Task<IActionResult> Studio()
            => View("~/Views/Studio/Index.cshtml", await BuildPageAsync());

        private async Task<HomePageViewModel> BuildPageAsync(bool includeStudioProducts = true)
        {
            var page = await _catalog.GetHomeAsync(includeStudioProducts);
            return new HomePageViewModel
            {
                Categories = page.Categories,
                Collections = page.Collections,
                NewProducts = page.Products,
                ActiveOffer = page.Offer,
                CouponEndsAt = page.CouponEndsAt,
                CouponTitle = page.CouponTitle,
                ActiveCoupon = page.Coupon
            };
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        [HttpGet("Error")]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}

using MiloShop.Application.Catalog;

namespace MiloShop.Web.ViewModels.Home;

public class GalleryEditor
{
    public GalleryMode Mode { get; set; }
    public int?[] Slots { get; set; } = [];
    public IReadOnlyList<GalleryPhoto> Options { get; set; } = [];
}

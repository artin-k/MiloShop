using System.ComponentModel.DataAnnotations;
using MiloShop.Domain.Entities;

namespace MiloShop.Web.ViewModels.Admin;

public class DiscountOfferForm
{
    public int Id { get; set; }
    [Required(ErrorMessage = "کد تخفیف را وارد کنید.")]
    [StringLength(50, ErrorMessage = "کد تخفیف حداکثر ۵۰ نویسه است.")]
    public string Code { get; set; } = "";
    public CouponType Type { get; set; } = CouponType.Percent;
    public decimal? Value { get; set; }
    public string? DeadlineDate { get; set; }
    public string? DeadlineTime { get; set; } = "23:59";
}

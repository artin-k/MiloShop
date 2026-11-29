using System.ComponentModel.DataAnnotations;

namespace MiloShop.Web.ViewModels.Profile;

public class ChangePasswordVM
{
    [Required(ErrorMessage = "رمز عبور فعلی را وارد کنید.")]
    public string CurrentPassword { get; set; } = "";

    [Required(ErrorMessage = "رمز عبور تازه را وارد کنید.")]
    public string NewPassword { get; set; } = "";

    [Compare(nameof(NewPassword), ErrorMessage = "تکرار رمز با رمز تازه یکسان نیست.")]
    [Required(ErrorMessage = "رمز عبور تازه را دوباره وارد کنید.")]
    public string ConfirmPassword { get; set; } = "";
}

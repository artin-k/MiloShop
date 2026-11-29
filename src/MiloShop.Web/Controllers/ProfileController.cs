using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiloShop.Infrastructure.Persistence;
using MiloShop.Domain.Entities;
using MiloShop.Web.ViewModels.Profile;
using MiloShop.Web.ViewModels.Dashboard;

namespace MiloShop.Web.Controllers
{

    [Authorize]
    [Route("Profile")]
    public class ProfileController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly MiloDbContext _db;

        public ProfileController(UserManager<ApplicationUser> userManager, MiloDbContext db)
        {
            _userManager = userManager;
            _db = db;
        }

        // GET /Profile
        [HttpGet("")]
        public async Task<IActionResult> Index()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Redirect("/Auth/Login");

            var orders = OrdersFor(user.Id);
            var cartQuantity = await _db.CartItems.Where(item => item.UserId == user.Id)
                .SumAsync(item => item.Quantity);
            return View(new DashboardVM(user.UserName ?? "", user.FullName, user.Email,
                user.PhoneNumber, user.Address, cartQuantity, await orders.CountAsync(),
                await orders.Take(3).Select(OrderSummary.FromOrder).ToListAsync()));
        }

        private IOrderedQueryable<Order> OrdersFor(string userId) =>
            _db.Orders.AsNoTracking().Where(order => order.UserId == userId)
                .OrderByDescending(order => order.OrderedAt).ThenByDescending(order => order.Id);

        [HttpGet("Orders")]
        public async Task<IActionResult> Orders(int page = 1)
        {
            var userId = _userManager.GetUserId(User);
            if (userId is null) return Challenge();
            const int pageSize = 12;
            var orders = OrdersFor(userId);
            var pages = Math.Max(1, (int)Math.Ceiling(await orders.CountAsync() / (double)pageSize));
            page = Math.Clamp(page, 1, pages);
            var rows = await orders.Skip((page - 1) * pageSize).Take(pageSize)
                .Select(OrderSummary.FromOrder).ToListAsync();
            return View(new OrderHistory(rows, page, pages));
        }

        [HttpGet("Orders/{id:int}")]
        public async Task<IActionResult> OrderDetails(int id)
        {
            var userId = _userManager.GetUserId(User);
            if (userId is null) return Challenge();
            var order = await _db.Orders.AsNoTracking().Include(o => o.Items).ThenInclude(i => i.Product)
                .SingleOrDefaultAsync(o => o.Id == id && o.UserId == userId);
            return order == null ? NotFound() : View(order);
        }

        [HttpGet("Security")]
        public IActionResult Security() => View(new ChangePasswordVM());

        [HttpPost("Security")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Security(ChangePasswordVM vm, [FromServices] SignInManager<ApplicationUser> signIn)
        {
            if (!ModelState.IsValid) return View(vm);
            var user = await _userManager.GetUserAsync(User);
            if (user is null) return Challenge();
            var result = await _userManager.ChangePasswordAsync(user, vm.CurrentPassword, vm.NewPassword);
            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                    ModelState.AddModelError("", error.Code == "PasswordMismatch" ? "رمز فعلی درست نیست." : error.Description);
                return View(vm);
            }
            await signIn.RefreshSignInAsync(user);
            TempData["DashboardNotice"] = "رمز عبور تغییر کرد.";
            return RedirectToAction(nameof(Index));
        }

        // GET /Profile/Edit
        [HttpGet("Edit")]
        public async Task<IActionResult> Edit(string? returnUrl = null)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Redirect("/Auth/Login");

            ViewData["ReturnUrl"] = !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl) ? returnUrl : null;
            var vm = new UpdateProfileVM
            {
                UserName = user.UserName ?? "",
                FullName = user.FullName,
                Gender = user.Gender,
                PhoneNumber = user.PhoneNumber,
                DateOfBirth = user.DateOfBirth,
                Address = user.Address
            };

            return View(vm);
        }

        // POST /Profile/Edit
        [HttpPost("Edit")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(UpdateProfileVM vm, [FromServices] SignInManager<ApplicationUser> signIn, string? returnUrl = null)
        {
            var localReturnUrl = !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl) ? returnUrl : null;
            ViewData["ReturnUrl"] = localReturnUrl;
            if (!ModelState.IsValid)
                return View(vm);

            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Redirect("/Auth/Login");

            var newUserName = vm.UserName.Trim();

            var nameChanged = !string.Equals(user.UserName, newUserName, StringComparison.Ordinal);
            user.FullName = vm.FullName?.Trim();
            user.Address = vm.Address?.Trim();
            user.PhoneNumber = vm.PhoneNumber?.Trim();
            user.Gender = string.IsNullOrWhiteSpace(vm.Gender) ? null : vm.Gender;
            user.DateOfBirth = vm.DateOfBirth;

            var update = nameChanged ? await _userManager.SetUserNameAsync(user, newUserName)
                : await _userManager.UpdateAsync(user);
            if (!update.Succeeded)
            {
                foreach (var e in update.Errors)
                    ModelState.AddModelError("", e.Description);
                return View(vm);
            }

            if (nameChanged) await signIn.RefreshSignInAsync(user);
            if (localReturnUrl is not null)
                return LocalRedirect(localReturnUrl);

            TempData["ProfileSaved"] = "پروفایل با موفقیت به‌روزرسانی شد.";
            return RedirectToAction(nameof(Index));
        }
    }
}

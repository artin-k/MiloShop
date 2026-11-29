using MiloShop.Web.Controllers;
using MiloShop.Web.ViewModels.Profile;
using MiloShop.Domain.Entities;
using MiloShop.Tests.Common;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Moq;
using System.Security.Claims;

namespace MiloShop.Tests.Controllers;

public class ProfileControllerTests
{
    [Fact]
    public async Task Index_WhenUserIsMissing_RedirectsToLogin()
    {
        await using var db = TestDbContextFactory.Create();
        var userManager = UserManagerMockFactory.Create();
        userManager.Setup(x => x.GetUserAsync(It.IsAny<ClaimsPrincipal>()))
            .ReturnsAsync((ApplicationUser?)null);

        var sut = new ProfileController(userManager.Object, db);

        var result = await sut.Index();

        var redirect = result.Should().BeOfType<RedirectResult>().Subject;
        redirect.Url.Should().Be("/Auth/Login");
    }

    [Fact]
    public async Task OrderHistoryAndDetails_OnlyReturnTheSignedInCustomersOrders()
    {
        await using var db = TestDbContextFactory.Create();
        var foreignOrder = new Order { UserId = "other", TotalAmount = 500 };
        db.Orders.Add(foreignOrder);
        db.Orders.AddRange(Enumerable.Range(1, 13).Select(day => new Order
        {
            UserId = "customer",
            OrderedAt = new DateTime(2026, 1, day),
            TotalAmount = 100,
            DiscountAmount = 10
        }));
        await db.SaveChangesAsync();
        var manager = UserManagerMockFactory.Create();
        manager.Setup(m => m.GetUserId(It.IsAny<ClaimsPrincipal>())).Returns("customer");
        var controller = new ProfileController(manager.Object, db);

        var result = (ViewResult)await controller.Orders(99);
        var history = Assert.IsType<OrderHistory>(result.Model);
        history.Page.Should().Be(2);
        history.Orders.Should().ContainSingle().Which.Amount.Should().Be(90);
        (await controller.OrderDetails(foreignOrder.Id)).Should().BeOfType<NotFoundResult>();
        (await controller.OrderDetails(history.Orders.Single().Id)).Should().BeOfType<ViewResult>();
    }

    [Fact]
    public async Task Edit_Post_WhenModelStateIsInvalid_ReturnsSameViewModel()
    {
        await using var db = TestDbContextFactory.Create();
        var userManager = UserManagerMockFactory.Create();
        var sut = new ProfileController(userManager.Object, db);
        sut.ModelState.AddModelError("UserName", "required");

        var vm = new UpdateProfileVM();
        var result = await sut.Edit(vm, null!);

        var view = result.Should().BeOfType<ViewResult>().Subject;
        view.Model.Should().Be(vm);
    }
}

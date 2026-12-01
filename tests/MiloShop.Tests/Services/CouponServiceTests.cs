using MiloShop.Domain.Entities;
using MiloShop.Application.Common.Interfaces;
using MiloShop.Infrastructure.Services;
using MiloShop.Tests.Common;
using FluentAssertions;

namespace MiloShop.Tests.Services;

public class CouponServiceTests
{
    [Fact]
    public async Task ValidateAndCalculateAsync_PercentCoupon_AppliesExpectedDiscount()
    {
        await using var db = TestDbContextFactory.Create();
        db.Coupons.Add(new Coupon
        {
            Code = "SAVE10",
            Type = CouponType.Percent,
            Value = 10,
            IsActive = true
        });
        await db.SaveChangesAsync();

        var sut = new CouponService(db);

        var result = await sut.ValidateAndCalculateAsync("save10", 200m);

        result.Ok.Should().BeTrue();
        result.DiscountAmount.Should().Be(20m);
        result.FinalAmount.Should().Be(180m);
    }

    [Fact]
    public async Task ValidateAndCalculateAsync_ExpiredCoupon_ReturnsFail()
    {
        await using var db = TestDbContextFactory.Create();
        db.Coupons.Add(new Coupon
        {
            Code = "OLD",
            Type = CouponType.Fixed,
            Value = 20,
            IsActive = true,
            ExpireAt = DateTime.UtcNow.AddDays(-1)
        });
        await db.SaveChangesAsync();

        var sut = new CouponService(db);

        var result = await sut.ValidateAndCalculateAsync("OLD", 100m);

        result.Ok.Should().BeFalse();
        result.Message.Should().NotBeNullOrWhiteSpace();
    }

    [Fact]
    public async Task ValidateAndCalculateAsync_FixedCoupon_DiscountIsCappedByCartTotal()
    {
        await using var db = TestDbContextFactory.Create();
        db.Coupons.Add(new Coupon
        {
            Code = "BIG",
            Type = CouponType.Fixed,
            Value = 500,
            IsActive = true
        });
        await db.SaveChangesAsync();

        var sut = new CouponService(db);

        var result = await sut.ValidateAndCalculateAsync("BIG", 120m);

        result.Ok.Should().BeTrue();
        result.DiscountAmount.Should().Be(120m);
        result.FinalAmount.Should().Be(0m);
    }

    [Theory]
    [InlineData(-2, -1, true, false)]
    [InlineData(1, 2, true, false)]
    [InlineData(-1, 1, false, false)]
    [InlineData(-1, 1, true, true)]
    public async Task LinkedCoupon_CanBeAppliedAndConsumedOnlyWithinAnActiveOffer(
        int startHours, int endHours, bool active, bool redeemable)
    {
        await using var db = TestDbContextFactory.Create();
        var coupon = new Coupon { Code = "CAMPAIGN", Value = 15 };
        var now = DateTime.UtcNow;
        db.Offers.Add(new Offer
        {
            Kind = OfferKind.Coupon,
            Coupon = coupon,
            IsActive = active,
            StartsAt = now.AddHours(startHours),
            EndsAt = now.AddHours(endHours)
        });
        await db.SaveChangesAsync();
        var service = new CouponService(db);

        (await service.ValidateAndCalculateAsync(coupon.Code, 100m)).Ok.Should().Be(redeemable);
        (await service.ConsumeAsync(coupon.Id)).Succeeded.Should().Be(redeemable);
        coupon.UsedCount.Should().Be(redeemable ? 1 : 0);
    }

    [Fact]
    public async Task StandaloneCoupon_RemainsUsableOnItsExpiryDate()
    {
        await using var db = TestDbContextFactory.Create();
        var coupon = new Coupon { Code = "TODAY", Value = 10, ExpireAt = DateTime.UtcNow.Date };
        db.Coupons.Add(coupon);
        await db.SaveChangesAsync();
        var service = new CouponService(db);

        (await service.ValidateAndCalculateAsync(coupon.Code, 100m)).Ok.Should().BeTrue();
        (await service.ConsumeAsync(coupon.Id)).Succeeded.Should().BeTrue();
    }

    [Fact]
    public async Task ConsumeAsync_ValidCoupon_IncrementsUsedCount()
    {
        await using var db = TestDbContextFactory.Create();
        var coupon = new Coupon
        {
            Code = "LIMIT1",
            Type = CouponType.Percent,
            Value = 15,
            IsActive = true,
            UsageLimit = 2,
            UsedCount = 0
        };
        db.Coupons.Add(coupon);
        await db.SaveChangesAsync();

        var sut = new CouponService(db);

        var consume = await sut.ConsumeAsync(coupon.Id);

        consume.Succeeded.Should().BeTrue();
        var updated = await db.Coupons.FindAsync(coupon.Id);
        updated!.UsedCount.Should().Be(1);
    }
}

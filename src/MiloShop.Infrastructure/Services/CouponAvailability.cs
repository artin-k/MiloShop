using MiloShop.Domain.Entities;
using MiloShop.Infrastructure.Persistence;

namespace MiloShop.Infrastructure.Services;

internal static class CouponAvailability
{
    internal static IQueryable<Coupon> WithinOfferSchedule(this IQueryable<Coupon> coupons,
        MiloDbContext db, DateTime? asOf = null)
    {
        var campaigns = db.Offers.Where(o => o.Kind == OfferKind.Coupon);
        return coupons.Where(c =>
            !campaigns.Any(o => o.CouponId == c.Id) ||
            campaigns.Any(o => o.CouponId == c.Id && o.IsActive &&
                o.StartsAt <= (asOf ?? DateTime.UtcNow) &&
                (o.EndsAt == null || o.EndsAt > (asOf ?? DateTime.UtcNow))));
    }

    internal static IQueryable<Coupon> AvailableCoupons(this MiloDbContext db, DateTime? asOf = null)
        => db.Coupons.Where(c => c.IsActive
                && (c.ExpireAt == null || c.ExpireAt >= (asOf ?? DateTime.UtcNow).Date)
                && (c.UsageLimit == null || c.UsedCount < c.UsageLimit))
            .WithinOfferSchedule(db, asOf);

    internal static DateTime? GetDeadline(Coupon coupon, IReadOnlyList<Offer> windows, DateTime now)
    {
        // The admin coupon field is date-only and valid through that UTC day.
        var lastDay = coupon.ExpireAt?.Date;
        var couponDeadline = lastDay < DateTime.MaxValue.Date ? lastDay?.AddDays(1) : null;

        // Follow overlapping or back-to-back offers until the code actually becomes unavailable.
        var availableUntil = now;
        foreach (var window in windows)
        {
            if (window.StartsAt > availableUntil)
                break;
            if (window.EndsAt is not DateTime end)
                return couponDeadline;
            if (end > availableUntil)
                availableUntil = end;
        }

        return availableUntil == now || couponDeadline < availableUntil ? couponDeadline : availableUntil;
    }
}

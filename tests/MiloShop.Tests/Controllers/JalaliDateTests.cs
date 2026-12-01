using MiloShop.Web.Models;

namespace MiloShop.Tests.Controllers;

public class JalaliDateTests
{
    [Theory]
    [InlineData("۱۴۰۳/۱۲/۳۰", "۱۸:۳۰", 2025, 3, 20, 15, 0)]
    [InlineData("١٤٠٤/٠١/٠١", "۰۰:۱۵", 2025, 3, 20, 20, 45)]
    public void ConvertsJalaliDeadlineToUtcAndBack(string day, string time, int year, int month,
        int gregorianDay, int hour, int minute)
    {
        Assert.True(JalaliDate.TryUtc(day, time, out var utc));
        Assert.Equal(new DateTime(year, month, gregorianDay, hour, minute, 0, DateTimeKind.Utc), utc);
        var local = JalaliDate.TehranTime(utc);
        Assert.True(JalaliDate.TryUtc(JalaliDate.Format(local), local.ToString("HH:mm"), out var roundTrip));
        Assert.Equal(utc, roundTrip);
    }

    [Theory]
    [InlineData("۱۴۰۴/۱۲/۳۰", "12:00")]
    [InlineData("1405/07/31", "12:00")]
    [InlineData("1405/01/01", "25:00")]
    public void RejectsInvalidDateOrTime(string day, string time) =>
        Assert.False(JalaliDate.TryUtc(day, time, out _));
}

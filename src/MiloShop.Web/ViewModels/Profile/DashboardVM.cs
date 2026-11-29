using MiloShop.Web.ViewModels.Dashboard;

namespace MiloShop.Web.ViewModels.Profile;

public record DashboardVM(string UserName, string? FullName, string? Email, string? PhoneNumber,
    string? Address, int CartQuantity, int OrdersCount, IReadOnlyList<OrderSummary> Orders)
{
    public bool HasDeliveryDetails => !string.IsNullOrWhiteSpace(FullName)
        && !string.IsNullOrWhiteSpace(PhoneNumber) && !string.IsNullOrWhiteSpace(Address);
}

public record OrderHistory(IReadOnlyList<OrderSummary> Orders, int Page, int Pages);

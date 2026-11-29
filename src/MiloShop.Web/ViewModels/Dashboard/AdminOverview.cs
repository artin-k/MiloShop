namespace MiloShop.Web.ViewModels.Dashboard;

public record PopularProduct(int Id, string Title, int Quantity);

public record AdminOverview(int OrderCount, decimal OrderValue, int PendingCount, int ActiveProducts,
    IReadOnlyList<OrderSummary> RecentOrders, IReadOnlyList<PopularProduct> PopularProducts);

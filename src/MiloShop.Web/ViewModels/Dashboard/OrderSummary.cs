using System.Linq.Expressions;
using MiloShop.Domain.Entities;

namespace MiloShop.Web.ViewModels.Dashboard;

public record OrderSummary(int Id, DateTime OrderedAt, string Status, decimal Amount)
{
    public static readonly Expression<Func<Order, OrderSummary>> FromOrder =
        order => new OrderSummary(order.Id, order.OrderedAt, order.Status,
            order.FinalAmount ?? order.TotalAmount - (order.DiscountAmount ?? 0m));
}

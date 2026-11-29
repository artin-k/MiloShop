namespace MiloShop.Web.ViewModels.Home;

public enum PurchaseCartState
{
    Empty,
    Ready,
    NeedsReview
}

public record PurchaseProgress(
    bool SignedIn = false,
    bool HasDeliveryDetails = false,
    PurchaseCartState Cart = PurchaseCartState.Empty)
{
    public int CurrentStep => !SignedIn ? 1
        : !HasDeliveryDetails ? 2
        : Cart != PurchaseCartState.Ready ? 3
        : 4;
}

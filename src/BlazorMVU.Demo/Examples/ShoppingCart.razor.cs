using System.Collections.Immutable;

namespace BlazorMVU.Demo.Examples;

public partial class ShoppingCart
{
    public sealed record Product(string Id, string Name, decimal Price);
    public sealed record Line(Product Product, int Quantity)
    {
        public decimal Total => Product.Price * Quantity;
    }

    // A coupon is a rule, not an amount: the discount follows the cart.
    public sealed record Coupon(string Code, decimal Percent, decimal Flat);

    public abstract record CatalogState
    {
        public sealed record Loading : CatalogState;
        public sealed record Ready : CatalogState;
        public sealed record Failed(string Error) : CatalogState;
    }

    public sealed record Model(
        CatalogState Catalog,
        ImmutableList<Product> Products,
        ImmutableList<Line> Lines,
        string CouponCode,
        Coupon? Coupon,
        string? CouponError,
        bool CheckingCoupon,
        bool CheckingOut,
        string? Order)
    {
        public int ItemCount => Lines.Sum(l => l.Quantity);
        public decimal Subtotal => Lines.Sum(l => l.Total);
        public decimal Discount => Coupon is null ? 0 : Math.Min(Subtotal, Math.Round(Subtotal * Coupon.Percent / 100, 2) + Coupon.Flat);
        public decimal Total => Subtotal - Discount;
    }

    public abstract record Msg
    {
        public sealed record LoadProducts : Msg;
        public sealed record ProductsLoaded(ImmutableList<Product> Products) : Msg;
        public sealed record ProductsFailed(string Error) : Msg;
        public sealed record Add(string ProductId) : Msg;
        public sealed record ChangeQuantity(string ProductId, int Delta) : Msg;
        public sealed record CouponCodeChanged(string Code) : Msg;
        public sealed record ApplyCoupon : Msg;
        public sealed record CouponChecked(Coupon? Coupon, string Code) : Msg;
        public sealed record RemoveCoupon : Msg;
        public sealed record Checkout : Msg;
        public sealed record OrderPlaced(string OrderNumber) : Msg;
        public sealed record DismissOrder : Msg;
    }

    protected override (Model, Cmd<Msg>) InitWithCmd() => (
        new Model(new CatalogState.Loading(), [], [], "", null, null, false, false, null),
        LoadProducts());

    protected override (Model, Cmd<Msg>) UpdateWithCmd(Msg msg, Model model) => msg switch
    {
        Msg.LoadProducts => (model with { Catalog = new CatalogState.Loading() }, LoadProducts()),
        Msg.ProductsLoaded m => (model with { Catalog = new CatalogState.Ready(), Products = m.Products }, None),
        Msg.ProductsFailed m => (model with { Catalog = new CatalogState.Failed(m.Error) }, None),

        Msg.Add m when model.Products.Find(p => p.Id == m.ProductId) is { } product => (AddOne(model, product), None),
        Msg.ChangeQuantity m => (ChangeQuantity(model, m.ProductId, m.Delta), None),

        Msg.CouponCodeChanged m => (model with { CouponCode = m.Code, CouponError = null }, None),
        Msg.ApplyCoupon when !model.CheckingCoupon => (
            model with { CheckingCoupon = true, CouponError = null },
            Cmd.OfTask<Msg>(ct => CheckCouponAsync(model.CouponCode.Trim(), ct))),
        Msg.CouponChecked { Coupon: { } coupon } => (model with { Coupon = coupon, CouponCode = "", CheckingCoupon = false }, None),
        Msg.CouponChecked m => (model with { CouponError = $"\"{m.Code}\" is not a valid coupon", CheckingCoupon = false }, None),
        Msg.RemoveCoupon => (model with { Coupon = null }, None),

        // Checkout places the order, then hides the confirmation after a few seconds: two commands.
        Msg.Checkout when !model.CheckingOut && model.Lines.Count > 0 => (
            model with { CheckingOut = true, Order = null },
            Cmd.OfTask<Msg>(PlaceOrderAsync)),
        Msg.OrderPlaced m => (
            model with { Lines = [], Coupon = null, CheckingOut = false, Order = m.OrderNumber },
            Cmd.DelayMsg<Msg>(TimeSpan.FromSeconds(5), new Msg.DismissOrder())),
        Msg.DismissOrder => (model with { Order = null }, None),

        _ => (model, None)
    };

    private static Cmd<Msg> None => Cmd.None<Msg>();

    private static Model AddOne(Model model, Product product) =>
        model.Lines.Any(l => l.Product.Id == product.Id)
            ? ChangeQuantity(model, product.Id, 1)
            : model with { Lines = model.Lines.Add(new Line(product, 1)), Order = null };

    private static Model ChangeQuantity(Model model, string productId, int delta) => model with
    {
        Lines = model.Lines
            .Select(l => l.Product.Id == productId ? l with { Quantity = l.Quantity + delta } : l)
            .Where(l => l.Quantity > 0)
            .ToImmutableList()
    };

    // A fake API, so the example runs anywhere.
    private static Cmd<Msg> LoadProducts() => Cmd.OfTask<ImmutableList<Product>, Msg>(
        async ct =>
        {
            await Task.Delay(600, ct);
            return
            [
                new("kb", "Mechanical keyboard", 89.90m),
                new("ms", "Wireless mouse", 29.90m),
                new("mn", "27\" monitor", 249.00m),
                new("hp", "Headphones", 119.00m),
            ];
        },
        products => new Msg.ProductsLoaded(products),
        error => new Msg.ProductsFailed(error.Message));

    private static async Task<Msg> CheckCouponAsync(string code, CancellationToken ct)
    {
        await Task.Delay(400, ct);
        Coupon? coupon = code.ToUpperInvariant() switch
        {
            "SAVE10" => new Coupon("SAVE10", 10, 0),
            "SAVE20" => new Coupon("SAVE20", 20, 0),
            "FLAT50" => new Coupon("FLAT50", 0, 50),
            _ => null
        };
        return new Msg.CouponChecked(coupon, code);
    }

    private static async Task<Msg> PlaceOrderAsync(CancellationToken ct)
    {
        await Task.Delay(900, ct);
        return new Msg.OrderPlaced($"#{Random.Shared.Next(10_000, 99_999)}");
    }
}

using DesignPatterns.Abstractions;

namespace DesignPatterns.Structural;

public sealed class InventorySubsystem
{
    private readonly Dictionary<string, int> _stock = new() { ["BOOK-1"] = 3, ["PEN-7"] = 0 };

    public bool IsInStock(string sku, int quantity) => _stock.GetValueOrDefault(sku) >= quantity;

    public void Reserve(string sku, int quantity) => _stock[sku] -= quantity;

    public int StockOf(string sku) => _stock.GetValueOrDefault(sku);
}

public sealed class PaymentSubsystem
{
    public string Charge(string customerId, decimal amount) => $"PAY-{customerId}-{amount:0.00}";
}

public sealed class ShippingSubsystem
{
    public string Schedule(string sku, string address) => $"SHIP-{sku}-{address.GetHashCode() & 0xFFFF:X4}";
}

public sealed class EmailSubsystem
{
    public List<string> Sent { get; } = [];

    public void Send(string customerId, string text) => Sent.Add($"{customerId}: {text}");
}

public sealed record CheckoutResult(bool Success, string Message);

/// <summary>Facade: one simple entry point over several subsystems.</summary>
public sealed class CheckoutFacade(
    InventorySubsystem inventory,
    PaymentSubsystem payment,
    ShippingSubsystem shipping,
    EmailSubsystem email)
{
    public CheckoutResult PlaceOrder(string customerId, string sku, int quantity, decimal unitPrice, string address)
    {
        if (!inventory.IsInStock(sku, quantity))
        {
            return new CheckoutResult(false, $"{sku} is out of stock");
        }

        inventory.Reserve(sku, quantity);
        var paymentRef = payment.Charge(customerId, unitPrice * quantity);
        var shipmentRef = shipping.Schedule(sku, address);
        email.Send(customerId, $"Order confirmed. Payment {paymentRef}, shipment {shipmentRef}");
        return new CheckoutResult(true, $"{paymentRef} / {shipmentRef}");
    }
}

public sealed class FacadeDemo : IPatternDemo
{
    public string Name => "Facade";

    public PatternCategory Category => PatternCategory.Structural;

    public bool IsGangOfFour => true;

    public string Intent => "Provide a unified, higher-level interface to a set of interfaces in a subsystem.";

    public Task RunAsync(TextWriter output, CancellationToken cancellationToken = default)
    {
        var email = new EmailSubsystem();
        var checkout = new CheckoutFacade(new InventorySubsystem(), new PaymentSubsystem(), new ShippingSubsystem(), email);

        output.WriteLine($"Order BOOK-1 x2: {checkout.PlaceOrder("c-1", "BOOK-1", 2, 12.50m, "1 Main St")}");
        output.WriteLine($"Order PEN-7 x1:  {checkout.PlaceOrder("c-1", "PEN-7", 1, 1.99m, "1 Main St")}");
        output.WriteLine($"Emails sent: {email.Sent.Count}");
        return Task.CompletedTask;
    }
}

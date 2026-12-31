using DesignPatterns.Abstractions;

namespace DesignPatterns.Distributed.SagaChoreography;

public sealed record OrderPlaced(string OrderId, string Sku, int Quantity, decimal Amount);

public sealed record InventoryReserved(string OrderId, string Sku, int Quantity, decimal Amount);

public sealed record InventoryRejected(string OrderId, string Reason);

public sealed record PaymentCompleted(string OrderId);

public sealed record PaymentFailed(string OrderId, string Sku, int Quantity, string Reason);

/// <summary>Minimal synchronous in-process event bus used by the services below.</summary>
public sealed class EventBus
{
    private readonly Dictionary<Type, List<Action<object>>> _handlers = [];

    public List<string> Trace { get; } = [];

    public void Subscribe<TEvent>(Action<TEvent> handler)
    {
        if (!_handlers.TryGetValue(typeof(TEvent), out var list))
        {
            _handlers[typeof(TEvent)] = list = [];
        }

        list.Add(e => handler((TEvent)e));
    }

    public void Publish<TEvent>(TEvent @event)
        where TEvent : notnull
    {
        Trace.Add(typeof(TEvent).Name);
        foreach (var handler in _handlers.GetValueOrDefault(typeof(TEvent)) ?? [])
        {
            handler(@event);
        }
    }
}

/// <summary>No orchestrator: each service listens for events and decides what to do next.</summary>
public sealed class OrderService
{
    private readonly EventBus _bus;

    public OrderService(EventBus bus)
    {
        _bus = bus;
        bus.Subscribe<PaymentCompleted>(e => Status[e.OrderId] = "Confirmed");
        bus.Subscribe<PaymentFailed>(e => Status[e.OrderId] = $"Cancelled ({e.Reason})");
        bus.Subscribe<InventoryRejected>(e => Status[e.OrderId] = $"Cancelled ({e.Reason})");
    }

    public Dictionary<string, string> Status { get; } = [];

    public void PlaceOrder(string orderId, string sku, int quantity, decimal amount)
    {
        Status[orderId] = "Pending";
        _bus.Publish(new OrderPlaced(orderId, sku, quantity, amount));
    }
}

public sealed class InventoryService
{
    public InventoryService(EventBus bus)
    {
        bus.Subscribe<OrderPlaced>(e =>
        {
            if (Stock.GetValueOrDefault(e.Sku) < e.Quantity)
            {
                bus.Publish(new InventoryRejected(e.OrderId, "out of stock"));
                return;
            }

            Stock[e.Sku] -= e.Quantity;
            bus.Publish(new InventoryReserved(e.OrderId, e.Sku, e.Quantity, e.Amount));
        });

        // Compensation: release stock when payment fails.
        bus.Subscribe<PaymentFailed>(e => Stock[e.Sku] += e.Quantity);
    }

    public Dictionary<string, int> Stock { get; } = new() { ["WIDGET"] = 5 };
}

public sealed class PaymentService
{
    public PaymentService(EventBus bus, decimal creditLimit)
    {
        bus.Subscribe<InventoryReserved>(e =>
        {
            if (e.Amount > creditLimit)
            {
                bus.Publish(new PaymentFailed(e.OrderId, e.Sku, e.Quantity, "payment declined"));
                return;
            }

            bus.Publish(new PaymentCompleted(e.OrderId));
        });
    }
}

public sealed class SagaChoreographyDemo : IPatternDemo
{
    public string Name => "Saga (Choreography)";

    public PatternCategory Category => PatternCategory.Distributed;

    public bool IsGangOfFour => false;

    public string Intent => "Coordinate a distributed transaction through events: each service reacts and publishes the next event, including compensations.";

    public Task RunAsync(TextWriter output, CancellationToken cancellationToken = default)
    {
        var bus = new EventBus();
        var orders = new OrderService(bus);
        var inventory = new InventoryService(bus);
        _ = new PaymentService(bus, creditLimit: 500m);

        orders.PlaceOrder("o-1", "WIDGET", 2, 200m);
        output.WriteLine($"o-1: {orders.Status["o-1"]}; events: {string.Join(" -> ", bus.Trace)}");
        bus.Trace.Clear();

        orders.PlaceOrder("o-2", "WIDGET", 2, 900m);
        output.WriteLine($"o-2: {orders.Status["o-2"]}; events: {string.Join(" -> ", bus.Trace)}");
        output.WriteLine($"Stock after compensation: {inventory.Stock["WIDGET"]} (only o-1's 2 units remain reserved)");
        return Task.CompletedTask;
    }
}

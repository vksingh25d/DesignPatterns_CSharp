using DesignPatterns.Abstractions;

namespace DesignPatterns.Behavioral;

/// <summary>State: each concrete state decides which transitions are legal.</summary>
public interface IOrderState
{
    string Name { get; }

    IOrderState Pay() => throw Invalid(nameof(Pay));

    IOrderState Ship() => throw Invalid(nameof(Ship));

    IOrderState Deliver() => throw Invalid(nameof(Deliver));

    IOrderState Cancel() => throw Invalid(nameof(Cancel));

    private InvalidOperationException Invalid(string action) => new($"Cannot {action.ToLowerInvariant()} an order that is {Name}.");
}

public sealed class PendingState : IOrderState
{
    public string Name => "Pending";

    public IOrderState Pay() => new PaidState();

    public IOrderState Cancel() => new CancelledState();
}

public sealed class PaidState : IOrderState
{
    public string Name => "Paid";

    public IOrderState Ship() => new ShippedState();

    public IOrderState Cancel() => new CancelledState();
}

public sealed class ShippedState : IOrderState
{
    public string Name => "Shipped";

    public IOrderState Deliver() => new DeliveredState();
}

public sealed class DeliveredState : IOrderState
{
    public string Name => "Delivered";
}

public sealed class CancelledState : IOrderState
{
    public string Name => "Cancelled";
}

/// <summary>Context: delegates behaviour to its current state object.</summary>
public sealed class OrderWorkflow
{
    private IOrderState _state = new PendingState();

    public string Status => _state.Name;

    public void Pay() => _state = _state.Pay();

    public void Ship() => _state = _state.Ship();

    public void Deliver() => _state = _state.Deliver();

    public void Cancel() => _state = _state.Cancel();
}

public sealed class StateDemo : IPatternDemo
{
    public string Name => "State";

    public PatternCategory Category => PatternCategory.Behavioral;

    public bool IsGangOfFour => true;

    public string Intent => "Allow an object to alter its behaviour when its internal state changes.";

    public Task RunAsync(TextWriter output, CancellationToken cancellationToken = default)
    {
        var order = new OrderWorkflow();
        output.Write(order.Status);
        foreach (var step in new Action[] { order.Pay, order.Ship, order.Deliver })
        {
            step();
            output.Write($" -> {order.Status}");
        }

        output.WriteLine();

        try
        {
            order.Cancel();
        }
        catch (InvalidOperationException ex)
        {
            output.WriteLine($"Illegal transition rejected: {ex.Message}");
        }

        return Task.CompletedTask;
    }
}

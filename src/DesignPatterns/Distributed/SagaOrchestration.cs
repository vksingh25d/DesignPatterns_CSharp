using DesignPatterns.Abstractions;

namespace DesignPatterns.Distributed.SagaOrchestration;

public sealed class OrderContext(string orderId, string sku, int quantity, decimal amount)
{
    public string OrderId { get; } = orderId;

    public string Sku { get; } = sku;

    public int Quantity { get; } = quantity;

    public decimal Amount { get; } = amount;

    public string? PaymentId { get; set; }

    public string? ShipmentId { get; set; }
}

/// <summary>A local transaction plus the compensating action that semantically undoes it.</summary>
public interface ISagaStep<in TContext>
{
    string Name { get; }

    Task ExecuteAsync(TContext context, CancellationToken cancellationToken);

    Task CompensateAsync(TContext context, CancellationToken cancellationToken);
}

public sealed record SagaResult(bool Succeeded, IReadOnlyList<string> Log, string? FailureReason);

/// <summary>
/// Central orchestrator: runs steps in order and, if one fails, runs the compensations of the
/// completed steps in reverse order.
/// </summary>
public sealed class SagaOrchestrator<TContext>(IReadOnlyList<ISagaStep<TContext>> steps)
{
    public async Task<SagaResult> RunAsync(TContext context, CancellationToken cancellationToken = default)
    {
        var log = new List<string>();
        var completed = new Stack<ISagaStep<TContext>>();

        foreach (var step in steps)
        {
            try
            {
                await step.ExecuteAsync(context, cancellationToken);
                completed.Push(step);
                log.Add($"✔ {step.Name}");
            }
            catch (Exception ex)
            {
                log.Add($"✘ {step.Name}: {ex.Message}");
                while (completed.TryPop(out var done))
                {
                    await done.CompensateAsync(context, cancellationToken);
                    log.Add($"↺ compensated {done.Name}");
                }

                return new SagaResult(false, log, ex.Message);
            }
        }

        return new SagaResult(true, log, null);
    }
}

public sealed class InventoryService
{
    public Dictionary<string, int> Stock { get; } = new() { ["WIDGET"] = 10 };

    public void Reserve(string sku, int quantity)
    {
        if (Stock.GetValueOrDefault(sku) < quantity)
        {
            throw new InvalidOperationException($"insufficient stock for {sku}");
        }

        Stock[sku] -= quantity;
    }

    public void Release(string sku, int quantity) => Stock[sku] += quantity;
}

public sealed class PaymentService(decimal creditLimit)
{
    public decimal Charged { get; private set; }

    public string Charge(decimal amount)
    {
        if (Charged + amount > creditLimit)
        {
            throw new InvalidOperationException("payment declined");
        }

        Charged += amount;
        return $"PAY-{Guid.NewGuid():N}"[..12];
    }

    public void Refund(decimal amount) => Charged -= amount;
}

public sealed class ShippingService(bool available = true)
{
    public string Schedule(string orderId) =>
        available ? $"SHP-{orderId}" : throw new InvalidOperationException("no courier available");

    public void Cancel(string shipmentId)
    {
    }
}

public sealed class ReserveInventoryStep(InventoryService inventory) : ISagaStep<OrderContext>
{
    public string Name => "Reserve inventory";

    public Task ExecuteAsync(OrderContext context, CancellationToken cancellationToken)
    {
        inventory.Reserve(context.Sku, context.Quantity);
        return Task.CompletedTask;
    }

    public Task CompensateAsync(OrderContext context, CancellationToken cancellationToken)
    {
        inventory.Release(context.Sku, context.Quantity);
        return Task.CompletedTask;
    }
}

public sealed class ChargePaymentStep(PaymentService payments) : ISagaStep<OrderContext>
{
    public string Name => "Charge payment";

    public Task ExecuteAsync(OrderContext context, CancellationToken cancellationToken)
    {
        context.PaymentId = payments.Charge(context.Amount);
        return Task.CompletedTask;
    }

    public Task CompensateAsync(OrderContext context, CancellationToken cancellationToken)
    {
        payments.Refund(context.Amount);
        return Task.CompletedTask;
    }
}

public sealed class ScheduleShippingStep(ShippingService shipping) : ISagaStep<OrderContext>
{
    public string Name => "Schedule shipping";

    public Task ExecuteAsync(OrderContext context, CancellationToken cancellationToken)
    {
        context.ShipmentId = shipping.Schedule(context.OrderId);
        return Task.CompletedTask;
    }

    public Task CompensateAsync(OrderContext context, CancellationToken cancellationToken)
    {
        shipping.Cancel(context.ShipmentId!);
        return Task.CompletedTask;
    }
}

public sealed class SagaOrchestrationDemo : IPatternDemo
{
    public string Name => "Saga (Orchestration)";

    public PatternCategory Category => PatternCategory.Distributed;

    public bool IsGangOfFour => false;

    public string Intent => "Manage a distributed transaction as a sequence of local transactions coordinated by a central orchestrator, with compensations on failure.";

    public async Task RunAsync(TextWriter output, CancellationToken cancellationToken = default)
    {
        foreach (var (label, shippingAvailable) in new[] { ("Happy path", true), ("Shipping fails", false) })
        {
            var inventory = new InventoryService();
            var payments = new PaymentService(creditLimit: 1_000m);
            var saga = new SagaOrchestrator<OrderContext>(
            [
                new ReserveInventoryStep(inventory),
                new ChargePaymentStep(payments),
                new ScheduleShippingStep(new ShippingService(shippingAvailable)),
            ]);

            var result = await saga.RunAsync(new OrderContext("o-1", "WIDGET", 3, 150m), cancellationToken);
            output.WriteLine($"{label}: {(result.Succeeded ? "completed" : "rolled back")} -> {string.Join(" | ", result.Log)}");
            output.WriteLine($"  stock={inventory.Stock["WIDGET"]}, charged={payments.Charged}");
        }
    }
}

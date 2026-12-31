using System.Collections.Concurrent;
using DesignPatterns.Abstractions;

namespace DesignPatterns.Distributed.IdempotentConsumer;

public sealed record PaymentRequested(Guid MessageId, string AccountId, decimal Amount);

public interface IProcessedMessageStore
{
    bool TryBegin(Guid messageId);

    void Abandon(Guid messageId);
}

public sealed class InMemoryProcessedMessageStore : IProcessedMessageStore
{
    private readonly ConcurrentDictionary<Guid, byte> _seen = new();

    public bool TryBegin(Guid messageId) => _seen.TryAdd(messageId, 0);

    public void Abandon(Guid messageId) => _seen.TryRemove(messageId, out _);
}

/// <summary>
/// Wraps a handler so that a message delivered more than once (normal with at-least-once brokers)
/// only takes effect once. Failed messages are forgotten so a redelivery can retry them.
/// </summary>
public sealed class IdempotentConsumer<TMessage>(Func<TMessage, Guid> idOf, Func<TMessage, Task> handler, IProcessedMessageStore store)
{
    public int Duplicates { get; private set; }

    public async Task<bool> ConsumeAsync(TMessage message)
    {
        var id = idOf(message);
        if (!store.TryBegin(id))
        {
            Duplicates++;
            return false;
        }

        try
        {
            await handler(message);
            return true;
        }
        catch
        {
            store.Abandon(id);
            throw;
        }
    }
}

public sealed class IdempotentConsumerDemo : IPatternDemo
{
    public string Name => "Idempotent Consumer";

    public PatternCategory Category => PatternCategory.Distributed;

    public bool IsGangOfFour => false;

    public string Intent => "Make message handling safe to repeat by detecting and discarding duplicate deliveries.";

    public async Task RunAsync(TextWriter output, CancellationToken cancellationToken = default)
    {
        var balance = 100m;
        var consumer = new IdempotentConsumer<PaymentRequested>(
            m => m.MessageId,
            m =>
            {
                balance -= m.Amount;
                return Task.CompletedTask;
            },
            new InMemoryProcessedMessageStore());

        var payment = new PaymentRequested(Guid.NewGuid(), "acc-1", 30m);
        foreach (var delivery in new[] { payment, payment, payment })
        {
            output.WriteLine($"Delivery of {delivery.MessageId.ToString()[..8]}: {(await consumer.ConsumeAsync(delivery) ? "processed" : "duplicate skipped")}");
        }

        output.WriteLine($"Balance: {balance} (charged once), duplicates ignored: {consumer.Duplicates}");
    }
}

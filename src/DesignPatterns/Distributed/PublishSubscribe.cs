using System.Collections.Concurrent;
using DesignPatterns.Abstractions;

namespace DesignPatterns.Distributed.PublishSubscribe;

public sealed record Message(string Topic, string Payload, DateTimeOffset PublishedAt);

/// <summary>
/// Topic-based broker. Publishers and subscribers only know topic names, never each other.
/// </summary>
public sealed class MessageBroker
{
    private readonly ConcurrentDictionary<string, ConcurrentDictionary<Guid, Func<Message, Task>>> _topics = new(StringComparer.OrdinalIgnoreCase);

    public int SubscriberCount(string topic) => _topics.TryGetValue(topic, out var subs) ? subs.Count : 0;

    public IDisposable Subscribe(string topic, Func<Message, Task> handler)
    {
        var id = Guid.NewGuid();
        _topics.GetOrAdd(topic, _ => new()).TryAdd(id, handler);
        return new Subscription(() => _topics[topic].TryRemove(id, out _));
    }

    /// <summary>Delivers to every current subscriber concurrently; returns how many received it.</summary>
    public async Task<int> PublishAsync(string topic, string payload)
    {
        if (!_topics.TryGetValue(topic, out var subscribers) || subscribers.IsEmpty)
        {
            return 0;
        }

        var message = new Message(topic, payload, DateTimeOffset.UtcNow);
        var handlers = subscribers.Values.ToList();
        await Task.WhenAll(handlers.Select(h => h(message)));
        return handlers.Count;
    }

    private sealed class Subscription(Action unsubscribe) : IDisposable
    {
        private int _disposed;

        public void Dispose()
        {
            if (Interlocked.Exchange(ref _disposed, 1) == 0)
            {
                unsubscribe();
            }
        }
    }
}

public sealed class PublishSubscribeDemo : IPatternDemo
{
    public string Name => "Publish-Subscribe";

    public PatternCategory Category => PatternCategory.Distributed;

    public bool IsGangOfFour => false;

    public string Intent => "Let senders broadcast messages to topics without knowing which receivers, if any, are subscribed.";

    public async Task RunAsync(TextWriter output, CancellationToken cancellationToken = default)
    {
        var broker = new MessageBroker();
        var received = new ConcurrentQueue<string>();

        using var email = broker.Subscribe("order.shipped", m => { received.Enqueue($"email service <- {m.Payload}"); return Task.CompletedTask; });
        var analytics = broker.Subscribe("order.shipped", m => { received.Enqueue($"analytics     <- {m.Payload}"); return Task.CompletedTask; });
        using var billing = broker.Subscribe("invoice.created", m => { received.Enqueue($"billing       <- {m.Payload}"); return Task.CompletedTask; });

        output.WriteLine($"order.shipped #1 delivered to {await broker.PublishAsync("order.shipped", "order 1001")} subscriber(s)");
        analytics.Dispose();
        output.WriteLine($"order.shipped #2 delivered to {await broker.PublishAsync("order.shipped", "order 1002")} subscriber(s) (analytics unsubscribed)");
        output.WriteLine($"unknown.topic delivered to {await broker.PublishAsync("unknown.topic", "x")} subscriber(s)");
        foreach (var line in received.OrderBy(l => l, StringComparer.Ordinal))
        {
            output.WriteLine($"  {line}");
        }
    }
}

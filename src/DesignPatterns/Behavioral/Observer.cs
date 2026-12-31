using DesignPatterns.Abstractions;

namespace DesignPatterns.Behavioral;

public sealed record StockQuote(string Symbol, decimal Price);

/// <summary>Subject built on the BCL's <see cref="IObservable{T}"/> contract.</summary>
public sealed class StockTicker : IObservable<StockQuote>
{
    private readonly List<IObserver<StockQuote>> _observers = [];

    public int ObserverCount => _observers.Count;

    public IDisposable Subscribe(IObserver<StockQuote> observer)
    {
        _observers.Add(observer);
        return new Unsubscriber(_observers, observer);
    }

    public void Publish(StockQuote quote)
    {
        foreach (var observer in _observers.ToArray())
        {
            observer.OnNext(quote);
        }
    }

    public void Close()
    {
        foreach (var observer in _observers.ToArray())
        {
            observer.OnCompleted();
        }

        _observers.Clear();
    }

    private sealed class Unsubscriber(List<IObserver<StockQuote>> observers, IObserver<StockQuote> observer) : IDisposable
    {
        public void Dispose() => observers.Remove(observer);
    }
}

public sealed class PriceAlert(string symbol, decimal threshold) : IObserver<StockQuote>
{
    public List<string> Alerts { get; } = [];

    public void OnNext(StockQuote value)
    {
        if (value.Symbol == symbol && value.Price >= threshold)
        {
            Alerts.Add($"{value.Symbol} hit {value.Price}");
        }
    }

    public void OnError(Exception error) => Alerts.Add($"error: {error.Message}");

    public void OnCompleted() => Alerts.Add("feed closed");
}

public sealed class MovingAverage(int window) : IObserver<StockQuote>
{
    private readonly Queue<decimal> _prices = new();

    public decimal Value => _prices.Count == 0 ? 0 : _prices.Average();

    public void OnNext(StockQuote value)
    {
        _prices.Enqueue(value.Price);
        if (_prices.Count > window)
        {
            _prices.Dequeue();
        }
    }

    public void OnError(Exception error)
    {
    }

    public void OnCompleted()
    {
    }
}

public sealed class ObserverDemo : IPatternDemo
{
    public string Name => "Observer";

    public PatternCategory Category => PatternCategory.Behavioral;

    public bool IsGangOfFour => true;

    public string Intent => "Define a one-to-many dependency so that when one object changes state, all dependents are notified.";

    public Task RunAsync(TextWriter output, CancellationToken cancellationToken = default)
    {
        var ticker = new StockTicker();
        var alert = new PriceAlert("ACME", 105m);
        var average = new MovingAverage(window: 3);

        using (ticker.Subscribe(alert))
        using (ticker.Subscribe(average))
        {
            foreach (var price in new[] { 100m, 104m, 106m, 110m })
            {
                ticker.Publish(new StockQuote("ACME", price));
            }

            output.WriteLine($"Observers: {ticker.ObserverCount}; alerts: [{string.Join(", ", alert.Alerts)}]; 3-tick average: {average.Value:0.00}");
        }

        output.WriteLine($"After disposing subscriptions, observers: {ticker.ObserverCount}");
        return Task.CompletedTask;
    }
}

using DesignPatterns.Abstractions;

namespace DesignPatterns.Behavioral;

public sealed record Parcel(decimal WeightKg, int DistanceKm);

/// <summary>Strategy: a family of interchangeable algorithms.</summary>
public interface IShippingStrategy
{
    string Name { get; }

    decimal Calculate(Parcel parcel);
}

public sealed class StandardShipping : IShippingStrategy
{
    public string Name => "Standard";

    public decimal Calculate(Parcel parcel) => 4.99m + (parcel.WeightKg * 0.5m);
}

public sealed class ExpressShipping : IShippingStrategy
{
    public string Name => "Express";

    public decimal Calculate(Parcel parcel) => 9.99m + (parcel.WeightKg * 1.2m) + (parcel.DistanceKm * 0.01m);
}

public sealed class FreeShippingOverWeight(decimal maxFreeWeightKg, IShippingStrategy fallback) : IShippingStrategy
{
    public string Name => $"Free up to {maxFreeWeightKg}kg, else {fallback.Name}";

    public decimal Calculate(Parcel parcel) => parcel.WeightKg <= maxFreeWeightKg ? 0m : fallback.Calculate(parcel);
}

/// <summary>Context: holds a strategy and can switch it at runtime.</summary>
public sealed class ShippingCalculator(IShippingStrategy strategy)
{
    public IShippingStrategy Strategy { get; set; } = strategy;

    public decimal Quote(Parcel parcel) => Math.Round(Strategy.Calculate(parcel), 2);
}

public sealed class StrategyDemo : IPatternDemo
{
    public string Name => "Strategy";

    public PatternCategory Category => PatternCategory.Behavioral;

    public bool IsGangOfFour => true;

    public string Intent => "Define a family of algorithms, encapsulate each one, and make them interchangeable.";

    public Task RunAsync(TextWriter output, CancellationToken cancellationToken = default)
    {
        var parcel = new Parcel(WeightKg: 2.5m, DistanceKm: 300);
        var calculator = new ShippingCalculator(new StandardShipping());

        foreach (var strategy in new IShippingStrategy[] { new StandardShipping(), new ExpressShipping(), new FreeShippingOverWeight(5m, new StandardShipping()) })
        {
            calculator.Strategy = strategy;
            output.WriteLine($"{strategy.Name,-35} {calculator.Quote(parcel),8:C}");
        }

        return Task.CompletedTask;
    }
}

using DesignPatterns.Abstractions;

namespace DesignPatterns.Architectural.Cqrs;

public interface ICommand
{
}

public interface IQuery<TResult>
{
}

public interface ICommandHandler<in TCommand>
    where TCommand : ICommand
{
    void Handle(TCommand command);
}

public interface IQueryHandler<in TQuery, out TResult>
    where TQuery : IQuery<TResult>
{
    TResult Handle(TQuery query);
}

// Commands change state and return nothing; queries return data and change nothing.
public sealed record CreateProduct(Guid Id, string Name, decimal Price) : ICommand;

public sealed record ChangeProductPrice(Guid Id, decimal NewPrice) : ICommand;

public sealed record GetProductById(Guid Id) : IQuery<ProductView?>;

public sealed record GetProductsCheaperThan(decimal MaxPrice) : IQuery<IReadOnlyList<ProductView>>;

// Events published by the write side to keep the read side up to date.
public sealed record ProductCreated(Guid Id, string Name, decimal Price);

public sealed record ProductPriceChanged(Guid Id, decimal OldPrice, decimal NewPrice);

/// <summary>Read model: denormalised, query-shaped, never validated.</summary>
public sealed record ProductView(Guid Id, string Name, decimal Price, string PriceLabel, int PriceChanges);

/// <summary>Write model: enforces invariants. It is never queried directly by the UI.</summary>
internal sealed class Product(Guid id, string name, decimal price)
{
    public Guid Id { get; } = id;

    public string Name { get; } = name;

    public decimal Price { get; private set; } = price;

    public ProductPriceChanged ChangePrice(decimal newPrice)
    {
        if (newPrice <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(newPrice), "Price must be positive.");
        }

        var old = Price;
        Price = newPrice;
        return new ProductPriceChanged(Id, old, newPrice);
    }
}

public sealed class ProductCommandHandler(ProductProjection projection)
    : ICommandHandler<CreateProduct>, ICommandHandler<ChangeProductPrice>
{
    private readonly Dictionary<Guid, Product> _writeStore = [];

    public void Handle(CreateProduct command)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(command.Name);
        if (command.Price <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(command), "Price must be positive.");
        }

        if (!_writeStore.TryAdd(command.Id, new Product(command.Id, command.Name, command.Price)))
        {
            throw new InvalidOperationException($"Product {command.Id} already exists.");
        }

        projection.On(new ProductCreated(command.Id, command.Name, command.Price));
    }

    public void Handle(ChangeProductPrice command)
    {
        var product = _writeStore.TryGetValue(command.Id, out var p) ? p : throw new KeyNotFoundException($"Product {command.Id} not found.");
        projection.On(product.ChangePrice(command.NewPrice));
    }
}

/// <summary>Projection: turns write-side events into the read model.</summary>
public sealed class ProductProjection
{
    private readonly Dictionary<Guid, ProductView> _readStore = [];

    internal IReadOnlyCollection<ProductView> Views => _readStore.Values;

    public void On(ProductCreated e) => _readStore[e.Id] = new ProductView(e.Id, e.Name, e.Price, Label(e.Price), 0);

    public void On(ProductPriceChanged e)
    {
        var view = _readStore[e.Id];
        _readStore[e.Id] = view with { Price = e.NewPrice, PriceLabel = Label(e.NewPrice), PriceChanges = view.PriceChanges + 1 };
    }

    internal ProductView? Find(Guid id) => _readStore.GetValueOrDefault(id);

    private static string Label(decimal price) => price < 20 ? "budget" : price < 100 ? "standard" : "premium";
}

public sealed class ProductQueryHandler(ProductProjection projection)
    : IQueryHandler<GetProductById, ProductView?>, IQueryHandler<GetProductsCheaperThan, IReadOnlyList<ProductView>>
{
    public ProductView? Handle(GetProductById query) => projection.Find(query.Id);

    public IReadOnlyList<ProductView> Handle(GetProductsCheaperThan query) =>
        projection.Views.Where(v => v.Price < query.MaxPrice).OrderBy(v => v.Price).ToList();
}

public sealed class CqrsDemo : IPatternDemo
{
    public string Name => "CQRS";

    public PatternCategory Category => PatternCategory.Architectural;

    public bool IsGangOfFour => false;

    public string Intent => "Separate the model that changes state (commands) from the model that reads state (queries).";

    public Task RunAsync(TextWriter output, CancellationToken cancellationToken = default)
    {
        var projection = new ProductProjection();
        var commands = new ProductCommandHandler(projection);
        var queries = new ProductQueryHandler(projection);

        var keyboard = Guid.NewGuid();
        commands.Handle(new CreateProduct(keyboard, "Keyboard", 49.99m));
        commands.Handle(new CreateProduct(Guid.NewGuid(), "Mouse", 19.99m));
        commands.Handle(new CreateProduct(Guid.NewGuid(), "Monitor", 249m));
        commands.Handle(new ChangeProductPrice(keyboard, 15m));

        output.WriteLine($"Query by id: {queries.Handle(new GetProductById(keyboard))}");
        output.WriteLine($"Products under $50: {string.Join(", ", queries.Handle(new GetProductsCheaperThan(50m)).Select(v => $"{v.Name} ({v.PriceLabel})"))}");

        try
        {
            commands.Handle(new ChangeProductPrice(keyboard, -1m));
        }
        catch (ArgumentOutOfRangeException)
        {
            output.WriteLine("Write model rejected a negative price; read model untouched.");
        }

        return Task.CompletedTask;
    }
}

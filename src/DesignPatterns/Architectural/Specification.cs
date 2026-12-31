using System.Linq.Expressions;
using DesignPatterns.Abstractions;

namespace DesignPatterns.Architectural.Specification;

/// <summary>
/// A business rule expressed as an expression tree, so it can run in memory
/// (<see cref="IsSatisfiedBy"/>) or be translated by an IQueryable provider (<see cref="ToExpression"/>).
/// </summary>
public abstract class Specification<T>
{
    private Func<T, bool>? _compiled;

    public abstract Expression<Func<T, bool>> ToExpression();

    public bool IsSatisfiedBy(T candidate) => (_compiled ??= ToExpression().Compile())(candidate);

    public Specification<T> And(Specification<T> other) => new CombinedSpecification<T>(this, other, Expression.AndAlso);

    public Specification<T> Or(Specification<T> other) => new CombinedSpecification<T>(this, other, Expression.OrElse);

    public Specification<T> Not() => new NotSpecification<T>(this);
}

internal sealed class CombinedSpecification<T>(
    Specification<T> left,
    Specification<T> right,
    Func<Expression, Expression, BinaryExpression> combine) : Specification<T>
{
    public override Expression<Func<T, bool>> ToExpression()
    {
        var leftExpr = left.ToExpression();
        var rightExpr = right.ToExpression();
        var parameter = leftExpr.Parameters[0];
        var rightBody = new ParameterReplacer(rightExpr.Parameters[0], parameter).Visit(rightExpr.Body);
        return Expression.Lambda<Func<T, bool>>(combine(leftExpr.Body, rightBody), parameter);
    }
}

internal sealed class NotSpecification<T>(Specification<T> inner) : Specification<T>
{
    public override Expression<Func<T, bool>> ToExpression()
    {
        var expr = inner.ToExpression();
        return Expression.Lambda<Func<T, bool>>(Expression.Not(expr.Body), expr.Parameters);
    }
}

internal sealed class ParameterReplacer(ParameterExpression from, ParameterExpression to) : ExpressionVisitor
{
    protected override Expression VisitParameter(ParameterExpression node) => node == from ? to : base.VisitParameter(node);
}

public sealed record Product(string Name, string Category, decimal Price, int Stock);

public sealed class InStock : Specification<Product>
{
    public override Expression<Func<Product, bool>> ToExpression() => p => p.Stock > 0;
}

public sealed class InCategory(string category) : Specification<Product>
{
    public override Expression<Func<Product, bool>> ToExpression() => p => p.Category == category;
}

public sealed class PriceBelow(decimal max) : Specification<Product>
{
    public override Expression<Func<Product, bool>> ToExpression() => p => p.Price < max;
}

public sealed class SpecificationDemo : IPatternDemo
{
    public string Name => "Specification";

    public PatternCategory Category => PatternCategory.Architectural;

    public bool IsGangOfFour => false;

    public string Intent => "Encapsulate business rules as composable, reusable predicate objects.";

    public Task RunAsync(TextWriter output, CancellationToken cancellationToken = default)
    {
        Product[] catalog =
        [
            new("Laptop", "Electronics", 999m, 3),
            new("Headphones", "Electronics", 79m, 0),
            new("Charger", "Electronics", 25m, 10),
            new("Novel", "Books", 15m, 4),
        ];

        var affordableElectronicsInStock = new InCategory("Electronics").And(new PriceBelow(100m)).And(new InStock());
        output.WriteLine($"Rule: {affordableElectronicsInStock.ToExpression()}");
        output.WriteLine($"In memory:   {string.Join(", ", catalog.Where(affordableElectronicsInStock.IsSatisfiedBy).Select(p => p.Name))}");
        output.WriteLine($"IQueryable:  {string.Join(", ", catalog.AsQueryable().Where(affordableElectronicsInStock.ToExpression()).Select(p => p.Name))}");
        output.WriteLine($"Out of stock: {string.Join(", ", catalog.Where(new InStock().Not().IsSatisfiedBy).Select(p => p.Name))}");
        return Task.CompletedTask;
    }
}

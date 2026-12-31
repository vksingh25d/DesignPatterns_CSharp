using System.Globalization;
using DesignPatterns.Abstractions;

namespace DesignPatterns.Behavioral;

/// <summary>Abstract expression of a tiny arithmetic language.</summary>
public interface IExpression
{
    decimal Interpret(IReadOnlyDictionary<string, decimal> context);
}

public sealed record NumberExpression(decimal Value) : IExpression
{
    public decimal Interpret(IReadOnlyDictionary<string, decimal> context) => Value;
}

public sealed record VariableExpression(string Name) : IExpression
{
    public decimal Interpret(IReadOnlyDictionary<string, decimal> context) =>
        context.TryGetValue(Name, out var value) ? value : throw new KeyNotFoundException($"Variable '{Name}' is not defined.");
}

public sealed record BinaryExpression(char Operator, IExpression Left, IExpression Right) : IExpression
{
    public decimal Interpret(IReadOnlyDictionary<string, decimal> context)
    {
        var left = Left.Interpret(context);
        var right = Right.Interpret(context);
        return Operator switch
        {
            '+' => left + right,
            '-' => left - right,
            '*' => left * right,
            '/' => left / right,
            _ => throw new NotSupportedException($"Operator '{Operator}' is not supported."),
        };
    }
}

/// <summary>Parses Reverse Polish Notation (e.g. "price qty * 5 -") into an expression tree.</summary>
public static class RpnParser
{
    public static IExpression Parse(string source)
    {
        var stack = new Stack<IExpression>();
        foreach (var token in source.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            if (token.Length == 1 && "+-*/".Contains(token[0], StringComparison.Ordinal))
            {
                if (stack.Count < 2)
                {
                    throw new FormatException($"Operator '{token}' needs two operands.");
                }

                var right = stack.Pop();
                var left = stack.Pop();
                stack.Push(new BinaryExpression(token[0], left, right));
            }
            else if (decimal.TryParse(token, NumberStyles.Number, CultureInfo.InvariantCulture, out var number))
            {
                stack.Push(new NumberExpression(number));
            }
            else
            {
                stack.Push(new VariableExpression(token));
            }
        }

        return stack.Count == 1 ? stack.Pop() : throw new FormatException("Expression is incomplete.");
    }
}

public sealed class InterpreterDemo : IPatternDemo
{
    public string Name => "Interpreter";

    public PatternCategory Category => PatternCategory.Behavioral;

    public bool IsGangOfFour => true;

    public string Intent => "Define a grammar for a simple language and an interpreter that evaluates sentences in it.";

    public Task RunAsync(TextWriter output, CancellationToken cancellationToken = default)
    {
        const string rule = "price qty * discount -";
        var expression = RpnParser.Parse(rule);
        var context = new Dictionary<string, decimal> { ["price"] = 19.99m, ["qty"] = 3, ["discount"] = 5 };

        output.WriteLine($"Rule:   {rule}");
        output.WriteLine($"Tree:   {expression}");
        output.WriteLine($"Result: {expression.Interpret(context)} (price=19.99, qty=3, discount=5)");
        return Task.CompletedTask;
    }
}

namespace DesignPatterns.Abstractions;

/// <summary>
/// A runnable, self-describing example of a design pattern.
/// </summary>
public interface IPatternDemo
{
    string Name { get; }

    PatternCategory Category { get; }

    /// <summary>True for the 23 patterns catalogued by the "Gang of Four" book.</summary>
    bool IsGangOfFour { get; }

    /// <summary>One-sentence intent of the pattern.</summary>
    string Intent { get; }

    Task RunAsync(TextWriter output, CancellationToken cancellationToken = default);
}

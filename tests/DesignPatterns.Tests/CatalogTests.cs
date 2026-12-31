using DesignPatterns.Abstractions;

namespace DesignPatterns.Tests;

public class CatalogTests
{
    public static TheoryData<string> PatternNames()
    {
        var data = new TheoryData<string>();
        foreach (var demo in PatternCatalog.All)
        {
            data.Add(demo.Name);
        }

        return data;
    }

    [Fact]
    public void Catalog_contains_all_23_gang_of_four_patterns()
    {
        string[] gof =
        [
            "Abstract Factory", "Builder", "Factory Method", "Prototype", "Singleton",
            "Adapter", "Bridge", "Composite", "Decorator", "Facade", "Flyweight", "Proxy",
            "Chain of Responsibility", "Command", "Interpreter", "Iterator", "Mediator", "Memento",
            "Observer", "State", "Strategy", "Template Method", "Visitor",
        ];

        var catalogued = PatternCatalog.All.Where(d => d.IsGangOfFour).Select(d => d.Name).ToList();

        Assert.Equal(gof.Order(), catalogued.Order());
    }

    [Theory]
    [InlineData("CQRS")]
    [InlineData("Saga (Orchestration)")]
    [InlineData("Saga (Choreography)")]
    [InlineData("Circuit Breaker")]
    [InlineData("Event Sourcing")]
    [InlineData("Transactional Outbox")]
    public void Catalog_contains_requested_non_gof_patterns(string name) =>
        Assert.NotNull(PatternCatalog.Find(name));

    [Fact]
    public void Every_category_has_patterns_and_names_are_unique()
    {
        Assert.All(Enum.GetValues<PatternCategory>(), c => Assert.Contains(PatternCatalog.All, d => d.Category == c));
        Assert.Equal(PatternCatalog.All.Count, PatternCatalog.All.Select(d => d.Name).Distinct().Count());
    }

    [Theory]
    [InlineData("circuit-breaker", "Circuit Breaker")]
    [InlineData("chainofresponsibility", "Chain of Responsibility")]
    [InlineData("saga orchestration", "Saga (Orchestration)")]
    public void Find_ignores_case_and_punctuation(string query, string expected) =>
        Assert.Equal(expected, PatternCatalog.Find(query)?.Name);

    [Theory]
    [MemberData(nameof(PatternNames))]
    public async Task Every_demo_runs_and_writes_output(string name)
    {
        var demo = PatternCatalog.Find(name)!;
        using var output = new StringWriter();

        await demo.RunAsync(output);

        Assert.False(string.IsNullOrWhiteSpace(demo.Intent));
        Assert.False(string.IsNullOrWhiteSpace(output.ToString()));
    }
}

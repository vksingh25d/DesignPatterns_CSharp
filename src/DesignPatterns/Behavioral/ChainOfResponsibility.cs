using DesignPatterns.Abstractions;

namespace DesignPatterns.Behavioral;

public sealed record ExpenseClaim(string Employee, decimal Amount, string Purpose);

public sealed record ApprovalDecision(bool Approved, string DecidedBy);

/// <summary>Handler: either handles the request or passes it to the next handler in the chain.</summary>
public abstract class Approver(string role, decimal limit)
{
    private Approver? _next;

    public string Role { get; } = role;

    public decimal Limit { get; } = limit;

    public Approver SetNext(Approver next)
    {
        _next = next;
        return next;
    }

    public ApprovalDecision Handle(ExpenseClaim claim)
    {
        if (claim.Amount <= Limit)
        {
            return new ApprovalDecision(true, Role);
        }

        return _next?.Handle(claim) ?? new ApprovalDecision(false, "Nobody (exceeds every limit)");
    }
}

public sealed class TeamLead() : Approver("Team Lead", 1_000m);

public sealed class DepartmentManager() : Approver("Department Manager", 10_000m);

public sealed class FinanceDirector() : Approver("Finance Director", 100_000m);

public sealed class ChainOfResponsibilityDemo : IPatternDemo
{
    public string Name => "Chain of Responsibility";

    public PatternCategory Category => PatternCategory.Behavioral;

    public bool IsGangOfFour => true;

    public string Intent => "Pass a request along a chain of handlers until one of them handles it.";

    public Task RunAsync(TextWriter output, CancellationToken cancellationToken = default)
    {
        var chain = new TeamLead();
        chain.SetNext(new DepartmentManager()).SetNext(new FinanceDirector());

        foreach (var amount in new[] { 250m, 7_500m, 60_000m, 250_000m })
        {
            var decision = chain.Handle(new ExpenseClaim("bob", amount, "travel"));
            output.WriteLine($"{amount,10:C0} -> {(decision.Approved ? "approved" : "rejected")} by {decision.DecidedBy}");
        }

        return Task.CompletedTask;
    }
}

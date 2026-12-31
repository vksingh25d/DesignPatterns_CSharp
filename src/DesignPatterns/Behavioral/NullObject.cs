using DesignPatterns.Abstractions;

namespace DesignPatterns.Behavioral;

public interface IAuditLog
{
    void Record(string entry);
}

public sealed class InMemoryAuditLog : IAuditLog
{
    public List<string> Entries { get; } = [];

    public void Record(string entry) => Entries.Add(entry);
}

/// <summary>Null object: a do-nothing implementation that removes the need for null checks.</summary>
public sealed class NullAuditLog : IAuditLog
{
    public static readonly NullAuditLog Instance = new();

    private NullAuditLog()
    {
    }

    public void Record(string entry)
    {
    }
}

public sealed class FundsTransferService(IAuditLog? auditLog = null)
{
    private readonly IAuditLog _auditLog = auditLog ?? NullAuditLog.Instance;

    public decimal Transfer(decimal balance, decimal amount)
    {
        if (amount > balance)
        {
            _auditLog.Record($"rejected transfer of {amount}");
            throw new InvalidOperationException("Insufficient funds.");
        }

        _auditLog.Record($"transferred {amount}");
        return balance - amount;
    }
}

public sealed class NullObjectDemo : IPatternDemo
{
    public string Name => "Null Object";

    public PatternCategory Category => PatternCategory.Behavioral;

    public bool IsGangOfFour => false;

    public string Intent => "Provide a do-nothing object with the expected interface instead of using null references.";

    public Task RunAsync(TextWriter output, CancellationToken cancellationToken = default)
    {
        var log = new InMemoryAuditLog();
        var audited = new FundsTransferService(log);
        var unaudited = new FundsTransferService();

        output.WriteLine($"Audited service: balance {audited.Transfer(100m, 30m)}, log=[{string.Join(", ", log.Entries)}]");
        output.WriteLine($"Unaudited service: balance {unaudited.Transfer(100m, 30m)} (NullAuditLog absorbed the call, no null checks)");
        return Task.CompletedTask;
    }
}

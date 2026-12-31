using DesignPatterns.Abstractions;

namespace DesignPatterns.Architectural.EventSourcing;

public abstract record AccountEvent(Guid AccountId);

public sealed record AccountOpened(Guid AccountId, string Owner) : AccountEvent(AccountId);

public sealed record MoneyDeposited(Guid AccountId, decimal Amount) : AccountEvent(AccountId);

public sealed record MoneyWithdrawn(Guid AccountId, decimal Amount) : AccountEvent(AccountId);

public sealed class ConcurrencyException(string message) : Exception(message);

/// <summary>Aggregate whose state is derived entirely from its events.</summary>
public sealed class BankAccount
{
    private readonly List<AccountEvent> _uncommitted = [];

    private BankAccount()
    {
    }

    public Guid Id { get; private set; }

    public string Owner { get; private set; } = string.Empty;

    public decimal Balance { get; private set; }

    /// <summary>Number of events applied so far (used for optimistic concurrency).</summary>
    public int Version { get; private set; }

    public IReadOnlyList<AccountEvent> UncommittedEvents => _uncommitted;

    public static BankAccount Open(Guid id, string owner)
    {
        var account = new BankAccount();
        account.Raise(new AccountOpened(id, owner));
        return account;
    }

    public static BankAccount Rehydrate(IEnumerable<AccountEvent> history)
    {
        var account = new BankAccount();
        foreach (var e in history)
        {
            account.Apply(e);
        }

        return account;
    }

    public void Deposit(decimal amount)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(amount);
        Raise(new MoneyDeposited(Id, amount));
    }

    public void Withdraw(decimal amount)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(amount);
        if (amount > Balance)
        {
            throw new InvalidOperationException("Insufficient funds.");
        }

        Raise(new MoneyWithdrawn(Id, amount));
    }

    internal void MarkCommitted() => _uncommitted.Clear();

    private void Raise(AccountEvent e)
    {
        Apply(e);
        _uncommitted.Add(e);
    }

    private void Apply(AccountEvent e)
    {
        switch (e)
        {
            case AccountOpened opened:
                Id = opened.AccountId;
                Owner = opened.Owner;
                break;
            case MoneyDeposited deposited:
                Balance += deposited.Amount;
                break;
            case MoneyWithdrawn withdrawn:
                Balance -= withdrawn.Amount;
                break;
        }

        Version++;
    }
}

/// <summary>Append-only event store with optimistic concurrency per stream.</summary>
public sealed class InMemoryEventStore
{
    private readonly Dictionary<Guid, List<AccountEvent>> _streams = [];
    private readonly object _gate = new();

    public void Append(Guid streamId, IReadOnlyCollection<AccountEvent> events, int expectedVersion)
    {
        lock (_gate)
        {
            var stream = _streams.TryGetValue(streamId, out var s) ? s : _streams[streamId] = [];
            if (stream.Count != expectedVersion)
            {
                throw new ConcurrencyException($"Stream {streamId} is at version {stream.Count}, expected {expectedVersion}.");
            }

            stream.AddRange(events);
        }
    }

    public IReadOnlyList<AccountEvent> Load(Guid streamId, int? upToVersion = null)
    {
        lock (_gate)
        {
            var stream = _streams.TryGetValue(streamId, out var s) ? s : [];
            return stream.Take(upToVersion ?? stream.Count).ToList();
        }
    }
}

public sealed class BankAccountRepository(InMemoryEventStore store)
{
    public void Save(BankAccount account)
    {
        var expected = account.Version - account.UncommittedEvents.Count;
        store.Append(account.Id, account.UncommittedEvents, expected);
        account.MarkCommitted();
    }

    public BankAccount Load(Guid id, int? upToVersion = null)
    {
        var history = store.Load(id, upToVersion);
        return history.Count == 0 ? throw new KeyNotFoundException($"Account {id} not found.") : BankAccount.Rehydrate(history);
    }
}

public sealed class EventSourcingDemo : IPatternDemo
{
    public string Name => "Event Sourcing";

    public PatternCategory Category => PatternCategory.Architectural;

    public bool IsGangOfFour => false;

    public string Intent => "Persist state as an append-only sequence of events and rebuild current state by replaying them.";

    public Task RunAsync(TextWriter output, CancellationToken cancellationToken = default)
    {
        var store = new InMemoryEventStore();
        var repository = new BankAccountRepository(store);

        var account = BankAccount.Open(Guid.NewGuid(), "Alice");
        account.Deposit(100m);
        account.Withdraw(30m);
        repository.Save(account);

        var reloaded = repository.Load(account.Id);
        reloaded.Deposit(50m);
        repository.Save(reloaded);

        output.WriteLine("Event stream:");
        foreach (var e in store.Load(account.Id))
        {
            output.WriteLine($"  {e.GetType().Name}");
        }

        output.WriteLine($"Current balance (replayed): {repository.Load(account.Id).Balance}");
        output.WriteLine($"Balance as of version 3 (time travel): {repository.Load(account.Id, upToVersion: 3).Balance}");

        var stale = repository.Load(account.Id, upToVersion: 3);
        stale.Deposit(1m);
        try
        {
            repository.Save(stale);
        }
        catch (ConcurrencyException ex)
        {
            output.WriteLine($"Stale write rejected: {ex.Message}");
        }

        return Task.CompletedTask;
    }
}

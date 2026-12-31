using DesignPatterns.Abstractions;

namespace DesignPatterns.Behavioral;

public interface IChatMediator
{
    void Join(ChatParticipant participant);

    void Broadcast(ChatParticipant sender, string message);

    void SendDirect(ChatParticipant sender, string recipientName, string message);
}

/// <summary>Colleague: talks only to the mediator, never directly to other participants.</summary>
public sealed class ChatParticipant(string name)
{
    private IChatMediator? _room;

    public string Name { get; } = name;

    public List<string> Inbox { get; } = [];

    internal void JoinedRoom(IChatMediator room) => _room = room;

    public void Say(string message) => Room.Broadcast(this, message);

    public void Whisper(string recipient, string message) => Room.SendDirect(this, recipient, message);

    internal void Receive(string from, string message) => Inbox.Add($"{from}: {message}");

    private IChatMediator Room => _room ?? throw new InvalidOperationException($"{Name} has not joined a room.");
}

/// <summary>Concrete mediator: owns the routing rules between colleagues.</summary>
public sealed class ChatRoom : IChatMediator
{
    private readonly Dictionary<string, ChatParticipant> _participants = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> _muted = new(StringComparer.OrdinalIgnoreCase);

    public void Join(ChatParticipant participant)
    {
        _participants[participant.Name] = participant;
        participant.JoinedRoom(this);
    }

    public void Mute(string name) => _muted.Add(name);

    public void Broadcast(ChatParticipant sender, string message)
    {
        if (_muted.Contains(sender.Name))
        {
            return;
        }

        foreach (var participant in _participants.Values.Where(p => p != sender))
        {
            participant.Receive(sender.Name, message);
        }
    }

    public void SendDirect(ChatParticipant sender, string recipientName, string message)
    {
        if (_participants.TryGetValue(recipientName, out var recipient))
        {
            recipient.Receive($"{sender.Name} (private)", message);
        }
    }
}

public sealed class MediatorDemo : IPatternDemo
{
    public string Name => "Mediator";

    public PatternCategory Category => PatternCategory.Behavioral;

    public bool IsGangOfFour => true;

    public string Intent => "Define an object that encapsulates how a set of objects interact, promoting loose coupling.";

    public Task RunAsync(TextWriter output, CancellationToken cancellationToken = default)
    {
        var room = new ChatRoom();
        var alice = new ChatParticipant("Alice");
        var bob = new ChatParticipant("Bob");
        var carol = new ChatParticipant("Carol");
        room.Join(alice);
        room.Join(bob);
        room.Join(carol);

        alice.Say("Stand-up in 5 minutes");
        bob.Whisper("Alice", "Running late");
        room.Mute("Carol");
        carol.Say("Can anyone hear me?");

        foreach (var p in new[] { alice, bob, carol })
        {
            output.WriteLine($"{p.Name}'s inbox: [{string.Join("; ", p.Inbox)}]");
        }

        return Task.CompletedTask;
    }
}

using System.Text;
using DesignPatterns.Abstractions;

namespace DesignPatterns.Behavioral;

/// <summary>Receiver.</summary>
public sealed class TextDocument
{
    private readonly StringBuilder _text = new();

    public string Text => _text.ToString();

    internal void Insert(int position, string value) => _text.Insert(position, value);

    internal void Remove(int position, int length) => _text.Remove(position, length);
}

public interface IUndoableCommand
{
    string Description { get; }

    void Execute();

    void Undo();
}

public sealed class AppendTextCommand(TextDocument document, string text) : IUndoableCommand
{
    private int _position;

    public string Description => $"append '{text}'";

    public void Execute()
    {
        _position = document.Text.Length;
        document.Insert(_position, text);
    }

    public void Undo() => document.Remove(_position, text.Length);
}

public sealed class DeleteTextCommand(TextDocument document, int position, int length) : IUndoableCommand
{
    private string _deleted = string.Empty;

    public string Description => $"delete {length} chars at {position}";

    public void Execute()
    {
        _deleted = document.Text.Substring(position, length);
        document.Remove(position, length);
    }

    public void Undo() => document.Insert(position, _deleted);
}

/// <summary>Invoker: executes commands and keeps history for undo/redo.</summary>
public sealed class CommandManager
{
    private readonly Stack<IUndoableCommand> _undo = new();
    private readonly Stack<IUndoableCommand> _redo = new();

    public bool CanUndo => _undo.Count > 0;

    public bool CanRedo => _redo.Count > 0;

    public void Execute(IUndoableCommand command)
    {
        command.Execute();
        _undo.Push(command);
        _redo.Clear();
    }

    public void Undo()
    {
        if (_undo.TryPop(out var command))
        {
            command.Undo();
            _redo.Push(command);
        }
    }

    public void Redo()
    {
        if (_redo.TryPop(out var command))
        {
            command.Execute();
            _undo.Push(command);
        }
    }
}

public sealed class CommandDemo : IPatternDemo
{
    public string Name => "Command";

    public PatternCategory Category => PatternCategory.Behavioral;

    public bool IsGangOfFour => true;

    public string Intent => "Encapsulate a request as an object, allowing queuing, logging and undoable operations.";

    public Task RunAsync(TextWriter output, CancellationToken cancellationToken = default)
    {
        var document = new TextDocument();
        var manager = new CommandManager();

        manager.Execute(new AppendTextCommand(document, "Hello"));
        manager.Execute(new AppendTextCommand(document, ", world"));
        manager.Execute(new DeleteTextCommand(document, 0, 5));
        output.WriteLine($"After 3 commands: '{document.Text}'");

        manager.Undo();
        output.WriteLine($"Undo:             '{document.Text}'");
        manager.Undo();
        output.WriteLine($"Undo:             '{document.Text}'");
        manager.Redo();
        output.WriteLine($"Redo:             '{document.Text}'");
        return Task.CompletedTask;
    }
}

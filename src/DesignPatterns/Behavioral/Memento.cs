using DesignPatterns.Abstractions;

namespace DesignPatterns.Behavioral;

/// <summary>Memento: an opaque, immutable snapshot of the originator's state.</summary>
public sealed class EditorMemento
{
    internal EditorMemento(string content, int cursor, DateTimeOffset savedAt)
    {
        Content = content;
        Cursor = cursor;
        SavedAt = savedAt;
    }

    public DateTimeOffset SavedAt { get; }

    internal string Content { get; }

    internal int Cursor { get; }
}

/// <summary>Originator: creates mementos of its own state and restores from them.</summary>
public sealed class TextEditor
{
    public string Content { get; private set; } = string.Empty;

    public int Cursor { get; private set; }

    public void Type(string text)
    {
        Content = Content.Insert(Cursor, text);
        Cursor += text.Length;
    }

    public EditorMemento Save() => new(Content, Cursor, DateTimeOffset.UtcNow);

    public void Restore(EditorMemento memento)
    {
        Content = memento.Content;
        Cursor = memento.Cursor;
    }
}

/// <summary>Caretaker: stores mementos but never inspects them.</summary>
public sealed class EditorHistory(TextEditor editor)
{
    private readonly Stack<EditorMemento> _snapshots = new();

    public int Count => _snapshots.Count;

    public void Checkpoint() => _snapshots.Push(editor.Save());

    public bool Undo()
    {
        if (!_snapshots.TryPop(out var memento))
        {
            return false;
        }

        editor.Restore(memento);
        return true;
    }
}

public sealed class MementoDemo : IPatternDemo
{
    public string Name => "Memento";

    public PatternCategory Category => PatternCategory.Behavioral;

    public bool IsGangOfFour => true;

    public string Intent => "Capture and externalise an object's internal state so it can be restored later, without violating encapsulation.";

    public Task RunAsync(TextWriter output, CancellationToken cancellationToken = default)
    {
        var editor = new TextEditor();
        var history = new EditorHistory(editor);

        editor.Type("Dear team,");
        history.Checkpoint();
        editor.Type(" the release is delayed.");
        history.Checkpoint();
        editor.Type(" Sorry!!!");
        output.WriteLine($"Current:  '{editor.Content}'");

        history.Undo();
        output.WriteLine($"Undo 1:   '{editor.Content}'");
        history.Undo();
        output.WriteLine($"Undo 2:   '{editor.Content}' (cursor={editor.Cursor})");
        return Task.CompletedTask;
    }
}

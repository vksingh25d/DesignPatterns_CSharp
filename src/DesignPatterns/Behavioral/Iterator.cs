using System.Collections;
using DesignPatterns.Abstractions;

namespace DesignPatterns.Behavioral;

public sealed record Song(string Title, string Artist);

/// <summary>Aggregate. It exposes several traversals without exposing its internal array.</summary>
public sealed class Playlist : IEnumerable<Song>
{
    private Song[] _songs = [];

    public int Count => _songs.Length;

    public void Add(Song song) => _songs = [.. _songs, song];

    /// <summary>Default traversal, used by foreach.</summary>
    public IEnumerator<Song> GetEnumerator() => new PlaylistIterator(_songs);

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    /// <summary>Alternative traversal implemented with a C# iterator block.</summary>
    public IEnumerable<Song> Reversed()
    {
        for (var i = _songs.Length - 1; i >= 0; i--)
        {
            yield return _songs[i];
        }
    }

    /// <summary>Alternative traversal: deterministic shuffle for a given seed.</summary>
    public IEnumerable<Song> Shuffled(int seed)
    {
        var order = Enumerable.Range(0, _songs.Length).ToArray();
        new Random(seed).Shuffle(order);
        foreach (var index in order)
        {
            yield return _songs[index];
        }
    }

    /// <summary>Explicit iterator object holding the traversal state.</summary>
    private sealed class PlaylistIterator(Song[] songs) : IEnumerator<Song>
    {
        private int _index = -1;

        public Song Current => _index >= 0 && _index < songs.Length ? songs[_index] : throw new InvalidOperationException();

        object IEnumerator.Current => Current;

        public bool MoveNext() => ++_index < songs.Length;

        public void Reset() => _index = -1;

        public void Dispose()
        {
        }
    }
}

public sealed class IteratorDemo : IPatternDemo
{
    public string Name => "Iterator";

    public PatternCategory Category => PatternCategory.Behavioral;

    public bool IsGangOfFour => true;

    public string Intent => "Access the elements of an aggregate sequentially without exposing its underlying representation.";

    public Task RunAsync(TextWriter output, CancellationToken cancellationToken = default)
    {
        var playlist = new Playlist();
        playlist.Add(new Song("Intro", "A"));
        playlist.Add(new Song("Verse", "B"));
        playlist.Add(new Song("Chorus", "C"));
        playlist.Add(new Song("Outro", "D"));

        output.WriteLine($"In order: {string.Join(", ", playlist.Select(s => s.Title))}");
        output.WriteLine($"Reversed: {string.Join(", ", playlist.Reversed().Select(s => s.Title))}");
        output.WriteLine($"Shuffled: {string.Join(", ", playlist.Shuffled(seed: 7).Select(s => s.Title))}");
        return Task.CompletedTask;
    }
}

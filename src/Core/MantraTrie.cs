namespace AstraShesha.Core;

/// <summary>
/// Prefix Tree (Trie) resolving mantra syllable sequences (1-4) in O(L) time.
/// </summary>
public sealed class MantraTrie
{
    private sealed class Node
    {
        public Dictionary<int, Node> Children { get; } = new();
        public AstraDefinition? Match { get; set; }
    }

    private readonly Node _root = new();

    public void Insert(AstraDefinition astra)
    {
        var current = _root;
        foreach (int syllable in astra.Sequence)
        {
            if (!current.Children.TryGetValue(syllable, out var next))
            {
                next = new Node();
                current.Children[syllable] = next;
            }
            current = next;
        }
        current.Match = astra;
    }

    public static MantraTrie FromRegistry(AstraRegistry registry)
    {
        var trie = new MantraTrie();
        foreach (var astra in registry.Astras)
        {
            trie.Insert(astra);
        }
        return trie;
    }

    /// <summary>
    /// Exact sequence lookup in O(L).
    /// </summary>
    public AstraDefinition? MatchExact(ReadOnlySpan<int> sequence)
    {
        var current = _root;
        foreach (int s in sequence)
        {
            if (!current.Children.TryGetValue(s, out var next))
                return null;
            current = next;
        }
        return current.Match;
    }

    /// <summary>
    /// Finds the longest suffix of the active ring buffer matching a valid Astra mantra.
    /// Allows players to recover cleanly from a mistyped syllable.
    /// </summary>
    public AstraDefinition? MatchBestSuffix(ReadOnlySpan<int> buffer)
    {
        for (int start = 0; start < buffer.Length; start++)
        {
            var match = MatchExact(buffer[start..]);
            if (match is not null)
                return match;
        }
        return null;
    }
}

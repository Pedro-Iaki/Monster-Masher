using Chimera.Core.Common;

namespace Chimera.Core.Fusion;

/// <summary>Syllable blends of parent names (D-027), e.g. Minotaur + Archer Imp -> "Minimp".</summary>
public static class NameGenerator
{
    private const string Vowels = "aeiouy";

    public static string Blend(string a, string b, Rng rng)
    {
        var left = Head(FirstWord(a), rng);
        var right = Tail(LastWord(b), rng);
        var name = (left + right).ToLowerInvariant();
        return name.Length == 0 ? "Chimera" : char.ToUpperInvariant(name[0]) + name[1..];
    }

    private static string FirstWord(string s) => s.Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? s;
    private static string LastWord(string s) => s.Split(' ', StringSplitOptions.RemoveEmptyEntries).LastOrDefault() ?? s;

    /// <summary>Cut after the first vowel group past a random minimum length.</summary>
    private static string Head(string w, Rng rng)
    {
        if (w.Length <= 3) return w;
        var min = rng.IntInclusive(2, Math.Max(2, w.Length / 2));
        for (var i = min; i < w.Length; i++)
            if (Vowels.Contains(char.ToLowerInvariant(w[i - 1])) && !Vowels.Contains(char.ToLowerInvariant(w[i]))) return w[..i];
        return w[..min];
    }

    private static string Tail(string w, Rng rng)
    {
        if (w.Length <= 3) return w;
        var start = rng.IntInclusive(1, Math.Max(1, w.Length / 2));
        for (var i = start; i > 0; i--)
            if (!Vowels.Contains(char.ToLowerInvariant(w[i - 1])) && Vowels.Contains(char.ToLowerInvariant(w[i]))) return w[(i - 1)..];
        return w[start..];
    }
}

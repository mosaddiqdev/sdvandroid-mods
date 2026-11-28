using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace ChestPocket;

/// <summary>Text matching for the search box. Knows nothing about the game, so it can be tested on its own.</summary>
internal static class Search
{
    /// <param name="Rank">0: the storage itself matched; 1: an item's name; 2: only an item's category.</param>
    /// <param name="Items">Positions of the matching items.</param>
    /// <param name="Count">How many of the matching items there are, counting stacks.</param>
    internal record Result(int Rank, HashSet<int> Items, int Count);

    /// <summary>Lower case, no accents or apostrophes, punctuation as spaces.</summary>
    public static string Normalize(string text)
    {
        var result = new StringBuilder();
        foreach (char c in text.ToLowerInvariant().Normalize(NormalizationForm.FormD))
        {
            if (c is >= '̀' and <= 'ͯ' or '\'' or '’')
                continue;
            result.Append(char.IsPunctuation(c) || char.IsWhiteSpace(c) ? ' ' : c);
        }
        return result.ToString().Normalize(NormalizationForm.FormC);
    }

    public static string[] Words(string query) => Normalize(query).Split(' ', StringSplitOptions.RemoveEmptyEntries);

    /// <summary>Match one storage. Every word must be found, in any order, in an item or in the storage's own text.</summary>
    /// <param name="words">From <see cref="Words"/>.</param>
    /// <param name="storage">The storage's name, place and group.</param>
    /// <param name="fuzzy">Allow small spelling mistakes.</param>
    public static Result? Match(string[] words, string storage, IReadOnlyList<(string Name, string Category, int Count)> items, bool fuzzy)
    {
        if (words.Length == 0)
            return null;

        storage = Normalize(storage);
        bool storageHit = words.All(word => Has(storage, word, fuzzy));
        var found = new HashSet<int>();
        int count = 0;
        bool byName = false;
        for (int i = 0; i < items.Count; i++)
        {
            string name = Normalize(items[i].Name), category = Normalize(items[i].Category);
            bool own = false, named = false, all = true;
            foreach (string word in words)
            {
                bool inName = Has(name, word, fuzzy), inCategory = Has(category, word, fuzzy);
                named |= inName;
                own |= inName || inCategory;
                all &= inName || inCategory || Has(storage, word, fuzzy);
            }
            if (!all || !own)
                continue;

            found.Add(i);
            count += items[i].Count;
            byName |= named;
        }

        if (!storageHit && found.Count == 0)
            return null;
        return new Result(storageHit ? 0 : byName ? 1 : 2, found, count);
    }

    private static bool Has(string text, string word, bool fuzzy)
    {
        if (text.Contains(word, StringComparison.Ordinal))
            return true;
        if (!fuzzy || word.Length < 4)
            return false;

        int allowed = word.Length >= 7 ? 2 : 1;
        return text.Split(' ', StringSplitOptions.RemoveEmptyEntries).Any(part =>
            Distance(word, part) <= allowed
            || (part.Length > word.Length && Distance(word, part[..word.Length]) <= allowed));   // a typo in a half-typed word
    }

    /// <summary>Edits needed to turn one word into another; swapping two neighbours counts as one.</summary>
    private static int Distance(string a, string b)
    {
        var d = new int[a.Length + 1, b.Length + 1];
        for (int i = 0; i <= a.Length; i++)
            d[i, 0] = i;
        for (int j = 0; j <= b.Length; j++)
            d[0, j] = j;
        for (int i = 1; i <= a.Length; i++)
        {
            for (int j = 1; j <= b.Length; j++)
            {
                int cost = a[i - 1] == b[j - 1] ? 0 : 1;
                d[i, j] = Math.Min(Math.Min(d[i - 1, j] + 1, d[i, j - 1] + 1), d[i - 1, j - 1] + cost);
                if (i > 1 && j > 1 && a[i - 1] == b[j - 2] && a[i - 2] == b[j - 1])
                    d[i, j] = Math.Min(d[i, j], d[i - 2, j - 2] + 1);
            }
        }
        return d[a.Length, b.Length];
    }
}

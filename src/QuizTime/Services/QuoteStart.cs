namespace QuizTime.Services;

/// <summary>Works out how much of a quote must be shown to identify it among a set of quotes.</summary>
public static class QuoteStart
{
    /// <summary>
    /// The fewest leading words of <paramref name="quotes"/>[<paramref name="index"/>] that no other quote
    /// also starts with (ignoring case and punctuation). If every word is needed, that is the word count.
    /// </summary>
    public static int WordsNeeded(IReadOnlyList<string> quotes, int index)
    {
        var words = Normalized(quotes[index]);
        var others = quotes.Where((_, i) => i != index).Select(Normalized).ToList();

        for (var k = 1; k < words.Length; k++)
        {
            var unique = !others.Any(o => o.Length >= k && o.Take(k).SequenceEqual(words.Take(k)));
            if (unique) return k;
        }
        return words.Length;
    }

    private static string[] Normalized(string quote)
        => quote.Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Select(QuoteChecker.Normalize)
            .ToArray();
}

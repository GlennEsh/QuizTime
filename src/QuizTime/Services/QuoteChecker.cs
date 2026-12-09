using System.Text;
using QuizTime.Models;

namespace QuizTime.Services;

public enum QuoteStatus { InProgress, Mistake, Finished }

/// <summary>Details of the word where the quoter went wrong.</summary>
/// <param name="Verse">The verse being quoted.</param>
/// <param name="TokenIndex">Index (in the verse's whitespace-separated words) of the word that was expected.</param>
/// <param name="Said">What the recognizer heard instead.</param>
public record QuoteMistake(VerseRef Verse, int TokenIndex, string Said);

/// <summary>
/// Follows a spoken quotation of consecutive verses, word by word, and reports the first mistake.
/// Matching is forgiving: punctuation and case are ignored, small speech-recognition slips are
/// tolerated, and words the recognizer splits or joins ("us-ward" / "us ward") still match.
/// </summary>
public class QuoteChecker
{
    private sealed record Expected(string Norm, int TokenIndex);

    private sealed class VerseWords(VerseRef verse)
    {
        public VerseRef Verse { get; } = verse;
        public string[] Tokens { get; } = verse.Text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        public List<Expected> Words { get; } = [];
    }

    // Only skipped when they don't match the expected word, so a verse that really says "ah" still works.
    private static readonly HashSet<string> Fillers =
    [
        "um", "umm", "ummm", "uh", "uhh", "uhm", "uhhh", "er", "err", "erm", "ah", "ahh", "eh", "ehh",
        "hm", "hmm", "hmmm", "mm", "mmm", "mhm", "huh",
    ];

    private readonly List<VerseWords> _verses;
    private int _session = -1;
    private int _consumed; // spoken words already handled in the current recognition session

    public QuoteChecker(IEnumerable<VerseRef> verses)
    {
        _verses = verses.Select(v =>
        {
            var vw = new VerseWords(v);
            for (var i = 0; i < vw.Tokens.Length; i++)
            {
                var n = Normalize(vw.Tokens[i]);
                if (n.Length > 0) vw.Words.Add(new Expected(n, i));
            }
            return vw;
        }).Where(v => v.Words.Count > 0).ToList();
    }

    public int VerseCount => _verses.Count;

    /// <summary>Index of the verse currently being quoted (equals VerseCount when finished).</summary>
    public int VerseIndex { get; private set; }

    /// <summary>Number of expected words already quoted correctly in the current verse.</summary>
    public int WordIndex { get; private set; }

    public QuoteMistake? Mistake { get; private set; }

    public QuoteStatus Status { get; private set; } = QuoteStatus.InProgress;

    public VerseRef? CurrentVerse => VerseIndex < _verses.Count ? _verses[VerseIndex].Verse : null;

    /// <summary>Words of the current verse as displayed (with punctuation), for rendering.</summary>
    public string[] CurrentTokens => VerseIndex < _verses.Count ? _verses[VerseIndex].Tokens : [];

    /// <summary>Resume at the start of the verse where the mistake happened.</summary>
    public void RestartVerse()
    {
        WordIndex = 0;
        Mistake = null;
        Status = QuoteStatus.InProgress;
        _session = -1; // the recognizer is restarted, so its transcript starts over
    }

    /// <summary>
    /// Feed the full transcript of one recognition session so far. Interim results are checked more
    /// cautiously than final ones, because the recognizer may still revise its last words.
    /// </summary>
    public QuoteStatus Feed(int session, string transcript, bool isFinal)
    {
        if (Status != QuoteStatus.InProgress) return Status;

        if (session != _session)
        {
            _session = session;
            _consumed = 0;
        }

        var spoken = transcript.Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Select(Normalize).Where(w => w.Length > 0).ToArray();

        var i = _consumed;
        while (i < spoken.Length && Status == QuoteStatus.InProgress)
        {
            var verse = _verses[VerseIndex];
            if (TryMatch(spoken, i, verse.Words, WordIndex, out var usedSpoken, out var usedExpected))
            {
                i += usedSpoken;
                _consumed = i;
                WordIndex += usedExpected;
                if (WordIndex >= verse.Words.Count)
                {
                    VerseIndex++;
                    WordIndex = 0;
                    if (VerseIndex >= _verses.Count) Status = QuoteStatus.Finished;
                }
                continue;
            }

            // Hesitation sounds ("umm") are not part of the verse and are not mistakes.
            if (Fillers.Contains(spoken[i]))
            {
                i++;
                _consumed = i;
                continue;
            }

            // Don't judge the last couple of words of an interim result: they may still change.
            if (!isFinal && i >= spoken.Length - 2) break;

            Mistake = new QuoteMistake(verse.Verse, verse.Words[WordIndex].TokenIndex, spoken[i]);
            Status = QuoteStatus.Mistake;
        }

        return Status;
    }

    private static bool TryMatch(string[] spoken, int i, List<Expected> expected, int p,
        out int usedSpoken, out int usedExpected)
    {
        var e = expected[p].Norm;

        if (WordsMatch(spoken[i], e)) { usedSpoken = 1; usedExpected = 1; return true; }

        // Recognizer split one word in two: "fellow citizens" for "fellowcitizens".
        if (i + 1 < spoken.Length && WordsMatch(spoken[i] + spoken[i + 1], e))
        {
            usedSpoken = 2; usedExpected = 1; return true;
        }

        // Recognizer joined two words: "usward" for "us-ward" written as two tokens.
        if (p + 1 < expected.Count && WordsMatch(spoken[i], e + expected[p + 1].Norm))
        {
            usedSpoken = 1; usedExpected = 2; return true;
        }

        usedSpoken = usedExpected = 0;
        return false;
    }

    private static bool WordsMatch(string a, string b)
    {
        if (a == b || Homophones.Same(a, b)) return true;
        var longest = Math.Max(a.Length, b.Length);
        var allowed = longest >= 8 ? 2 : longest >= 4 ? 1 : 0;
        return allowed > 0 && Math.Abs(a.Length - b.Length) <= allowed && Distance(a, b) <= allowed;
    }

    private static int Distance(string a, string b)
    {
        var prev = new int[b.Length + 1];
        var cur = new int[b.Length + 1];
        for (var j = 0; j <= b.Length; j++) prev[j] = j;
        for (var i = 1; i <= a.Length; i++)
        {
            cur[0] = i;
            for (var j = 1; j <= b.Length; j++)
            {
                var cost = a[i - 1] == b[j - 1] ? 0 : 1;
                cur[j] = Math.Min(Math.Min(cur[j - 1] + 1, prev[j] + 1), prev[j - 1] + cost);
            }
            (prev, cur) = (cur, prev);
        }
        return prev[b.Length];
    }

    /// <summary>Lower-case letters and digits only (drops punctuation, apostrophes and hyphens).</summary>
    public static string Normalize(string word)
    {
        var sb = new StringBuilder(word.Length);
        foreach (var ch in word)
            if (char.IsLetterOrDigit(ch)) sb.Append(char.ToLowerInvariant(ch));
        return sb.ToString();
    }
}

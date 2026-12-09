using System.Net.Http.Json;
using QuizTime.Models;

namespace QuizTime.Services;

public class PassageService(HttpClient http)
{
    private List<Book>? _books;
    private List<FinishVerseEntry>? _finishVerse;
    private List<ClueWordEntry>? _clueWords;
    private List<SituationEntry>? _situations;

    public async Task<IReadOnlyList<Book>> GetBooksAsync()
        => _books ??= await http.GetFromJsonAsync<List<Book>>("data/passages.json") ?? [];

    /// <summary>
    /// Finish-this-verse cards for the selected chapters: the front is the opening phrase,
    /// the back is the rest of the verse.
    /// </summary>
    public async Task<List<Card>> GetFinishVerseCardsAsync(ISet<ChapterKey> chapters)
    {
        _finishVerse ??= await http.GetFromJsonAsync<List<FinishVerseEntry>>("data/FTV.json") ?? [];
        var verses = (await GetVersesAsync(chapters))
            .ToDictionary(v => (v.Book, v.Chapter, v.Verse));

        var cards = new List<Card>();
        foreach (var e in _finishVerse)
        {
            if (!verses.TryGetValue((e.Book, e.Chapter, e.Verse), out var verse)) continue;
            cards.Add(new Card(e.Phrase + " …", RestOfVerse(verse.Text, e.Phrase), verse.Reference));
        }
        return cards;
    }

    /// <summary>
    /// Clue-word cards for the selected chapters: the front is the word, the back is the verse
    /// that contains it, labelled with its reference.
    /// </summary>
    public async Task<List<Card>> GetClueWordCardsAsync(ISet<ChapterKey> chapters)
    {
        _clueWords ??= await http.GetFromJsonAsync<List<ClueWordEntry>>("data/ClueWord.json") ?? [];
        var verses = (await GetVersesAsync(chapters)).ToDictionary(v => (v.Book, v.Chapter, v.Verse));

        return _clueWords
            .Where(e => verses.ContainsKey((e.Book, e.Chapter, e.Verse)))
            .Select(e =>
            {
                var verse = verses[(e.Book, e.Chapter, e.Verse)];
                return new Card(e.Word, verse.Text, verse.Reference, Highlight: e.Word);
            })
            .ToList();
    }

    /// <summary>
    /// Situation-question cards for the selected chapters. The front is the start of the quote plus the
    /// kinds of question to answer; the back is the full quote and the answers. Only questions that
    /// apply to a quote are included.
    /// </summary>
    public async Task<List<Card>> GetSituationCardsAsync(ISet<ChapterKey> chapters)
    {
        _situations ??= await http.GetFromJsonAsync<List<SituationEntry>>("data/situation.json") ?? [];

        // Uniqueness is judged against every quote, so the prompt doesn't depend on the chapters chosen.
        var allQuotes = _situations.Select(s => s.Quote).ToList();

        return _situations
            .Select((e, index) => (e, index))
            .Where(x => chapters.Contains(new ChapterKey(x.e.Book, x.e.Chapter)))
            .Select(x =>
            {
                var (e, index) = x;
                var asks = new List<string>();
                var answers = new List<(string, string)>();
                void Add(string question, string? answer)
                {
                    if (string.IsNullOrWhiteSpace(answer)) return;
                    asks.Add(question);
                    answers.Add((question, answer));
                }

                Add("Who said it?", e.Who);
                Add("To whom?", e.To);
                Add("In reply to what quote?", e.InReplyTo);
                Add("What was the reply?", e.Reply);
                Add("Where?", e.Where);
                Add("When?", e.When);

                var words = e.Quote.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                // Show just enough words to tell this quote apart from all the others.
                var shown = QuoteStart.WordsNeeded(allQuotes, index);
                var start = string.Join(' ', words.Take(shown)) + (shown < words.Length ? " …" : "");

                return new Card(start, e.Quote, $"{e.Book} {e.Chapter}:{e.Verse} – {start}", asks, answers);
            })
            .ToList();
    }

    // Drop as many leading words as the phrase has, so punctuation differences don't matter.
    private static string RestOfVerse(string text, string phrase)
    {
        var count = phrase.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length;
        var words = text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return string.Join(' ', words.Skip(count));
    }

    /// <summary>All verses in the selected chapters.</summary>
    public async Task<List<VerseRef>> GetVersesAsync(ISet<ChapterKey> chapters)
    {
        var books = await GetBooksAsync();
        return books
            .SelectMany(b => b.Chapters
                .Where(c => chapters.Contains(new ChapterKey(b.Name, c.Number)))
                .SelectMany(c => c.Verses.Select(v => new VerseRef(b.Name, c.Number, v.Number, v.Text))))
            .ToList();
    }
}

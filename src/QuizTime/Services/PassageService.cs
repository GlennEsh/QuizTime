using System.Net.Http.Json;
using QuizTime.Models;

namespace QuizTime.Services;

public class PassageService(HttpClient http)
{
    private List<Book>? _books;
    private List<FinishVerseEntry>? _finishVerse;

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

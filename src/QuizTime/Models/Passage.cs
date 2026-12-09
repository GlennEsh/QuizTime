namespace QuizTime.Models;

public class Book
{
    public string Name { get; set; } = "";
    public List<Chapter> Chapters { get; set; } = [];
}

public class Chapter
{
    public int Number { get; set; }
    public List<Verse> Verses { get; set; } = [];
}

public class Verse
{
    public int Number { get; set; }
    public string Text { get; set; } = "";
}

/// <summary>Identifies one chapter of one book.</summary>
public record ChapterKey(string Book, int Chapter);

/// <summary>A verse together with the book and chapter it came from.</summary>
public record VerseRef(string Book, int Chapter, int Verse, string Text)
{
    public string Reference => $"{Book} {Chapter}:{Verse}";
}

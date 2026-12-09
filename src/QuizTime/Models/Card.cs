namespace QuizTime.Models;

/// <summary>One prompt in a flashcard-style exercise.</summary>
/// <param name="Front">What the user is shown first.</param>
/// <param name="Back">What is revealed when the user presses space.</param>
/// <param name="Label">Short name for the card, used in the summary (e.g. the verse reference).</param>
public record Card(string Front, string Back, string Label);

/// <summary>One entry in FTV.json: a verse start that uniquely identifies its verse.</summary>
public class FinishVerseEntry
{
    public string Phrase { get; set; } = "";
    public string Book { get; set; } = "";
    public int Chapter { get; set; }
    public int Verse { get; set; }
}

public static class Describe
{
    /// <summary>"Ephesians 1, 2; Ruth 3" style summary of a chapter selection.</summary>
    public static string Chapters(IEnumerable<ChapterKey> keys)
        => string.Join("; ", keys
            .GroupBy(k => k.Book)
            .Select(g => $"{g.Key} {string.Join(", ", g.Select(k => k.Chapter).Order())}"));
}

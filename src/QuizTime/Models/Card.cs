namespace QuizTime.Models;

/// <summary>One prompt in a flashcard-style exercise.</summary>
/// <param name="Front">What the user is shown first.</param>
/// <param name="Back">What is revealed when the user presses space.</param>
/// <param name="Label">Short name for the card, used in the summary (e.g. the verse reference).</param>
/// <param name="Asks">Optional list of questions shown with the front (e.g. "Who said it?").</param>
/// <param name="Answers">Optional question/answer pairs revealed with the back.</param>
/// <param name="Highlight">Optional word to highlight in the back text (e.g. the clue word).</param>
public record Card(
    string Front,
    string Back,
    string Label,
    IReadOnlyList<string>? Asks = null,
    IReadOnlyList<(string Question, string Answer)>? Answers = null,
    string? Highlight = null);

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

/// <summary>One entry in ClueWord.json: a word that appears in only one verse of the passage.</summary>
public class ClueWordEntry
{
    public string Word { get; set; } = "";
    public string Book { get; set; } = "";
    public int Chapter { get; set; }
    public int Verse { get; set; }
}

/// <summary>One entry in situation.json: a quote from Ruth and the facts about it. Missing fields don't apply.</summary>
public class SituationEntry
{
    public string Quote { get; set; } = "";
    public string Book { get; set; } = "";
    public int Chapter { get; set; }
    public int Verse { get; set; }
    public string? Who { get; set; }
    public string? To { get; set; }
    public string? InReplyTo { get; set; }
    public string? Reply { get; set; }
    public string? Where { get; set; }
    public string? When { get; set; }
}

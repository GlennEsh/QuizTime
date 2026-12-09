using QuizTime.Models;
using QuizTime.Services;

namespace QuizTime.Tests;

public class QuoteStartTests
{
    private static readonly string[] Quotes =
    [
        "The LORD be with you.",
        "The LORD bless thee.",
        "Who art thou?",
        "Who art thou, my daughter?",
        "Go, my daughter.",
        "Go not empty unto thy mother in law.",
    ];

    [Theory]
    [InlineData(0, 3)] // The LORD be
    [InlineData(1, 3)] // The LORD bless
    [InlineData(3, 4)] // Who art thou my
    [InlineData(4, 2)] // Go my
    [InlineData(5, 2)] // Go not
    public void Shows_only_as_many_words_as_needed(int index, int expected)
        => Assert.Equal(expected, QuoteStart.WordsNeeded(Quotes, index));

    [Fact]
    public void A_quote_that_is_the_start_of_another_needs_all_its_words()
        => Assert.Equal(3, QuoteStart.WordsNeeded(Quotes, 2));
}

public class QuoteCheckerTests
{
    private static VerseRef V(int n, string text) => new("Ephesians", 2, n, text);

    private static QuoteChecker Checker() => new([
        V(8, "For by grace are ye saved through faith; and that not of yourselves: it is the gift of God:"),
        V(9, "Not of works, lest any man should boast."),
    ]);

    [Fact]
    public void Correct_quote_ignores_punctuation_and_case()
    {
        var c = Checker();
        var s = c.Feed(1, "for BY grace are ye saved through faith and that not of yourselves it is the gift of god", true);
        Assert.Equal(QuoteStatus.InProgress, s);
        Assert.Equal(1, c.VerseIndex);
        Assert.Equal(0, c.WordIndex);
    }

    [Fact]
    public void Whole_passage_finishes()
    {
        var c = Checker();
        c.Feed(1, "for by grace are ye saved through faith and that not of yourselves it is the gift of god not of works lest any man should boast", true);
        Assert.Equal(QuoteStatus.Finished, c.Status);
    }

    [Fact]
    public void Wrong_word_is_reported_with_position()
    {
        var c = Checker();
        var s = c.Feed(1, "for by grace are you saved through faith and that not of yourselves", true);
        Assert.Equal(QuoteStatus.Mistake, s);
        Assert.Equal("Ephesians 2:8", c.Mistake!.Verse.Reference);
        Assert.Equal("ye", c.CurrentTokens[c.Mistake.TokenIndex]);
        Assert.Equal("you", c.Mistake.Said);
    }

    [Fact]
    public void Skipped_word_is_a_mistake()
    {
        var c = Checker();
        var s = c.Feed(1, "for by grace ye saved through faith", true);
        Assert.Equal(QuoteStatus.Mistake, s);
        Assert.Equal("are", c.CurrentTokens[c.Mistake!.TokenIndex]);
    }

    [Fact]
    public void Small_recognition_slip_is_tolerated()
    {
        var c = Checker();
        // "saved" heard as "save", "yourselves" as "yourselve"
        var s = c.Feed(1, "for by grace are ye save through faith and that not of yourselve", true);
        Assert.Equal(QuoteStatus.InProgress, s);
        Assert.Equal(13, c.WordIndex);
    }

    [Fact]
    public void Words_that_sound_the_same_are_accepted()
    {
        var c = new QuoteChecker([V(1, "Hear, ye children, the instruction of a father, and attend to know understanding.")]);
        // "hear" heard as "here", "to" as "two", "know" as "no"
        var s = c.Feed(1, "here ye children the instruction of a father and attend two no understanding", true);
        Assert.Equal(QuoteStatus.Finished, s);
    }

    [Fact]
    public void Filler_words_are_ignored()
    {
        var c = Checker();
        var s = c.Feed(1, "umm for by uh grace are ye hmm saved through faith and that not of yourselves it is the gift of god um not of works lest any man should boast", true);
        Assert.Equal(QuoteStatus.Finished, s);
    }

    [Fact]
    public void Filler_does_not_hide_a_real_mistake()
    {
        var c = Checker();
        Assert.Equal(QuoteStatus.Mistake, c.Feed(1, "for by um grace are you saved", true));
    }

    [Fact]
    public void Different_sounding_words_are_still_mistakes()
    {
        var c = new QuoteChecker([V(1, "Hear, ye children, the instruction")]);
        Assert.Equal(QuoteStatus.Mistake, c.Feed(1, "hear ye chilly the instruction", true));
    }

    [Fact]
    public void Split_and_joined_words_match()
    {
        var c = new QuoteChecker([V(19, "Now therefore ye are no more strangers and foreigners, but fellowcitizens with the saints")]);
        var s = c.Feed(1, "now therefore ye are no more strangers and foreigners but fellow citizens with the saints", true);
        Assert.Equal(QuoteStatus.Finished, s);

        var c2 = new QuoteChecker([V(1, "He is us ward ready")]);
        Assert.Equal(QuoteStatus.Finished, c2.Feed(1, "he is usward ready", true));
    }

    [Fact]
    public void Interim_results_wait_on_the_last_words()
    {
        var c = Checker();
        // The last two spoken words might still be revised, so a mismatch there is not judged yet.
        var s = c.Feed(1, "for by grace are ye saved through faith and that nat", false);
        Assert.Equal(QuoteStatus.InProgress, s);
        // Once the recognizer firms up, matching continues without re-reading earlier words.
        s = c.Feed(1, "for by grace are ye saved through faith and that not of yourselves it is", false);
        Assert.Equal(QuoteStatus.InProgress, s);
        Assert.Equal(QuoteStatus.InProgress, c.Feed(1, "for by grace are ye saved through faith and that not of yourselves it is the gift of god", true));
        Assert.Equal(1, c.VerseIndex);
    }

    [Fact]
    public void Interim_mistake_is_reported_once_it_is_not_in_the_last_two_words()
    {
        var c = Checker();
        var s = c.Feed(1, "for by grace are you saved through faith", false);
        Assert.Equal(QuoteStatus.Mistake, s);
    }

    [Fact]
    public void New_recognition_session_starts_counting_from_zero()
    {
        var c = Checker();
        c.Feed(1, "for by grace are ye", true);
        // The recognizer was restarted: its transcript begins fresh with the next words.
        var s = c.Feed(2, "saved through faith and that not of yourselves it is the gift of god", true);
        Assert.Equal(QuoteStatus.InProgress, s);
        Assert.Equal(1, c.VerseIndex);
    }

    [Fact]
    public void RestartVerse_resumes_from_the_start_of_the_verse()
    {
        var c = Checker();
        c.Feed(1, "for by grace are you saved", true);
        Assert.Equal(QuoteStatus.Mistake, c.Status);

        c.RestartVerse();
        Assert.Equal(QuoteStatus.InProgress, c.Status);
        Assert.Equal(0, c.WordIndex);
        Assert.Equal(QuoteStatus.InProgress,
            c.Feed(2, "for by grace are ye saved through faith and that not of yourselves it is the gift of god", true));
        Assert.Equal(1, c.VerseIndex);
    }
}

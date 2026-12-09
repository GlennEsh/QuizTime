namespace QuizTime.Services;

/// <summary>
/// Words that sound the same. Speech recognition hears the sound, not the spelling, so "hear"
/// and "here" must count as the same word when checking a spoken quotation.
/// </summary>
public static class Homophones
{
    // Each line is one group of words (normalized: lower case, letters only) that sound alike.
    private static readonly string[] Groups =
    [
        "hear here", "to too two", "for four fore", "no know", "new knew", "one won", "son sun",
        "sea see", "there their theyre", "by buy bye", "our hour", "right write rite wright",
        "whole hole", "wait weight", "waste waist", "pray prey", "peace piece", "meat meet mete",
        "heal heel heell", "heard herd", "bare bear", "bread bred", "break brake", "cite site sight",
        "dear deer", "dew due", "die dye", "fair fare", "feat feet", "flour flower", "hair hare",
        "higher hire", "him hymn", "hoarse horse", "idle idol", "incite insight", "knight night",
        "knows nose", "mail male", "main mane", "moan mown", "morn mourn", "none nun", "oar or ore",
        "pail pale", "pain pane", "pair pare pear", "plain plane", "praise prays preys",
        "principal principle", "rain reign rein", "raise rays raze", "read reed", "real reel",
        "rest wrest", "road rode rowed", "role roll", "root route", "rose rows", "rung wrung",
        "sail sale", "scene seen", "seam seem", "sew so sow", "sole soul", "some sum", "stair stare",
        "stake steak", "steal steel", "suite sweet", "tail tale", "tea tee", "throne thrown",
        "tide tied", "toe tow", "vain vein vane", "wail whale", "war wore", "ware wear where",
        "way weigh whey", "weak week", "weather whether", "which witch", "wine whine", "wood would",
        "yoke yolk", "you ewe yew", "aloud allowed", "altar alter", "ate eight", "bow bough",
        "cell sell", "cent scent sent", "coarse course", "council counsel", "creak creek",
        "current currant", "doe dough", "faint feint", "foul fowl", "gate gait", "grate great",
        "groan grown", "guessed guest", "hall haul", "holy wholly", "knead need", "knot not",
        "lessen lesson", "loan lone", "made maid", "manner manor", "mist missed", "might mite",
        "patience patients", "peak peek", "peal peel", "ring wring", "serf surf", "shear sheer",
        "straight strait", "symbol cymbal", "tacks tax", "taught taut", "tense tents", "toad towed",
        "vale veil", "wade weighed", "waive wave", "bold bowled", "bored board", "born borne",
        "chased chaste", "choir quire", "chord cord", "flee flea", "fur fir", "isle aisle",
        "lie lye", "nay neigh", "rye wry", "seas sees seize", "sighs size", "tire tyre",
        "whither wither", "ode owed", "rapped rapt wrapped", "lo low", "ail ale", "sword soared",
    ];

    private static readonly Dictionary<string, int> GroupOf = Build();

    private static Dictionary<string, int> Build()
    {
        var map = new Dictionary<string, int>();
        for (var g = 0; g < Groups.Length; g++)
            foreach (var w in Groups[g].Split(' '))
                map[w] = g;
        return map;
    }

    public static bool Same(string a, string b)
        => GroupOf.TryGetValue(a, out var ga) && GroupOf.TryGetValue(b, out var gb) && ga == gb;
}

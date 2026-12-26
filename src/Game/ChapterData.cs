using System.Text.Json;
using System.Text.Json.Serialization;

namespace AstraShesha.Game;

public sealed record DialogueLine(
    [property: JsonPropertyName("speaker")] string Speaker,
    [property: JsonPropertyName("text")] string Text
);

public sealed record StoryChoice(
    [property: JsonPropertyName("label")] string Label,
    [property: JsonPropertyName("dharma")] int Dharma,
    [property: JsonPropertyName("adharma")] int Adharma,
    [property: JsonPropertyName("tapasya")] int Tapasya,
    [property: JsonPropertyName("reply")] string Reply
);

public sealed record ChapterDef(
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("index")] int Index,
    [property: JsonPropertyName("title")] string Title,
    [property: JsonPropertyName("subtitle")] string Subtitle,
    [property: JsonPropertyName("bossName")] string BossName,
    [property: JsonPropertyName("bossModel")] string BossModel,
    [property: JsonPropertyName("bossMaxHp")] double BossMaxHp,
    [property: JsonPropertyName("bossTier")] int BossTier,
    [property: JsonPropertyName("mechanic")] string Mechanic,
    [property: JsonPropertyName("recommendedHint")] string RecommendedHint,
    [property: JsonPropertyName("loadout")] string[] Loadout,
    [property: JsonPropertyName("awakensAyudhas")] string[] AwakensAyudhas,
    [property: JsonPropertyName("skyColor")] string SkyColor,
    [property: JsonPropertyName("fogColor")] string FogColor,
    [property: JsonPropertyName("groundColor")] string GroundColor,
    [property: JsonPropertyName("sunColor")] string SunColor,
    [property: JsonPropertyName("introLines")] List<DialogueLine> IntroLines,
    [property: JsonPropertyName("choicePrompt")] string ChoicePrompt,
    [property: JsonPropertyName("choiceA")] StoryChoice ChoiceA,
    [property: JsonPropertyName("choiceB")] StoryChoice ChoiceB
);

public sealed record ChaptersRoot(
    [property: JsonPropertyName("chapters")] List<ChapterDef> Chapters
);

public static class ChapterLoader
{
    public static List<ChapterDef> LoadFromFile(string path)
    {
        var json = File.ReadAllText(path);
        var root = JsonSerializer.Deserialize<ChaptersRoot>(json)
                   ?? throw new InvalidDataException("Failed to deserialize chapters.json");
        return root.Chapters;
    }
}

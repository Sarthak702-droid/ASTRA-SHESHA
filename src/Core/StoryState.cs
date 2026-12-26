namespace AstraShesha.Core;

public enum EndingType
{
    MahaSamhara,
    WardenOfAsh,
    ShunyaDevisGrace
}

/// <summary>
/// Tracks Dharma / Karma choices, awakened Shakti Ayudhas, and secret ending eligibility.
/// Mirrors variables inside narrative/main.ink.
/// </summary>
public sealed class StoryState
{
    public int Dharma { get; private set; }
    public int ShaktiAwakened { get; private set; }
    public int AdharmaStrikes { get; private set; }

    public bool CanUnlockShunyaEnding => AdharmaStrikes == 0 && ShaktiAwakened >= 7;

    public void RecordDharmaChoice(int delta) => Dharma += delta;
    public void RecordShaktiAwakened(int count = 1) => ShaktiAwakened += Math.Max(0, count);
    public void SyncShaktiAwakened(int total) => ShaktiAwakened = Math.Max(ShaktiAwakened, total);

    public void RecordAstraCast(AstraDefinition astra, bool againstWeakerFoe)
    {
        if (astra.Tier == 3 && againstWeakerFoe)
        {
            AdharmaStrikes++;
        }
    }

    public EndingType ResolveEnding(bool seizedPashupatastra, bool choseRestraint)
    {
        if (choseRestraint && CanUnlockShunyaEnding)
            return EndingType.ShunyaDevisGrace;
        if (seizedPashupatastra)
            return EndingType.WardenOfAsh;
        return EndingType.MahaSamhara;
    }
}

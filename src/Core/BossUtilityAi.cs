namespace AstraShesha.Core;

public sealed record BossWorldState(
    string? PlayerActiveAstraId,
    double PlayerDistance,
    double BossHpFraction,
    double WorldStability,
    bool PlayerSurrendered
);

public sealed record UtilityActionScore(string AstraId, double Score);

/// <summary>
/// Dynamic Boss Utility AI: U(a) = Σ w_i * f_i(world_state).
/// Prioritizes true mythological counters (e.g. Varunastra vs player Agneyastra).
/// </summary>
public sealed class BossUtilityAi
{
    private readonly AstraRegistry _registry;

    public BossUtilityAi(AstraRegistry registry)
    {
        _registry = registry;
    }

    public UtilityActionScore ChooseBestAction(IReadOnlyList<string> bossLoadout, BossWorldState state)
    {
        if (bossLoadout.Count == 0)
            throw new ArgumentException("Boss loadout cannot be empty", nameof(bossLoadout));

        UtilityActionScore best = new(bossLoadout[0], double.NegativeInfinity);

        foreach (string id in bossLoadout)
        {
            var astra = _registry.GetAstra(id);
            if (astra is null) continue;

            double counterFactor = (!string.IsNullOrEmpty(state.PlayerActiveAstraId) &&
                                    _registry.IsCounter(id, state.PlayerActiveAstraId))
                ? 1.0
                : 0.1;

            double distanceFactor = state.PlayerDistance > 12.0 ? 0.8 : 0.4;
            double desperationFactor = 1.0 - Math.Clamp(state.BossHpFraction, 0.0, 1.0);
            double restraintFactor = state.PlayerSurrendered && id.Equals("narayanastra", StringComparison.OrdinalIgnoreCase)
                ? -2.0
                : 0.0;
            double stabilitySafety = astra.Tier == 3 && state.WorldStability < 25.0 ? -0.5 : 0.0;

            double utility =
                0.55 * counterFactor +
                0.15 * distanceFactor +
                0.20 * desperationFactor +
                0.10 * (astra.Power / 100.0) +
                restraintFactor +
                stabilitySafety;

            if (utility > best.Score)
            {
                best = new UtilityActionScore(id, utility);
            }
        }

        return best;
    }
}

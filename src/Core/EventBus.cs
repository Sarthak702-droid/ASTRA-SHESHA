namespace AstraShesha.Core;

public readonly record struct RecallCommand(double TimestampSeconds, string Reason);
public readonly record struct AstraCastEvent(AstraDefinition Astra, bool WasAgainstWeakerFoe);
public readonly record struct StabilityChangedEvent(double Stability, double Delta, bool ClashActive);

/// <summary>
/// Zero-dependency event bus decoupling input, combat, audio, UI, and narrative layers.
/// </summary>
public sealed class EventBus
{
    public event Action<RecallCommand>? OnRecallCommand;
    public event Action<AstraDefinition?>? OnMantraArmed;
    public event Action<AstraCastEvent>? OnAstraCast;
    public event Action<AyudhaDefinition>? OnAyudhaSwitched;
    public event Action<StabilityChangedEvent>? OnWorldStabilityChanged;
    public event Action<PlayerState, PlayerState>? OnPlayerStateChanged;

    public void PublishRecall(RecallCommand cmd) => OnRecallCommand?.Invoke(cmd);
    public void PublishMantraArmed(AstraDefinition? astra) => OnMantraArmed?.Invoke(astra);
    public void PublishAstraCast(AstraCastEvent evt) => OnAstraCast?.Invoke(evt);
    public void PublishAyudhaSwitched(AyudhaDefinition ayudha) => OnAyudhaSwitched?.Invoke(ayudha);
    public void PublishStabilityChanged(StabilityChangedEvent evt) => OnWorldStabilityChanged?.Invoke(evt);
    public void PublishPlayerStateChanged(PlayerState from, PlayerState to) => OnPlayerStateChanged?.Invoke(from, to);
}

namespace AstraShesha.Core;

public enum PlayerState
{
    Idle,
    Move,
    Dash,
    Channeling,
    Casting,
    Surrender // Triggered by X (Sheathe & Bow): zero hostility, counters Narayanastra
}

/// <summary>
/// Hierarchical State Machine for Svaran managing i-frames, movement, casting, and Surrender.
/// </summary>
public sealed class PlayerHsm
{
    private readonly EventBus? _bus;
    public PlayerState CurrentState { get; private set; } = PlayerState.Idle;
    public double StateTimeRemaining { get; private set; }
    public bool IsInvulnerable => CurrentState == PlayerState.Dash && StateTimeRemaining > 0;
    public bool IsHostile => CurrentState is PlayerState.Casting;
    public bool IsSurrendered => CurrentState == PlayerState.Surrender;

    public PlayerHsm(EventBus? bus = null)
    {
        _bus = bus;
    }

    public bool TryTransition(PlayerState next, double durationSeconds = 0.0)
    {
        if (CurrentState == next && next != PlayerState.Dash)
            return false;

        var prev = CurrentState;
        CurrentState = next;
        StateTimeRemaining = Math.Max(0.0, durationSeconds);
        _bus?.PublishPlayerStateChanged(prev, next);
        return true;
    }

    public void TriggerDash(double iFrameDuration = 0.28) =>
        TryTransition(PlayerState.Dash, iFrameDuration);

    public void TriggerSurrender() =>
        TryTransition(PlayerState.Surrender, 0.0);

    public void TriggerChanneling()
    {
        if (CurrentState != PlayerState.Surrender)
            TryTransition(PlayerState.Channeling, 0.0);
    }

    public void TriggerCast(double castDuration = 0.35) =>
        TryTransition(PlayerState.Casting, castDuration);

    public void Update(double dt)
    {
        if (StateTimeRemaining <= 0) return;
        StateTimeRemaining -= dt;
        if (StateTimeRemaining <= 0)
        {
            StateTimeRemaining = 0;
            if (CurrentState is PlayerState.Dash or PlayerState.Casting)
            {
                TryTransition(PlayerState.Idle, 0.0);
            }
        }
    }
}

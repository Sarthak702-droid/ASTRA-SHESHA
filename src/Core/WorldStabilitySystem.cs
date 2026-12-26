namespace AstraShesha.Core;

/// <summary>
/// World Stability S in [0, 100].
/// Mahastra clash lowers stability by ΔS = -k * (P1 * P2).
/// Pressing R (Samhara) during the clash window cancels the active Mahastras.
/// </summary>
public sealed class WorldStabilitySystem
{
    private readonly EventBus? _bus;
    public double Stability { get; private set; } = 100.0;
    public bool IsClashActive { get; private set; }
    public bool IsCollapsed => Stability <= 0.0;
    public double CouplingConstant { get; }

    public WorldStabilitySystem(double couplingConstant = 0.005, EventBus? bus = null)
    {
        CouplingConstant = couplingConstant;
        _bus = bus;
        if (_bus is not null)
        {
            _bus.OnRecallCommand += HandleRecall;
        }
    }

    public double ApplyMahastraClash(double power1, double power2)
    {
        double delta = -CouplingConstant * (power1 * power2);
        Stability = Math.Clamp(Stability + delta, 0.0, 100.0);
        IsClashActive = true;
        _bus?.PublishStabilityChanged(new StabilityChangedEvent(Stability, delta, IsClashActive));
        return delta;
    }

    public void Recover(double amount)
    {
        double prev = Stability;
        Stability = Math.Clamp(Stability + Math.Max(0.0, amount), 0.0, 100.0);
        _bus?.PublishStabilityChanged(new StabilityChangedEvent(Stability, Stability - prev, IsClashActive));
    }

    public void HandleRecall(RecallCommand _)
    {
        if (!IsClashActive) return;
        IsClashActive = false;
        _bus?.PublishStabilityChanged(new StabilityChangedEvent(Stability, 0.0, false));
    }
}

namespace AstraShesha.Core;

/// <summary>
/// Narayanastra Escalation & Surrender Rule:
///   D(r) = D0 * 2^r while hostile actions continue.
///   Surrender (X) sets hostility to 0 and applies v(t) = v0 * exp(-lambda * t).
/// </summary>
public sealed class NarayanastraSystem
{
    public bool IsActive { get; private set; }
    public int ResistanceLevel { get; private set; }
    public double BaseDamage { get; }
    public double DampingLambda { get; }
    public bool IsDissolving { get; private set; }

    public NarayanastraSystem(double baseDamage = 10.0, double dampingLambda = 4.0)
    {
        BaseDamage = baseDamage;
        DampingLambda = dampingLambda;
    }

    public void Activate()
    {
        IsActive = true;
        IsDissolving = false;
        ResistanceLevel = 0;
    }

    public void RegisterHostileAction()
    {
        if (!IsActive || IsDissolving) return;
        ResistanceLevel = Math.Min(ResistanceLevel + 1, 20);
    }

    public double CurrentDamage => BaseDamage * Math.Pow(2.0, ResistanceLevel);

    public int CurrentArrowWaveCount(int baseCount = 12) =>
        (int)Math.Min(10_000, baseCount * Math.Pow(2.0, Math.Min(ResistanceLevel, 10)));

    public void OnPlayerSurrender()
    {
        if (!IsActive) return;
        IsDissolving = true;
        ResistanceLevel = 0;
    }

    public double EvaluateVelocity(double v0, double elapsedSinceSurrender) =>
        v0 * Math.Exp(-DampingLambda * Math.Max(0.0, elapsedSinceSurrender));

    public void Reset()
    {
        IsActive = false;
        IsDissolving = false;
        ResistanceLevel = 0;
    }
}

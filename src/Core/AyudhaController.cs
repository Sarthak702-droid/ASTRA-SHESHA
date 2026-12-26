namespace AstraShesha.Core;

/// <summary>
/// Manages Maa Durga's 7 Shakti Ayudhas wheel (Q / E cycling, Right-Click triggering).
/// </summary>
public sealed class AyudhaController
{
    private readonly IReadOnlyList<AyudhaDefinition> _ayudhas;
    private readonly HashSet<string> _awakenedIds = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, double> _cooldowns = new(StringComparer.OrdinalIgnoreCase);
    private readonly EventBus? _bus;
    private int _index;

    public int AwakenedCount => _awakenedIds.Count;
    public AyudhaDefinition Active => _ayudhas[_index];
    public double ActiveCooldownRemaining => _cooldowns.TryGetValue(Active.Id, out double r) ? r : 0.0;
    public bool AllAwakened => _awakenedIds.Count == _ayudhas.Count;

    public AyudhaController(AstraRegistry registry, EventBus? bus = null, bool startWithAllAwakened = false)
    {
        _ayudhas = registry.Ayudhas;
        _bus = bus;
        if (_ayudhas.Count == 0)
            throw new InvalidOperationException("Registry contains no Ayudhas");

        if (startWithAllAwakened)
        {
            foreach (var a in _ayudhas) _awakenedIds.Add(a.Id);
        }
        else
        {
            _awakenedIds.Add(_ayudhas[0].Id);
        }
    }

    public void Awaken(string id) => _awakenedIds.Add(id);

    public bool IsAwakened(string id) => _awakenedIds.Contains(id);

    public void Next()
    {
        _index = (_index + 1) % _ayudhas.Count;
        _bus?.PublishAyudhaSwitched(Active);
    }

    public void Prev()
    {
        _index = (_index - 1 + _ayudhas.Count) % _ayudhas.Count;
        _bus?.PublishAyudhaSwitched(Active);
    }

    public bool TryUseActive()
    {
        var active = Active;
        if (!_awakenedIds.Contains(active.Id))
            return false;
        if (_cooldowns.TryGetValue(active.Id, out double remaining) && remaining > 0)
            return false;

        _cooldowns[active.Id] = active.CooldownSeconds;
        return true;
    }

    public void Update(double dt)
    {
        foreach (var key in _cooldowns.Keys.ToList())
        {
            _cooldowns[key] = Math.Max(0.0, _cooldowns[key] - dt);
        }
    }
}

namespace AstraShesha.Core;

public readonly record struct SyllableEntry(int Syllable, double TimestampSeconds);

/// <summary>
/// Fixed-size circular Ring Buffer storing recent mantra syllable inputs (1-4)
/// with a sliding expiration window (default 1.5s).
/// </summary>
public sealed class InputRingBuffer
{
    private readonly SyllableEntry[] _buffer;
    private readonly double _windowSeconds;
    private int _head;
    private int _count;

    public int Capacity => _buffer.Length;
    public double WindowSeconds => _windowSeconds;

    public InputRingBuffer(int capacity = 8, double windowSeconds = 1.5)
    {
        if (capacity <= 0) throw new ArgumentOutOfRangeException(nameof(capacity));
        if (windowSeconds <= 0) throw new ArgumentOutOfRangeException(nameof(windowSeconds));
        _buffer = new SyllableEntry[capacity];
        _windowSeconds = windowSeconds;
    }

    public void Push(int syllable, double nowSeconds)
    {
        PruneExpired(nowSeconds);
        int writeIdx = (_head + _count) % _buffer.Length;
        if (_count == _buffer.Length)
        {
            _head = (_head + 1) % _buffer.Length;
        }
        else
        {
            _count++;
        }
        _buffer[writeIdx] = new SyllableEntry(syllable, nowSeconds);
    }

    public void PruneExpired(double nowSeconds)
    {
        while (_count > 0)
        {
            var oldest = _buffer[_head];
            if (nowSeconds - oldest.TimestampSeconds > _windowSeconds)
            {
                _head = (_head + 1) % _buffer.Length;
                _count--;
            }
            else
            {
                break;
            }
        }
    }

    public int[] SnapshotActive(double nowSeconds)
    {
        PruneExpired(nowSeconds);
        var result = new int[_count];
        for (int i = 0; i < _count; i++)
        {
            result[i] = _buffer[(_head + i) % _buffer.Length].Syllable;
        }
        return result;
    }

    public void Clear()
    {
        _head = 0;
        _count = 0;
    }
}

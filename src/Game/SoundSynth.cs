using Godot;

namespace AstraShesha.Game;

/// <summary>
/// Zero-dependency procedural PCM synthesizer (AudioStreamWav) providing:
/// - Seamless looping sacred Tanpura drone (Sa–Pa–Sa shimmer)
/// - Sanskrit syllable chimes, bronze Ghanta bell gong, Astra casts,
///   counter-hit chord, boss chant rumble, UI click, victory triad, and Samhara recall.
/// </summary>
public partial class SoundSynth : Node
{
    private const int SampleRate = 22050;
    private readonly List<AudioStreamPlayer> _players = new();
    private AudioStreamPlayer? _ambientPlayer;
    private int _nextIdx;

    private AudioStreamWav? _bellSfx;
    private AudioStreamWav? _castSfx;
    private AudioStreamWav? _hitSfx;
    private AudioStreamWav? _dashSfx;
    private AudioStreamWav? _recallSfx;
    private AudioStreamWav? _surrenderSfx;
    private AudioStreamWav? _counterSfx;
    private AudioStreamWav? _chantSfx;
    private AudioStreamWav? _victorySfx;
    private AudioStreamWav? _uiClickSfx;
    private readonly AudioStreamWav[] _syllableSfx = new AudioStreamWav[4];

    public bool IsMuted { get; private set; }

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
        for (int i = 0; i < 10; i++)
        {
            var p = new AudioStreamPlayer { VolumeDb = -9.0f, ProcessMode = ProcessModeEnum.Always };
            AddChild(p);
            _players.Add(p);
        }

        // Ascending pentatonic-inspired sacred chime scale for syllables 1-4
        float[] freqs = { 293.66f, 349.23f, 440.00f, 523.25f };
        for (int i = 0; i < 4; i++)
            _syllableSfx[i] = BuildTone(freqs[i], 0.22f, 0.0f, 10.5f, addHarmonic: true);

        _bellSfx = BuildBell(220.0f, 1.45f);
        _castSfx = BuildSweep(540.0f, 130.0f, 0.34f, noiseMix: 0.26f);
        _hitSfx = BuildSweep(280.0f, 70.0f, 0.16f, noiseMix: 0.42f);
        _dashSfx = BuildNoiseBurst(0.16f, 14.0f);
        _recallSfx = BuildTone(164.81f, 1.05f, 0.0f, 2.9f, addHarmonic: true);
        _surrenderSfx = BuildTone(392.0f, 1.25f, 0.0f, 2.2f, addHarmonic: true);
        _counterSfx = BuildChord(new[] { 293.66f, 440.0f, 587.33f }, 0.65f, 4.2f);
        _chantSfx = BuildSweep(120.0f, 82.0f, 0.55f, noiseMix: 0.18f);
        _victorySfx = BuildArpeggio(new[] { 293.66f, 369.99f, 440.0f, 587.33f }, 0.18f, 0.95f);
        _uiClickSfx = BuildTone(660.0f, 0.06f, 0.08f, 36.0f, addHarmonic: false);

        // Seamless looping Tanpura drone (D2 / A2 / D3 slow breathing harmonic bed)
        _ambientPlayer = new AudioStreamPlayer
        {
            Stream = BuildTanpuraLoop(4.0f, 73.42f),
            VolumeDb = -20.5f,
            Autoplay = false,
            ProcessMode = ProcessModeEnum.Always
        };
        AddChild(_ambientPlayer);
        _ambientPlayer.Play();
    }

    public void SetMuted(bool muted)
    {
        IsMuted = muted;
        int busIdx = AudioServer.GetBusIndex("Master");
        if (busIdx >= 0) AudioServer.SetBusMute(busIdx, muted);
    }

    public void ToggleMute() => SetMuted(!IsMuted);

    public void PlaySyllable(int index1To4) =>
        Play(_syllableSfx[Mathf.Clamp(index1To4 - 1, 0, 3)], -9.5f);

    public void PlayBell() => Play(_bellSfx, -4.0f);
    public void PlayCast() => Play(_castSfx, -7.0f);
    public void PlayHit() => Play(_hitSfx, -6.0f);
    public void PlayDash() => Play(_dashSfx, -12.0f);
    public void PlayRecall() => Play(_recallSfx, -3.5f);
    public void PlaySurrender() => Play(_surrenderSfx, -6.0f);
    public void PlayCounter() => Play(_counterSfx, -4.5f);
    public void PlayChant() => Play(_chantSfx, -8.5f);
    public void PlayVictory() => Play(_victorySfx, -4.5f);
    public void PlayUiClick() => Play(_uiClickSfx, -15.0f);

    private void Play(AudioStreamWav? stream, float volumeDb)
    {
        if (stream is null || _players.Count == 0 || IsMuted) return;
        var p = _players[_nextIdx];
        _nextIdx = (_nextIdx + 1) % _players.Count;
        p.Stream = stream;
        p.VolumeDb = volumeDb;
        p.Play();
    }

    private static AudioStreamWav BuildTanpuraLoop(float duration, float baseSa)
    {
        int n = (int)(SampleRate * duration);
        byte[] data = new byte[n * 2];
        float pa = baseSa * 1.5f;
        float saHigh = baseSa * 2.0f;
        // Pick frequencies quantized to whole cycles within `duration` for click-free looping
        float Quantize(float f) => MathF.Round(f * duration) / duration;
        float f1 = Quantize(baseSa);
        float f2 = Quantize(pa);
        float f3 = Quantize(saHigh);
        float fMod = Quantize(0.25f);
        float fMod2 = Quantize(0.5f);
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SampleRate;
            float breath = 0.72f + 0.28f * MathF.Sin(2f * MathF.PI * fMod * t);
            float shimmer = 0.55f + 0.45f * MathF.Sin(2f * MathF.PI * fMod2 * t + 1.2f);
            float sig =
                MathF.Sin(2f * MathF.PI * f1 * t) * 0.42f +
                MathF.Sin(2f * MathF.PI * f2 * t) * 0.24f * shimmer +
                MathF.Sin(2f * MathF.PI * f3 * t) * 0.16f * breath +
                MathF.Sin(2f * MathF.PI * (f1 * 3f) * t) * 0.08f * shimmer +
                MathF.Sin(2f * MathF.PI * (f2 * 2f) * t) * 0.05f * breath;
            WriteSample(data, i, sig * breath * 0.55f);
        }
        var wav = WrapWav(data);
        wav.LoopMode = AudioStreamWav.LoopModeEnum.Forward;
        wav.LoopBegin = 0;
        wav.LoopEnd = n;
        return wav;
    }

    private static AudioStreamWav BuildTone(float freq, float duration, float noiseMix, float decay, bool addHarmonic)
    {
        int n = (int)(SampleRate * duration);
        byte[] data = new byte[n * 2];
        var rng = new Random(42);
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SampleRate;
            float env = MathF.Exp(-decay * t);
            float sig = MathF.Sin(2f * MathF.PI * freq * t);
            if (addHarmonic) sig = sig * 0.72f + MathF.Sin(2f * MathF.PI * freq * 1.5f * t) * 0.28f;
            if (noiseMix > 0f) sig = sig * (1f - noiseMix) + ((float)rng.NextDouble() * 2f - 1f) * noiseMix;
            WriteSample(data, i, sig * env * 0.6f);
        }
        return WrapWav(data);
    }

    private static AudioStreamWav BuildChord(float[] freqs, float duration, float decay)
    {
        int n = (int)(SampleRate * duration);
        byte[] data = new byte[n * 2];
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SampleRate;
            float env = MathF.Exp(-decay * t) * MathF.Min(1f, t / 0.01f);
            float sig = 0f;
            foreach (float f in freqs)
                sig += MathF.Sin(2f * MathF.PI * f * t) + 0.25f * MathF.Sin(4f * MathF.PI * f * t);
            WriteSample(data, i, (sig / freqs.Length) * env * 0.58f);
        }
        return WrapWav(data);
    }

    private static AudioStreamWav BuildArpeggio(float[] freqs, float stepSec, float totalDur)
    {
        int n = (int)(SampleRate * totalDur);
        byte[] data = new byte[n * 2];
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SampleRate;
            float sig = 0f;
            for (int k = 0; k < freqs.Length; k++)
            {
                float dt = t - k * stepSec;
                if (dt < 0f) continue;
                float env = MathF.Exp(-3.8f * dt) * MathF.Min(1f, dt / 0.008f);
                sig += (MathF.Sin(2f * MathF.PI * freqs[k] * dt) * 0.72f + MathF.Sin(4f * MathF.PI * freqs[k] * dt) * 0.28f) * env;
            }
            WriteSample(data, i, sig * 0.40f);
        }
        return WrapWav(data);
    }

    private static AudioStreamWav BuildBell(float baseFreq, float duration)
    {
        int n = (int)(SampleRate * duration);
        byte[] data = new byte[n * 2];
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SampleRate;
            float sig =
                MathF.Sin(2f * MathF.PI * baseFreq * t) * MathF.Exp(-2.2f * t) * 0.50f +
                MathF.Sin(2f * MathF.PI * baseFreq * 2.01f * t) * MathF.Exp(-3.4f * t) * 0.28f +
                MathF.Sin(2f * MathF.PI * baseFreq * 2.76f * t) * MathF.Exp(-4.8f * t) * 0.16f +
                MathF.Sin(2f * MathF.PI * baseFreq * 4.07f * t) * MathF.Exp(-6.5f * t) * 0.08f;
            WriteSample(data, i, sig * 0.85f);
        }
        return WrapWav(data);
    }

    private static AudioStreamWav BuildSweep(float fStart, float fEnd, float duration, float noiseMix)
    {
        int n = (int)(SampleRate * duration);
        byte[] data = new byte[n * 2];
        float phase = 0f;
        var rng = new Random(7);
        for (int i = 0; i < n; i++)
        {
            float u = i / (float)n;
            float freq = Mathf.Lerp(fStart, fEnd, u);
            phase += 2f * MathF.PI * freq / SampleRate;
            float env = (1f - u) * (1f - u);
            float noise = (float)rng.NextDouble() * 2f - 1f;
            float sig = MathF.Sin(phase) * (1f - noiseMix) + noise * noiseMix;
            WriteSample(data, i, sig * env * 0.65f);
        }
        return WrapWav(data);
    }

    private static AudioStreamWav BuildNoiseBurst(float duration, float decay)
    {
        int n = (int)(SampleRate * duration);
        byte[] data = new byte[n * 2];
        var rng = new Random(13);
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SampleRate;
            float env = MathF.Exp(-decay * t);
            float noise = (float)rng.NextDouble() * 2f - 1f;
            WriteSample(data, i, noise * env * 0.35f);
        }
        return WrapWav(data);
    }

    private static void WriteSample(byte[] buf, int idx, float sample)
    {
        short s = (short)Mathf.Clamp((int)(sample * 32767f), -32768, 32767);
        buf[idx * 2] = (byte)(s & 0xFF);
        buf[idx * 2 + 1] = (byte)((s >> 8) & 0xFF);
    }

    private static AudioStreamWav WrapWav(byte[] pcm) => new()
    {
        Format = AudioStreamWav.FormatEnum.Format16Bits,
        MixRate = SampleRate,
        Stereo = false,
        Data = pcm
    };
}

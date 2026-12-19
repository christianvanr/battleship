using Microsoft.Xna.Framework.Audio;

namespace Battleship.Game;

/// <summary>
/// Looping background music, composed and synthesised in code: a cheerful sea-shanty waltz in G major
/// (3/4, 16 bars, ~27 s). Plucked guitar (Karplus-Strong) plays oom-pah-pah, an accordion plays the tune,
/// with soft waves and reverb. Silently disabled without an audio device.
/// </summary>
public sealed class Music
{
    private const int Rate = Sfx.Rate;
    private const float Bpm = 108f;
    private const float Beat = 60f / Bpm;
    private const int BeatsPerBar = 3;

    private readonly SoundEffectInstance? _instance;
    private bool _enabled;

    public Music()
    {
        try
        {
            _instance = Sfx.ToSoundEffect(Compose()).CreateInstance();
            _instance.IsLooped = true;
            _instance.Volume = 0.35f;
        }
        catch (Exception)
        {
            _instance = null;
        }
    }

    public bool Enabled
    {
        get => _enabled;
        set
        {
            _enabled = value;
            if (_instance == null) return;
            try
            {
                if (value && _instance.State == SoundState.Paused) _instance.Resume();
                else if (value && _instance.State == SoundState.Stopped) _instance.Play();
                else if (!value && _instance.State == SoundState.Playing) _instance.Pause();
            }
            catch (Exception) { /* audio is optional */ }
        }
    }

    // ---- Score -------------------------------------------------------------------------------

    /// <summary>Chord voicing (guitar) plus bass root and fifth for the oom-pah.</summary>
    private sealed record Chord(int[] Voicing, int Root, int Fifth);

    private static readonly Dictionary<string, Chord> Chords = new()
    {
        ["G"] = new([55, 59, 62], 43, 38),
        ["C"] = new([55, 60, 64], 36, 43),
        ["D"] = new([54, 57, 62], 38, 45),
        ["D7"] = new([54, 57, 60], 38, 45),
        ["Em"] = new([55, 59, 64], 40, 47),
    };

    /// <summary>One chord per bar.</summary>
    private static readonly string[] Progression =
        ["G", "C", "G", "D", "G", "C", "D", "G", "Em", "C", "G", "D", "G", "C", "D7", "G"];

    /// <summary>(MIDI note, beats). Every bar adds up to 3 beats.</summary>
    private static readonly (int Note, float Beats)[] Melody =
    [
        (67, 1), (71, 1), (74, 1),
        (76, 2), (74, 1),
        (71, 1.5f), (69, 0.5f), (67, 1),
        (69, 3),
        (71, 1), (74, 1), (79, 1),
        (79, 1), (76, 1), (72, 1),
        (74, 1.5f), (72, 0.5f), (69, 1),
        (67, 3),

        (71, 1), (76, 1), (79, 1),
        (79, 1.5f), (76, 0.5f), (72, 1),
        (74, 1), (71, 1), (74, 1),
        (78, 2), (74, 1),
        (79, 1), (78, 1), (76, 1),
        (76, 1), (74, 1), (72, 1),
        (71, 1), (72, 1), (69, 1),
        (67, 3),
    ];

    private static float Freq(int midi) => 440f * MathF.Pow(2, (midi - 69) / 12f);

    private static float[] Compose()
    {
        int length = (int)(Progression.Length * BeatsPerBar * Beat * Rate);
        var mix = new float[length];
        var rng = new Random(3);
        float Humanize() => (float)(rng.NextDouble() - 0.5) * 0.016f;

        // Oom-pah-pah: bass on beat 1 (root, alternating with the fifth), strummed chord on beats 2 and 3.
        for (int bar = 0; bar < Progression.Length; bar++)
        {
            var chord = Chords[Progression[bar]];
            float start = bar * BeatsPerBar * Beat;
            int bass = bar % 2 == 0 ? chord.Root : chord.Fifth;
            Pluck(mix, Freq(bass), start + Humanize(), 1.6f, 0.55f, brightness: 0.35f, rng);

            for (int b = 1; b < BeatsPerBar; b++)
            {
                float strum = start + b * Beat + Humanize();
                for (int n = 0; n < chord.Voicing.Length; n++)
                    Pluck(mix, Freq(chord.Voicing[n]), strum + n * 0.014f, 0.9f, b == 1 ? 0.2f : 0.16f, brightness: 0.55f, rng);
            }
        }

        float time = 0;
        foreach (var (note, beats) in Melody)
        {
            Accordion(mix, Freq(note), time + Humanize(), beats * Beat * 0.94f, 0.13f);
            time += beats * Beat;
        }

        AddWaves(mix);
        var wet = Reverb(mix);
        for (int i = 0; i < mix.Length; i++) mix[i] += wet[i] * 0.3f;

        float peak = mix.Max(MathF.Abs);
        if (peak > 0)
            for (int i = 0; i < mix.Length; i++) mix[i] = mix[i] / peak * 0.85f;
        return mix;
    }

    /// <summary>Karplus-Strong plucked string. Samples past the end wrap to the start (seamless loop).</summary>
    private static void Pluck(float[] mix, float freq, float start, float seconds, float volume, float brightness, Random rng)
    {
        int period = Math.Max(2, (int)MathF.Round(Rate / freq));
        var line = new float[period];
        float lp = 0;
        for (int i = 0; i < period; i++)
        {
            // Low-passed noise burst: a softer, rounder pluck than white noise.
            lp += ((float)(rng.NextDouble() * 2 - 1) - lp) * brightness;
            line[i] = lp;
        }

        int first = (int)(start * Rate);
        int count = (int)(seconds * Rate);
        int idx = 0;
        for (int i = 0; i < count; i++)
        {
            int next = (idx + 1) % period;
            float sample = line[idx];
            line[idx] = 0.5f * (line[idx] + line[next]) * 0.996f;
            idx = next;
            float fadeOut = i > count - 2000 ? (count - i) / 2000f : 1f;
            mix[((first + i) % mix.Length + mix.Length) % mix.Length] += sample * volume * fadeOut;
        }
    }

    /// <summary>Accordion-like reed: two slightly detuned voices with soft harmonics and bellows swell.</summary>
    private static void Accordion(float[] mix, float freq, float start, float duration, float volume)
    {
        const float attack = 0.05f, release = 0.12f;
        int first = (int)(start * Rate);
        int count = (int)((duration + release) * Rate);
        float[] detune = [0.9983f, 1.0017f];
        for (int i = 0; i < count; i++)
        {
            float t = i / (float)Rate;
            float env = MathF.Min(1, t / attack) * (1 + 0.06f * MathF.Sin(2 * MathF.PI * 4.5f * t));
            if (t > duration) env *= MathF.Max(0, 1 - (t - duration) / release);

            float s = 0;
            foreach (float d in detune)
            {
                float phase = 2 * MathF.PI * freq * d * t;
                for (int h = 1; h <= 7; h++)
                    s += MathF.Sin(h * phase) / MathF.Pow(h, 1.4f);
            }
            mix[((first + i) % mix.Length + mix.Length) % mix.Length] += s * env * volume * 0.5f;
        }
    }

    /// <summary>Low-passed noise swelling every two bars, like waves on a beach.</summary>
    private static void AddWaves(float[] mix)
    {
        var rng = new Random(7);
        float lp = 0, period = 2 * BeatsPerBar * Beat;
        for (int i = 0; i < mix.Length; i++)
        {
            float t = i / (float)Rate;
            lp += ((float)(rng.NextDouble() * 2 - 1) - lp) * 0.015f;
            float swell = MathF.Pow(MathF.Sin(MathF.PI * (t % period) / period), 2);
            mix[i] += lp * swell * 0.3f;
        }
    }

    /// <summary>
    /// Small Schroeder reverb (4 damped combs + 2 allpasses). Runs over the loop twice and keeps the
    /// second pass, so the reverb tail of the end flows into the start.
    /// </summary>
    private static float[] Reverb(float[] dry)
    {
        int n = dry.Length;
        int[] combDelays = [(int)(0.0297f * Rate), (int)(0.0371f * Rate), (int)(0.0411f * Rate), (int)(0.0437f * Rate)];
        int[] allpassDelays = [(int)(0.005f * Rate), (int)(0.0017f * Rate)];
        var combs = combDelays.Select(d => new float[d]).ToArray();
        var combLp = new float[combs.Length];
        var combIdx = new int[combs.Length];
        var allpasses = allpassDelays.Select(d => new float[d]).ToArray();
        var apIdx = new int[allpasses.Length];
        var wet = new float[n];

        for (int pass = 0; pass < 2; pass++)
        {
            for (int i = 0; i < n; i++)
            {
                float input = dry[i] * 0.25f, sum = 0;
                for (int c = 0; c < combs.Length; c++)
                {
                    var buf = combs[c];
                    float y = buf[combIdx[c]];
                    combLp[c] = y * 0.75f + combLp[c] * 0.25f;
                    buf[combIdx[c]] = input + combLp[c] * 0.8f;
                    combIdx[c] = (combIdx[c] + 1) % buf.Length;
                    sum += y;
                }
                for (int a = 0; a < allpasses.Length; a++)
                {
                    var buf = allpasses[a];
                    float delayed = buf[apIdx[a]];
                    float output = -0.7f * sum + delayed;
                    buf[apIdx[a]] = sum + 0.7f * output;
                    apIdx[a] = (apIdx[a] + 1) % buf.Length;
                    sum = output;
                }
                if (pass == 1) wet[i] = sum;
            }
        }
        return wet;
    }
}

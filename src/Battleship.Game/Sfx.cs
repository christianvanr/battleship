using Microsoft.Xna.Framework.Audio;

namespace Battleship.Game;

/// <summary>Sound effects synthesised in code. Silently disabled when no audio device is present.</summary>
public sealed class Sfx
{
    public const int Rate = 22050;
    private readonly SoundEffect? _splash, _boom, _sink;

    public Sfx()
    {
        try
        {
            var rng = new Random(42);
            _splash = ToSoundEffect(Render(0.5f, rng, SplashGenerator()));
            _boom = ToSoundEffect(Render(1.0f, rng, BoomGenerator()));
            _sink = ToSoundEffect(Sinking(rng));
        }
        catch (Exception)
        {
            _splash = _boom = _sink = null;
        }
    }

    public bool Enabled { get; set; } = true;

    public void Splash() => Play(_splash, 0.6f);
    public void Boom() => Play(_boom, 0.8f);

    /// <summary>"Blub blub blub" as a ship goes down; starts after a short pause so it follows the explosion.</summary>
    public void Sink() => Play(_sink, 0.9f);
    public void Firework(Random rng) => Play(_boom, 0.25f, pitch: 0.3f + (float)rng.NextDouble() * 0.5f);

    private void Play(SoundEffect? effect, float volume, float pitch = 0f)
    {
        if (!Enabled) return;
        try { effect?.Play(volume, pitch, 0f); }
        catch (Exception) { /* audio is optional */ }
    }

    private static float[] Render(float seconds, Random rng, Func<float, float, float> gen)
    {
        var buf = new float[(int)(seconds * Rate)];
        for (int i = 0; i < buf.Length; i++)
            buf[i] = gen(i / (float)Rate, (float)(rng.NextDouble() * 2 - 1));
        return buf;
    }

    // Generators take (time, white noise) and keep their own low-pass filter state.
    private static Func<float, float, float> SplashGenerator()
    {
        float lp = 0;
        return (t, noise) =>
        {
            lp += (noise - lp) * 0.25f;
            return lp * MathF.Min(1, t * 60) * MathF.Exp(-t * 7) * 1.4f;
        };
    }

    private static Func<float, float, float> BoomGenerator()
    {
        float lp = 0;
        return (t, noise) =>
        {
            lp += (noise - lp) * 0.06f;
            float rumble = MathF.Sin(2 * MathF.PI * (70 - 30 * t) * t);
            return (lp * 3.5f + rumble * 0.6f) * MathF.Min(1, t * 200) * MathF.Exp(-t * 4.5f);
        };
    }

    private static float[] Sinking(Random rng)
    {
        var buf = new float[(int)(1.6f * Rate)];

        // Three big blubs, each one deeper as the ship sinks, with small bubbles gurgling in between.
        AddBubble(buf, 0.35f, 230, 0.16f, 1.0f);
        AddBubble(buf, 0.62f, 190, 0.17f, 0.9f);
        AddBubble(buf, 0.92f, 150, 0.19f, 0.8f);
        for (int i = 0; i < 9; i++)
            AddBubble(buf, 0.4f + (float)rng.NextDouble() * 0.9f, 420 + rng.Next(380), 0.05f, 0.18f + (float)rng.NextDouble() * 0.15f);

        float peak = buf.Max(MathF.Abs);
        for (int i = 0; i < buf.Length; i++) buf[i] = buf[i] / peak * 0.8f;
        return buf;
    }

    /// <summary>One bubble: a sine whose pitch rises quickly while it fades, which the ear hears as "blub".</summary>
    private static void AddBubble(float[] buf, float start, float freq, float duration, float volume)
    {
        int first = (int)(start * Rate);
        float phase = 0;
        for (int i = 0; i < (int)(duration * Rate) && first + i < buf.Length; i++)
        {
            float t = i / (float)Rate;
            float f = freq * (1 + 1.8f * t / duration);
            phase += 2 * MathF.PI * f / Rate;
            float env = MathF.Min(1, t * 300) * MathF.Exp(-t * 3.5f / duration);
            buf[first + i] += (MathF.Sin(phase) + 0.2f * MathF.Sin(2 * phase)) * env * volume;
        }
    }

    public static SoundEffect ToSoundEffect(float[] samples)
    {
        var buffer = new byte[samples.Length * 2];
        for (int i = 0; i < samples.Length; i++)
        {
            short s = (short)(Math.Clamp(samples[i], -1f, 1f) * short.MaxValue);
            buffer[2 * i] = (byte)s;
            buffer[2 * i + 1] = (byte)(s >> 8);
        }
        return new SoundEffect(buffer, Rate, AudioChannels.Mono);
    }
}

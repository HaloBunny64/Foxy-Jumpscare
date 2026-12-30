using NAudio.Wave;
using NAudio.Wave.SampleProviders;

namespace FoxyJumpscare;

/// <summary>Plays the user's scream file, or a synthesized one if there is none.</summary>
public sealed class ScarePlayer : IDisposable
{
    private WaveOutEvent? output;
    private AudioFileReader? reader;

    public void Play(string? file, float volume, float seconds)
    {
        Stop();
        ISampleProvider source;
        if (file != null)
        {
            reader = new AudioFileReader(file);
            source = reader;
        }
        else
        {
            source = new Scream(seconds);
        }

        output = new WaveOutEvent { DesiredLatency = 100 };
        output.Init(new VolumeSampleProvider(source) { Volume = Math.Clamp(volume, 0f, 1f) });
        output.Play();
    }

    public void Stop()
    {
        output?.Dispose();
        output = null;
        reader?.Dispose();
        reader = null;
    }

    public void Dispose() => Stop();

    private sealed class Scream(float seconds) : ISampleProvider
    {
        private readonly int total = (int)(44100 * seconds);
        private readonly Random random = new();
        private int position;
        private double phase;

        public WaveFormat WaveFormat { get; } = WaveFormat.CreateIeeeFloatWaveFormat(44100, 1);

        public int Read(float[] buffer, int offset, int count)
        {
            var n = Math.Min(count, total - position);
            for (var i = 0; i < n; i++, position++)
            {
                var t = position / 44100.0;
                phase += (900 + (350 * Math.Sin(t * 2 * Math.PI * 27))) / 44100.0;
                var saw = (2 * (phase % 1.0)) - 1;
                var noise = (random.NextDouble() * 2) - 1;
                var fade = Math.Min(1.0, (total - position) / 4410.0);
                buffer[offset + i] = (float)(((saw * 0.5) + (noise * 0.4)) * fade);
            }

            return n;
        }
    }
}

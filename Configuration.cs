using Dalamud.Configuration;

namespace FoxyJumpscare;

[Serializable]
public sealed class Configuration : IPluginConfiguration
{
    // Settings can make Foxy worse, but never make him go away.
    public const int RarestOdds = 1000;
    public const float MinVolume = 0.1f;
    public const float MinDuration = 1.8f;
    public const float MaxDuration = 5f;

    public int Version { get; set; } = 1;
    public int OneIn { get; set; } = 1000;
    public float Volume { get; set; } = 0.5f;
    public float DurationSeconds { get; set; } = 1.8f;
    public bool BlackBackground { get; set; }
    public int TimesScared { get; set; }

    public void Clamp()
    {
        OneIn = Math.Clamp(OneIn, 1, RarestOdds);
        Volume = Math.Clamp(Volume, MinVolume, 1f);
        DurationSeconds = Math.Clamp(DurationSeconds, MinDuration, MaxDuration);
    }
}

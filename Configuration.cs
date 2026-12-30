using Dalamud.Configuration;

namespace FoxyJumpscare;

[Serializable]
public sealed class Configuration : IPluginConfiguration
{
    public int Version { get; set; } = 1;
    public bool Enabled { get; set; } = true;
    public int OneIn { get; set; } = 1000;
    public float Volume { get; set; } = 0.5f;
    public float DurationSeconds { get; set; } = 1.2f;
    public bool SkipInCombat { get; set; }
    public bool BlackBackground { get; set; }
    public int TimesScared { get; set; }
}

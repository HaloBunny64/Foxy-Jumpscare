using System.Diagnostics;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Game.ClientState.Conditions;
using Dalamud.Game.Command;
using Dalamud.Interface.Textures.TextureWraps;
using Dalamud.Interface.Utility;
using Dalamud.IoC;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;

namespace FoxyJumpscare;

public sealed class Plugin : IDalamudPlugin
{
    private const string Command = "/foxy";
    private const float FramesPerSecond = 20f;
    private static readonly string[] ImageTypes = [".png", ".jpg", ".jpeg", ".bmp"];
    private static readonly string[] SoundTypes = [".wav", ".mp3"];

    [PluginService] private static IDalamudPluginInterface PluginInterface { get; set; } = null!;
    [PluginService] private static ICommandManager Commands { get; set; } = null!;
    [PluginService] private static IFramework Framework { get; set; } = null!;
    [PluginService] private static IClientState ClientState { get; set; } = null!;
    [PluginService] private static ICondition Condition { get; set; } = null!;
    [PluginService] private static ITextureProvider Textures { get; set; } = null!;
    [PluginService] private static IPluginLog Log { get; set; } = null!;

    private readonly Configuration config;
    private readonly ScarePlayer player = new();
    private readonly Stopwatch scare = new();
    private readonly string mediaFolder;
    private List<Task<IDalamudTextureWrap>> frames = [];
    private string? soundFile;
    private double elapsed;
    private bool settingsOpen;

    public Plugin()
    {
        config = PluginInterface.GetPluginConfig() as Configuration ?? new Configuration();
        mediaFolder = PluginInterface.GetPluginConfigDirectory();
        Directory.CreateDirectory(mediaFolder);
        LoadMedia();

        Commands.AddHandler(Command, new CommandInfo(OnCommand)
        {
            HelpMessage = "Open settings. \"/foxy test\" triggers the jump scare now.",
        });

        // Foxy does not care that you are watching a cutscene.
        PluginInterface.UiBuilder.DisableCutsceneUiHide = true;
        PluginInterface.UiBuilder.DisableUserUiHide = true;
        PluginInterface.UiBuilder.DisableGposeUiHide = true;
        PluginInterface.UiBuilder.Draw += Draw;
        PluginInterface.UiBuilder.OpenConfigUi += ToggleSettings;
        PluginInterface.UiBuilder.OpenMainUi += ToggleSettings;
        Framework.Update += OnUpdate;
    }

    public void Dispose()
    {
        Framework.Update -= OnUpdate;
        PluginInterface.UiBuilder.Draw -= Draw;
        PluginInterface.UiBuilder.OpenConfigUi -= ToggleSettings;
        PluginInterface.UiBuilder.OpenMainUi -= ToggleSettings;
        Commands.RemoveHandler(Command);
        player.Dispose();
        ReleaseFrames();
    }

    private void OnCommand(string command, string arguments)
    {
        if (arguments.Trim().Equals("test", StringComparison.OrdinalIgnoreCase))
            Trigger();
        else
            ToggleSettings();
    }

    private void ToggleSettings() => settingsOpen = !settingsOpen;

    private void OnUpdate(IFramework framework)
    {
        if (!config.Enabled || !ClientState.IsLoggedIn || scare.IsRunning)
        {
            elapsed = 0;
            return;
        }

        elapsed += framework.UpdateDelta.TotalSeconds;
        if (elapsed < 1)
            return;

        // Keep the remainder, but don't queue up rolls after a long freeze.
        elapsed %= 1;

        if (config.SkipInCombat && Condition[ConditionFlag.InCombat])
            return;

        if (Random.Shared.Next(Math.Max(1, config.OneIn)) != 0)
            return;

        config.TimesScared++;
        PluginInterface.SavePluginConfig(config);
        Trigger();
    }

    private void Trigger()
    {
        scare.Restart();
        try
        {
            player.Play(soundFile, config.Volume, config.DurationSeconds);
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Could not play the jump scare sound");
        }
    }

    private void LoadMedia()
    {
        ReleaseFrames();
        soundFile = FindMedia(SoundTypes).FirstOrDefault();
        frames = FindMedia(ImageTypes).Select(f => Textures.GetFromFile(f).RentAsync()).ToList();
    }

    /// <summary>Finds the user's own files of these types, or the bundled ones if there are none.</summary>
    private List<string> FindMedia(string[] types)
    {
        var bundled = Path.Combine(PluginInterface.AssemblyLocation.DirectoryName!, "media");
        foreach (var folder in new[] { mediaFolder, bundled })
        {
            if (!Directory.Exists(folder))
                continue;

            var files = Directory.GetFiles(folder)
                .Where(f => types.Contains(Path.GetExtension(f).ToLowerInvariant()))
                .OrderBy(f => f, StringComparer.OrdinalIgnoreCase)
                .ToList();
            if (files.Count > 0)
                return files;
        }

        return [];
    }

    private void ReleaseFrames()
    {
        foreach (var frame in frames)
        {
            frame.ContinueWith(t =>
            {
                if (t.IsCompletedSuccessfully)
                    t.Result.Dispose();
                else
                    _ = t.Exception;
            });
        }

        frames = [];
    }

    private void Draw()
    {
        if (settingsOpen)
            DrawSettings();
        if (scare.IsRunning)
            DrawScare();
    }

    private void DrawScare()
    {
        var time = (float)scare.Elapsed.TotalSeconds;
        if (time >= config.DurationSeconds)
        {
            scare.Reset();
            player.Stop();
            return;
        }

        var ready = frames.Where(f => f.IsCompletedSuccessfully).Select(f => f.Result).ToList();
        var frameIndex = (int)(time * FramesPerSecond);

        // A sequence disappears once its motion ends; the sound plays on until the scare is over.
        if (ready.Count > 1 && frameIndex >= ready.Count)
            return;

        var viewport = ImGuiHelpers.MainViewport;
        var draw = ImGui.GetForegroundDrawList(viewport);
        var size = viewport.Size;
        if (config.BlackBackground)
            draw.AddRectFilled(viewport.Pos, viewport.Pos + size, 0xFF000000);

        // Lunge at the screen.
        var lunge = Math.Min(1f, time / 0.2f);
        var zoom = 0.3f + (0.8f * lunge);
        var center = viewport.Pos + (size / 2);

        if (ready.Count > 1)
        {
            // An image sequence does its own lunging: play it once.
            // Fill the screen from the top edge, centred horizontally.
            var frame = ready[frameIndex];
            var cover = Math.Max(size.X / frame.Width, size.Y / frame.Height);
            var scaled = new Vector2(frame.Width, frame.Height) * cover;
            var origin = viewport.Pos - new Vector2((scaled.X - size.X) / 2, 0);
            draw.AddImage(frame.Handle, origin, origin + scaled);
            return;
        }

        if (ready.Count == 1)
        {
            var image = ready[0];
            var fit = Math.Min(size.X / image.Width, size.Y / image.Height) * zoom;
            var half = new Vector2(image.Width, image.Height) * fit / 2;
            draw.AddImage(image.Handle, center - half, center + half);
            return;
        }

        const string text = "FOXY!";
        var font = ImGui.GetFont();
        var fontSize = size.Y * 0.5f * zoom;
        var textSize = ImGui.CalcTextSize(text) * (fontSize / ImGui.GetFontSize());
        draw.AddText(font, fontSize, center - (textSize / 2), 0xFF2020FF, text);
    }

    private void DrawSettings()
    {
        ImGui.SetNextWindowSize(new Vector2(420, 0) * ImGuiHelpers.GlobalScale, ImGuiCond.FirstUseEver);
        if (ImGui.Begin("Foxy Jumpscare", ref settingsOpen))
        {
            var changed = false;

            var enabled = config.Enabled;
            if (ImGui.Checkbox("Enabled", ref enabled)) { config.Enabled = enabled; changed = true; }

            var skip = config.SkipInCombat;
            if (ImGui.Checkbox("Leave me alone in combat", ref skip)) { config.SkipInCombat = skip; changed = true; }

            var black = config.BlackBackground;
            if (ImGui.Checkbox("Black background", ref black)) { config.BlackBackground = black; changed = true; }

            var oneIn = config.OneIn;
            if (ImGui.InputInt("1 in X chance per second", ref oneIn)) { config.OneIn = Math.Max(1, oneIn); changed = true; }

            var volume = config.Volume * 100;
            if (ImGui.SliderFloat("Volume", ref volume, 0, 100, "%.0f%%")) { config.Volume = Math.Clamp(volume / 100, 0, 1); changed = true; }

            var duration = config.DurationSeconds;
            if (ImGui.SliderFloat("Length (seconds)", ref duration, 0.3f, 5f, "%.1f")) { config.DurationSeconds = Math.Clamp(duration, 0.3f, 5f); changed = true; }

            if (changed)
                PluginInterface.SavePluginConfig(config);

            ImGui.Separator();
            ImGui.TextUnformatted($"Images: {frames.Count}   Sound: {(soundFile == null ? "built-in" : Path.GetFileName(soundFile))}");
            ImGui.TextUnformatted($"Times scared: {config.TimesScared}");

            if (ImGui.Button("Test")) Trigger();
            ImGui.SameLine();
            if (ImGui.Button("Open media folder"))
                Process.Start(new ProcessStartInfo(mediaFolder) { UseShellExecute = true });
            ImGui.SameLine();
            if (ImGui.Button("Reload media") && !scare.IsRunning) LoadMedia();
        }

        ImGui.End();
    }
}

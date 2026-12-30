using System;
using System.Collections.Concurrent;
using System.IO;
using ExileCore2;
using Prophecy.Debugging;
using Prophecy.UI;
using Prophecy.Weights;

namespace Prophecy;

public class ProphecyPlugin : BaseSettingsPlugin<ProphecySettings>
{
    private readonly ConcurrentQueue<(string Text, bool Error)> _messages = new();
    private WeightStore _weights;
    private Prophet _prophet;
    private SettingsMenu _menu;
    private DateTime _nextError;

    public override bool Initialise()
    {
        Name = "Prophecy";
        Input.RegisterKey(Settings.DumpKey.Value);
        Settings.DumpKey.OnValueChanged += () => Input.RegisterKey(Settings.DumpKey.Value);

        _weights?.Dispose();
        _weights = new WeightStore(Path.Combine(ConfigDirectory, "coe_data.json"),
            (text, error) => _messages.Enqueue((text, error)));
        _weights.LoadOrDownload();
        _menu = new SettingsMenu(Settings, _weights);

        _prophet?.Dispose();
        _prophet = new Prophet(GameController, Graphics, Settings, text => LogError($"Prophecy: {text}", 10));
        return true;
    }

    public override void OnUnload() => Stop();

    public override void OnClose() => Stop();

    public override void OnPluginDestroyForHotReload() => Stop();

    private void Stop()
    {
        _weights?.Dispose();
        _prophet?.Dispose();
        _prophet = null;
    }

    public override void AreaChange(AreaInstance area) => _prophet?.LeaveArea();

    // Nothing is there to draw until the plugin has been turned on once.
    public override void DrawSettings() => _menu?.Draw();

    public override void Render()
    {
        while (_messages.TryDequeue(out var m))
            if (m.Error)
                LogError($"Prophecy: {m.Text}", 10);
            else
                LogMessage($"Prophecy: {m.Text}", 5);

        if (Settings.DumpKey.PressedOnce())
            Dump();

        try
        {
            _prophet?.Render(_weights?.Data);
        }
        catch (Exception e)
        {
            // The same error would come back every frame.
            if (DateTime.UtcNow < _nextError)
                return;
            _nextError = DateTime.UtcNow.AddSeconds(10);
            LogError($"Prophecy: {e}", 10);
        }
    }

    private void Dump()
    {
        try
        {
            var dir = Path.Combine(ConfigDirectory, "Logs");
            Directory.CreateDirectory(dir);
            var file = Path.Combine(dir, $"dump-{DateTime.Now:yyyyMMdd-HHmmss-fff}.txt");
            File.WriteAllText(file, new ItemDump(GameController, _weights?.Data, _prophet).Build());
            LogMessage($"Prophecy: {file}", 5);
        }
        catch (Exception e)
        {
            LogError($"Prophecy: dump failed: {e}", 10);
        }
    }
}

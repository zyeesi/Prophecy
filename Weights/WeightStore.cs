using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace Prophecy.Weights;

/// <summary>
/// Keeps Craft of Exile's data.json on disk and loads it. The site is only contacted when the file is missing or
/// when the user presses the download button.
/// </summary>
public sealed class WeightStore : IDisposable
{
    private const string Site = "https://beta.craftofexile.com/";

    /// <summary>There is a file for each patch of the game. The site's page has the address of the current one.</summary>
    private static readonly Regex Address = new(@"json/poe2/[^""'/\s]+/data\.json(\?v=\d+)?");

    private readonly string _path;
    private readonly Action<string, bool> _log; // message, is error; called from a worker thread
    private readonly CancellationTokenSource _stop = new();
    private int _busy;

    public WeightStore(string path, Action<string, bool> log)
    {
        _path = path;
        _log = log;
    }

    /// <summary>Null until the file is loaded. Replaced as a whole, so a reader never sees half a file.</summary>
    public WeightData Data { get; private set; }

    /// <summary>When the file with the weights was downloaded.</summary>
    public DateTime Saved { get; private set; }

    public bool IsBusy => Volatile.Read(ref _busy) == 1;

    public Task LoadOrDownload() => Run(async () =>
    {
        if (!File.Exists(_path))
        {
            await DownloadFile();
            return;
        }

        Saved = File.GetLastWriteTime(_path);
        Data = WeightData.Parse(await File.ReadAllTextAsync(_path, _stop.Token));
    });

    public Task Download() => Run(DownloadFile);

    private async Task DownloadFile()
    {
        using var handler = new HttpClientHandler { AutomaticDecompression = DecompressionMethods.All };
        using var http = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(60) };
        var page = Address.Match(await http.GetStringAsync(Site + "?game=poe2", _stop.Token));
        if (!page.Success)
            throw new FormatException($"no data file on {Site}");
        _log($"downloading {Site}{page.Value}", false);
        var text = await http.GetStringAsync(Site + page.Value, _stop.Token);
        var data = WeightData.Parse(text); // before the write, so a bad download never replaces a good file

        Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
        var temp = _path + ".tmp";
        await File.WriteAllTextAsync(temp, text, _stop.Token);
        File.Move(temp, _path, true);
        Saved = DateTime.Now;
        Data = data;
        _log($"saved {_path} ({data.Count} weights)", false);
    }

    private Task Run(Func<Task> work)
    {
        if (Interlocked.Exchange(ref _busy, 1) == 1)
            return Task.CompletedTask;
        return Task.Run(async () =>
        {
            try
            {
                await work();
            }
            catch (Exception) when (_stop.IsCancellationRequested)
            {
                // the plugin is unloading
            }
            catch (Exception e)
            {
                _log($"weights failed: {e.GetType().Name} {e.Message}", true);
            }
            finally
            {
                Volatile.Write(ref _busy, 0);
            }
        });
    }

    public void Dispose() => _stop.Cancel();
}

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

namespace Prophecy.Weights;

/// <summary>
/// The mod weights of Craft of Exile's data.json. The game has no weights of its own. The file uses the game's keys: an
/// item's metadata path gives its class, and a class has a weight for each mod key.
/// </summary>
public sealed class WeightData
{
    private static readonly IReadOnlyDictionary<string, int> None = new Dictionary<string, int>();

    private readonly Dictionary<string, int> _classByItem = new();
    private readonly Dictionary<int, Dictionary<string, int>> _byClass = new();

    public int Count => _byClass.Values.Sum(c => c.Count);

    /// <summary>Throws when the text is not the expected file.</summary>
    public static WeightData Parse(string text)
    {
        var start = text.IndexOf('{'); // the file is a script: coedata={...}
        if (start < 0)
            throw new FormatException("no JSON object in the file");
        using var doc = JsonDocument.Parse(text.AsMemory(start).TrimEnd("; \r\n\t"));
        var root = doc.RootElement;
        var data = new WeightData();

        foreach (var item in root.GetProperty("items").GetProperty("entries").EnumerateArray())
            if (item.GetProperty("class") is { ValueKind: JsonValueKind.Number } id)
                data._classByItem[item.GetProperty("key").GetString()!] = id.GetInt32();

        var mods = root.GetProperty("mods").GetProperty("entries").EnumerateArray()
            .ToDictionary(m => m.GetProperty("id").GetInt32().ToString(), m => m.GetProperty("key").GetString()!);
        foreach (var c in root.GetProperty("classmods").EnumerateObject())
        {
            var weights = data._byClass[int.Parse(c.Name)] = new Dictionary<string, int>();
            foreach (var mod in c.Value.EnumerateObject())
                if (mods.TryGetValue(mod.Name, out var key))
                    weights[key] = mod.Value.GetInt32();
        }

        if (data.Count == 0 || data._classByItem.Count == 0)
            throw new FormatException("no weights in the file");
        return data;
    }

    public int? Class(string itemPath) => itemPath != null && _classByItem.TryGetValue(itemPath, out var id) ? id : null;

    /// <summary>The numbers in the file by mod key, placeholders included.</summary>
    public IReadOnlyDictionary<string, int> Raw(string itemPath) =>
        Class(itemPath) is { } id && _byClass.TryGetValue(id, out var weights) ? weights : None;

    /// <summary>Null when it is unknown. The file has 0 or 1 where nobody has measured it: jewels, flasks, waystones...</summary>
    public int? Weight(string itemPath, string modKey) =>
        Raw(itemPath).TryGetValue(modKey, out var weight) && weight > 1 ? weight : null;
}

using System;
using System.Collections.Generic;
using System.Linq;
using ExileCore2;
using ExileCore2.PoEMemory.Components;
using ExileCore2.PoEMemory.MemoryObjects;
using ExileCore2.Shared.Enums;
using Prophecy.Offsets;

namespace Prophecy.Game;

/// <summary>
/// Socketed runes that let an item roll modifiers it normally can't, such as Katla's Gloom ("Can roll Decay modifiers"). The rune
/// gives the item a stat, and Expedition2WarpingRuneStatToTag.dat has the tag that the item gets for it. Each row starts with
/// a reference to the stat.
/// </summary>
public sealed class WarpingRunes
{
    private const string File = "Data/Balance/Expedition2WarpingRuneStatToTag.dat";
    private const int RetryMs = 5000;

    private static readonly GameStat[] Stats =
        Enum.GetValues<GameStat>().Where(s => s.ToString().StartsWith("WarpingRuneAddItemTag", StringComparison.Ordinal)).ToArray();

    private readonly GameController _gc;
    private Dictionary<GameStat, string> _tags = new();
    private long _retryAt;

    public WarpingRunes(GameController gc) => _gc = gc;

    /// <summary>The tags that its runes add. Null when it has such a rune, but the table can't be read.</summary>
    public IReadOnlyList<string> Tags(Entity item)
    {
        if (item.GetComponent<LocalStats>()?.StatDictionary is not { } stats)
            return [];
        var runes = Stats.Where(s => stats.GetValueOrDefault(s) != 0).ToArray();
        if (runes.Length > 0)
            Load();
        return runes.All(_tags.ContainsKey) ? runes.Select(s => _tags[s]).ToArray() : null;
    }

    private void Load()
    {
        if (_tags.Count > 0 || Environment.TickCount64 < _retryAt)
            return;
        _retryAt = Environment.TickCount64 + RetryMs;
        var tags = new Dictionary<GameStat, string>();
        foreach (var row in DatRows.Of(_gc, File))
            if (Id(row) is { } stat && _gc.Files.Stats.records.TryGetValue(stat, out var record) && Id(row + GameOffsets.WarpingRuneTag) is { Length: > 0 } tag)
                tags[record.MatchingStat] = tag;
        _tags = tags;
    }

    /// <summary>The id of the row that a reference is to.</summary>
    private string Id(long reference) => _gc.Memory.ReadStringU(_gc.Memory.Read<long>(_gc.Memory.Read<long>(reference)));
}

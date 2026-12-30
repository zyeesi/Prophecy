using System;
using System.Collections.Generic;
using System.Linq;
using ExileCore2;
using ExileCore2.PoEMemory.Components;
using ExileCore2.PoEMemory.MemoryObjects;
using Prophecy.Crafting;
using Prophecy.Mappings;
using Prophecy.Offsets;

namespace Prophecy.Game;

/// <summary>
/// Which Uniques are Vaal (UniqueOrigins.dat, by name), and which of their modifiers can be replaced
/// (Incursion2MutatedUniqueModsClient.dat, which has one row with a list).
/// </summary>
public sealed class VaalUniques
{
    private const string Origins = "Data/Balance/UniqueOrigins.dat", Replaced = "Data/Balance/Incursion2MutatedUniqueModsClient.dat";
    private const string Vaal = "Vaal", VaalMod = "UniqueMutated"; // what the ids of the modifiers it adds start with
    private const int RetryMs = 5000;

    private readonly GameController _gc;
    private HashSet<string> _vaal = [], _replaceable = []; // names, and keys of mods
    private long _retryAt;

    public VaalUniques(GameController gc) => _gc = gc;

    /// <summary>False when the tables can't be read.</summary>
    public bool Load()
    {
        if ((_vaal.Count == 0 || _replaceable.Count == 0) && Environment.TickCount64 >= _retryAt)
        {
            _retryAt = Environment.TickCount64 + RetryMs;
            var memory = _gc.Memory;
            _vaal = DatRows.Of(_gc, Origins).Where(row => memory.ReadStringU(memory.Read<long>(memory.Read<long>(row + GameOffsets.UniqueOriginOrigin))) == Vaal)
                .Select(row => DatRows.Word(memory, memory.Read<long>(row))).Where(name => !string.IsNullOrEmpty(name)).ToHashSet();
            _replaceable = DatRows.Of(_gc, Replaced).SelectMany(row => DatRows.Ids(memory, row + GameOffsets.MutatedUniqueMods))
                .Where(key => !string.IsNullOrEmpty(key)).ToHashSet();
        }

        return _vaal.Count > 0 && _replaceable.Count > 0;
    }

    /// <summary>What a Vaal Cultivation Orb can do to a Unique.</summary>
    public Cultivation Of(ModCatalog catalog, Entity item)
    {
        var mods = item.GetComponent<Mods>();
        if (!Load() || mods is null or { Address: 0 })
            return null;
        var name = ItemReader.Name(_gc.Memory, mods);
        var records = (mods.ExplicitMods ?? []).Select(m => m.ModRecord).Where(m => m != null).ToList();
        var picture = item.GetComponent<RenderItem>()?.ResourcePath ?? "";
        return new Cultivation(name != null && _vaal.Contains(name), records.Any(m => m.Key.StartsWith(VaalMod, StringComparison.Ordinal)),
            records.Where(m => _replaceable.Contains(m.Key)).Select(m => m.Key).ToArray(),
            VaalUniqueMods.ByPicture.TryGetValue(picture, out var added) ? catalog.Cultivated(added) : []);
    }
}

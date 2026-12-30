using System;
using System.Collections.Generic;
using System.Linq;
using ExileCore2;
using ExileCore2.PoEMemory.FilesInMemory;
using ExileCore2.Shared.Enums;
using ExileCore2.Shared.Interfaces;
using Prophecy.Offsets;

namespace Prophecy.Game;

/// <summary>
/// Which mods an item can roll, from the game's own Mods.dat. Each row has a list of tags and a list with one number
/// per tag; the first tag the item has decides, and 0 means the mod can't roll. HUD's TagChances has the right tags,
/// but reads the numbers from the wrong place (all 0), so they are read here. The game only stores 0 and 1:
/// it says whether a mod can roll, not how likely it is.
/// </summary>
public sealed class ModSpawns
{
    private const int MaxValue = 100_000;

    private readonly Dictionary<string, (string Tag, int Value)[]> _byKey = new();

    public int Read => _byKey.Count;
    /// <summary>Mods whose numbers don't line up with their tags.</summary>
    public int Skipped { get; }

    /// <summary>False when the game changed and the offset has to be scanned again.</summary>
    public bool OffsetFits => Read > Skipped * 10 && _byKey.Values.Any(v => v.Any(t => t.Value > 0));

    public ModSpawns(GameController gc)
    {
        foreach (var mod in gc.Files.Mods.records.Values)
        {
            if (mod is not { Address: not 0, AffixType: ModType.Prefix or ModType.Suffix or ModType.Corrupted, TagChances.Count: > 0 })
                continue;
            var values = ReadValues(gc.Memory, mod);
            if (values == null)
                Skipped++;
            else
                _byKey[mod.Key] = mod.TagChances.Keys.Zip(values, (tag, value) => (tag, value)).ToArray();
        }
    }

    public IReadOnlyList<(string Tag, int Value)> Values(ModsDat.ModRecord mod) =>
        mod?.Key != null && _byKey.TryGetValue(mod.Key, out var v) ? v : Array.Empty<(string, int)>();

    /// <summary>
    /// The kind of mods an item takes. Needed because other kinds (heist, tablets, monsters...) often have the tag
    /// "default", which every item has. Desecrated mods are a kind of their own (Unveiled) and don't roll from orbs.
    /// </summary>
    public static ModDomain DomainOf(HashSet<string> itemTags) =>
        itemTags.Contains("jewel") ? ModDomain.Atlas // HUD's name for it; it holds PoE2's jewel mods
        : itemTags.Contains("flask") ? ModDomain.Flask
        : ModDomain.Item;

    /// <summary>The tag that lets the mod roll on an item with these tags, or null when it can't.</summary>
    public string Match(ModsDat.ModRecord mod, HashSet<string> itemTags)
    {
        if (mod == null || mod.Domain != DomainOf(itemTags))
            return null;
        foreach (var (tag, value) in Values(mod))
            if (itemTags.Contains(tag))
                return value > 0 ? tag : null;
        return null;
    }

    private static int[] ReadValues(IMemory memory, ModsDat.ModRecord mod)
    {
        var bytes = memory.ReadBytes(mod.Address + GameOffsets.ModRecordSpawnValues, 16);
        if (bytes is not { Length: 16 })
            return null;
        var count = BitConverter.ToInt64(bytes, 0);
        var pointer = BitConverter.ToInt64(bytes, 8);
        if (count != mod.TagChances.Count || pointer is <= 0x10000 or >= 0x7FFFFFFFFFFF)
            return null;
        var data = memory.ReadBytes(pointer, (int)count * 4);
        if (data == null || data.Length < count * 4)
            return null;
        var values = new int[count];
        for (var i = 0; i < count; i++)
            if ((values[i] = BitConverter.ToInt32(data, i * 4)) is < 0 or > MaxValue)
                return null;
        return values;
    }
}

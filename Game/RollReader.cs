using System.Collections.Generic;
using System.Linq;
using ExileCore2.PoEMemory.Components;
using ExileCore2.PoEMemory.MemoryObjects;
using ExileCore2.Shared.Enums;
using ExileCore2.Shared.Interfaces;
using Prophecy.Crafting;

namespace Prophecy.Game;

/// <summary>Reads the values of an item's mods, implicit ones first, and what they can be.</summary>
public static class RollReader
{
    private static readonly string[] Order = ["Implicit", "Prefix", "Suffix", "Unique"];

    public static IReadOnlyList<RollLine> Read(IMemory memory, Entity item, ModText text)
    {
        var mods = item?.GetComponent<Mods>();
        if (mods is null or { Address: 0 })
            return [];
        var explicitMods = mods.ExplicitMods ?? new List<ItemMod>();
        return (mods.ImplicitMods ?? new List<ItemMod>()).SelectMany(m => Lines(m, "Implicit", false))
            .Concat(explicitMods.SelectMany((m, i) => Lines(m, m.ModRecord?.AffixType switch
            {
                ModType.Prefix => "Prefix",
                ModType.Suffix => "Suffix",
                _ => "Unique"
            }, ItemFlags.IsFractured(memory, mods, explicitMods, i))))
            .OrderBy(l => System.Array.IndexOf(Order, l.Group)).ToArray();

        IEnumerable<RollLine> Lines(ItemMod mod, string group, bool fractured) => mod.ModRecord == null ? []
            : text.Rolls(mod.ModRecord, mod.Values ?? []).Select((l, i) => RollLine.Make($"{group}|{mod.ModRecord.Key}|{i}", group, l.Text, fractured,
                l.Now, l.Numbers));
    }
}

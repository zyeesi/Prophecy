using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using ExileCore2;
using ExileCore2.PoEMemory.Components;
using ExileCore2.PoEMemory.MemoryObjects;
using ExileCore2.Shared.Enums;
using ExileCore2.Shared.Interfaces;
using Prophecy.Crafting;
using Prophecy.Offsets;

namespace Prophecy.Game;

/// <summary>Reads an item as it is now.</summary>
public static class ItemReader
{
    /// <summary>
    /// The item's tags as the game has them. Not HUD's MoreTagsFromPath: that guesses from the path, and gives a
    /// sceptre the tag "weapon", which lets in a hundred mods it can't roll.
    /// </summary>
    public static HashSet<string> Tags(Entity item)
    {
        var tags = item.GetComponent<Base>()?.Info?.TagsDat?.Select(t => t?.Key)
            .Where(t => !string.IsNullOrEmpty(t)).ToHashSet() ?? new HashSet<string>();
        if (tags.Count > 0)
            tags.Add("default"); // the last entry of a mod's tag list: every item has it
        return tags;
    }

    /// <param name="place">Where it is on the screen.</param>
    public static ItemId Id(IMemory memory, Entity item, Vector2 place)
    {
        var mods = item.GetComponent<Mods>();
        var name = Name(memory, mods);
        // The item level doesn't matter for a unique item: orbs do the same to all with that name.
        var isUnique = name != null && mods.ItemRarity == ItemRarity.Unique;
        return new ItemId(isUnique ? item.Path : $"{item.Path}|{mods?.ItemLevel}", name, (int)MathF.Round(place.X), (int)MathF.Round(place.Y));
    }

    /// <summary>
    /// The name of a unique item, or the random name of a rare one, which it keeps as long as it is rare. As the addresses
    /// of its words, so it is the same in every language. Null for normal and magic items, which have none.
    /// </summary>
    private static string Name(IMemory memory, Mods mods)
    {
        const int size = 16; // of a reference: the word's record, then its file
        const int most = 8;
        if (mods is null or { Address: 0 } || mods.ItemRarity is not (ItemRarity.Rare or ItemRarity.Unique))
            return null;
        var words = mods.ModsStruct.UniqueName;
        var length = words.Last - words.First;
        if (words.First == 0 || length <= 0 || length % size != 0 || length > most * size)
            return null;
        var bytes = memory.ReadBytes(words.First, (int)length);
        return bytes?.Length == length
            ? string.Join(" ", Enumerable.Range(0, bytes.Length / size).Select(i => BitConverter.ToInt64(bytes, i * size).ToString("X")))
            : null;
    }

    /// <summary>By the mod that only Headhunter has, so in any language.</summary>
    public static bool IsHeadhunter(Entity item) =>
        item.GetComponent<Mods>()?.ExplicitMods?.Any(m => m.ModRecord?.Key == "UniqueGainRareMonsterModsOnKill1") == true;

    /// <summary>Null when it isn't an item with mods.</summary>
    public static ItemState Read(GameController gc, Entity item)
    {
        var mods = item?.GetComponent<Mods>();
        if (mods is null or { Address: 0 })
            return null;
        var tags = Tags(item);
        if (tags.Count == 0)
            return null;

        var rarity = mods.ItemRarity switch
        {
            ItemRarity.Normal => Rarity.Normal,
            ItemRarity.Magic => Rarity.Magic,
            ItemRarity.Rare => Rarity.Rare,
            _ => Rarity.Other
        };
        var explicitMods = mods.ExplicitMods ?? new List<ItemMod>();
        // Forgemarks (ReforgedPrefix1) and unrevealed desecrated mods (VeiledPrefix) are here too, and take a slot.
        var affixes = explicitMods.Select((m, i) => (Mod: m, Index: i))
            .Where(m => m.Mod.ModRecord is { AffixType: ModType.Prefix or ModType.Suffix })
            .Select(m => new ExistingMod(m.Mod.ModRecord.Key, m.Mod.ModRecord.AffixType == ModType.Prefix,
                ModCatalog.Groups(m.Mod.ModRecord), ItemFlags.IsFractured(gc.Memory, mods, explicitMods, m.Index),
                ItemFlags.Origin(gc.Memory, m.Mod).HasFlag(ModOrigin.Crafted),
                m.Mod.ModRecord.Key.StartsWith("Veiled", StringComparison.Ordinal) || ItemFlags.Origin(gc.Memory, m.Mod).HasFlag(ModOrigin.Desecrated),
                m.Mod.ModRecord.MinLevel))
            .ToArray();

        int Extra(GameStat stat) => explicitMods.Concat(mods.ImplicitMods ?? new List<ItemMod>())
            .SelectMany(m => (m.ModRecord?.StatNames ?? []).Zip(m.Values ?? []))
            .Where(s => s.First?.MatchingStat == stat).Sum(s => s.Second);

        var enchantments = (mods.ItemMods ?? new List<ItemMod>()).Select(m => m.ModRecord)
            .Where(m => m != null && (m.AffixType == ModType.Corrupted || m.Key.StartsWith(ModCatalog.HeadhunterKeys, StringComparison.Ordinal)));
        var locked = mods.IsMirrored ? "The item is mirrored, so its modifiers can't change"
            : mods.IsSanctified ? "The item is sanctified, so its modifiers can't change"
            : !mods.Identified && rarity != Rarity.Normal ? "The item has to be identified first"
            : null;
        return new ItemState(item.Path, tags, rarity, mods.ItemLevel, affixes,
            Extra(GameStat.LocalMaximumPrefixesAllowed), Extra(GameStat.LocalMaximumSuffixesAllowed), locked, Quality(gc.Memory, mods), item.GetComponent<Base>()?.isCorrupted == true)
            { Enchantments = enchantments.Select(ModCatalog.Groups).ToArray(), TwiceCorrupted = ItemFlags.IsTwiceCorrupted(gc.Memory, item.GetComponent<Base>()) };
    }

    /// <summary>From catalysts. Null when it has none.</summary>
    private static CatalystQuality Quality(IMemory memory, Mods mods)
    {
        var (type, amount) = (memory.Read<long>(mods.Address + GameOffsets.ModsQualityType), memory.Read<int>(mods.Address + GameOffsets.ModsQualityAmount));
        if (type == 0 || amount <= 0)
            return null;
        var tag = DatRows.Ids(memory, memory.Read<long>(type + GameOffsets.QualityTypeEffect) + GameOffsets.ModEffectTags).FirstOrDefault();
        return string.IsNullOrEmpty(tag) ? null : new CatalystQuality(tag, memory.ReadStringU(memory.Read<long>(type + GameOffsets.QualityTypeName)), amount);
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text;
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
    private const string SuffixRune = "Metadata/Items/SoulCores/RuneWarpingAdditionalSuffix"; // Serle's Triumph
    private const string CraftedRune = "Metadata/Items/SoulCores/RuneWarpingAdditionalCraftedMod"; // Astrid's Creativity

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
        return new ItemId(isUnique ? item.Path : $"{item.Path}|{mods?.ItemLevel}", name,
            ((int)MathF.Round(place.X), (int)MathF.Round(place.Y)));
    }

    /// <summary>
    /// The name of a unique item, or the random name of a rare one, which it keeps as long as it is rare. Null for normal and
    /// magic items, which have none. As text: the addresses of the words change when the game loads its tables again.
    /// </summary>
    public static string Name(IMemory memory, Mods mods)
    {
        const int size = 16; // of a reference: the word's record, then its file
        const int most = 8;
        if (mods is null or { Address: 0 } || mods.ItemRarity is not (ItemRarity.Rare or ItemRarity.Unique))
            return null;
        var words = mods.ModsStruct.UniqueName;
        var length = words.Last - words.First;
        if (words.First == 0 || length <= 0 || length % size != 0 || length > most * size)
            return null;
        var texts = Enumerable.Range(0, (int)length / size).Select(i => DatRows.Word(memory, memory.Read<long>(words.First + i * size))).ToArray();
        return texts.Any(string.IsNullOrEmpty) ? null : string.Concat(texts); // the second word starts with a space
    }

    /// <summary>
    /// All that decides what currency can do to an item. When it is the same as before, nothing has to be calculated again.
    /// Null when it isn't an item with mods.
    /// </summary>
    public static string Fingerprint(IMemory memory, Entity item)
    {
        var mods = item?.GetComponent<Mods>();
        if (mods is null or { Address: 0 })
            return null;
        var itemBase = item.GetComponent<Base>();
        var text = new StringBuilder(item.Path);
        void Add<T>(T value) => text.Append('|').Append(value);

        Add(Name(memory, mods));
        Add(mods.ItemRarity);
        Add(mods.ItemLevel);
        Add(mods.Identified);
        Add(mods.IsMirrored);
        Add(mods.IsSanctified);
        Add(itemBase?.isCorrupted);
        Add(ItemFlags.IsTwiceCorrupted(memory, itemBase));
        Add(memory.Read<long>(mods.Address + GameOffsets.ModsQualityType));
        Add(memory.Read<int>(mods.Address + GameOffsets.ModsQualityAmount));
        Add(ItemFlags.FracturedCount(memory, mods));
        foreach (var mod in mods.ItemMods ?? new List<ItemMod>()) // of all kinds
        {
            Add(mod.ModRecord?.Key);
            Add(ItemFlags.OriginByte(memory, mod));
            foreach (var value in mod.Values ?? new List<int>())
                Add(value);
        }

        foreach (var socketed in Socketed(item))
            Add(socketed);
        return text.ToString();
    }

    public static bool HasMods(Entity item) => item.GetComponent<Mods>() is { Address: not 0 };

    /// <summary>The metadata paths of the runes and other items in its sockets.</summary>
    public static IReadOnlyList<string> Socketed(Entity item) =>
        item.GetComponent<Sockets>()?.SocketedItems?.Select(s => s.ItemEntity?.Path).Where(p => p != null).ToArray() ?? [];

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

        var socketed = Socketed(item);
        var enchantments = (mods.ItemMods ?? new List<ItemMod>()).Select(m => m.ModRecord)
            .Where(m => m != null && (m.AffixType == ModType.Corrupted || m.Key.StartsWith(ModCatalog.HeadhunterKeys, StringComparison.Ordinal)));
        var locked = mods.IsMirrored ? "The item is mirrored, so its modifiers can't change"
            : mods.IsSanctified ? "The item is sanctified, so its modifiers can't change"
            : !mods.Identified && rarity != Rarity.Normal ? "The item has to be identified first"
            : null;
        return new ItemState(item.Path, tags, rarity, mods.ItemLevel, affixes,
            Extra(GameStat.LocalMaximumPrefixesAllowed), Extra(GameStat.LocalMaximumSuffixesAllowed) + socketed.Count(p => p == SuffixRune), locked, Quality(gc.Memory, mods), item.GetComponent<Base>()?.isCorrupted == true)
        {
            Enchantments = enchantments.Select(ModCatalog.Groups).ToArray(), TwiceCorrupted = ItemFlags.IsTwiceCorrupted(gc.Memory, item.GetComponent<Base>()),
            CraftedLimit = 1 + socketed.Count(p => p == CraftedRune)
        };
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

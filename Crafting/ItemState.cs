using System.Collections.Generic;

namespace Prophecy.Crafting;

public enum Rarity { Normal, Magic, Rare, Other }

/// <summary>A prefix or suffix that is on the item.</summary>
/// <param name="Crafted">An essence added it.</param>
/// <param name="Desecrated">Revealed or not. An item can have only one of these.</param>
/// <param name="Level">The level the mod needs.</param>
public sealed record ExistingMod(string Key, bool Prefix, string[] Groups, bool Fractured, bool Crafted = false, bool Desecrated = false, int Level = 1);

/// <param name="Path">The metadata path of its base type.</param>
/// <param name="Locked">Why no orb at all works on it (mirrored...), or null.</param>
/// <param name="Quality">From catalysts, or null.</param>
public sealed record ItemState(string Path, HashSet<string> Tags, Rarity Rarity, int ItemLevel,
    IReadOnlyList<ExistingMod> Mods, int ExtraPrefixes, int ExtraSuffixes, string Locked, CatalystQuality Quality = null, bool Corrupted = false)
{
    /// <summary>The groups of each enchantment that corruption added.</summary>
    public IReadOnlyList<string[]> Enchantments { get; init; } = [];

    /// <summary>False for flasks, charms and relics.</summary>
    public bool CanBeRare { get; init; } = true;

    /// <summary>Those of the tags that it has from socketed runes.</summary>
    public IReadOnlyList<string> RuneTags { get; init; } = [];

    /// <summary>How many crafted modifiers it can have.</summary>
    public int CraftedLimit { get; init; } = 1;

    /// <summary>It can't be corrupted again.</summary>
    public bool TwiceCorrupted { get; init; }

    /// <summary>Why orbs that don't work on corrupted items can't be used, or null.</summary>
    public string Unchangeable => Corrupted ? "The item is corrupted, so its modifiers can't change" : Locked;

    /// <summary>How many prefixes or suffixes fit on the item at that rarity.</summary>
    public int Limit(Rarity rarity, bool prefix)
    {
        var limit = rarity switch
        {
            Rarity.Magic => 1,
            Rarity.Rare => Tags.Contains("jewel") ? 2 : 3,
            _ => 0
        };
        return System.Math.Max(0, limit + (prefix ? ExtraPrefixes : ExtraSuffixes));
    }
}

/// <param name="Values">Only the numbers of the text, or the text when it has none.</param>
/// <param name="Number">1 is the best, as in the game's tooltip.</param>
public sealed record ModTier(string Key, int Number, int Level, string Text, string Values);

/// <summary>One mod with all its tiers, best first. Tiers the item's level doesn't allow are included.</summary>
/// <param name="Title">What to call it when it is neither a prefix nor a suffix, else null.</param>
/// <param name="AnyOf">
/// Null for tiers. Else none of them is better than another, so the odds of one don't include those before it, and Number is
/// the game's ID of what it is for. This is the text for all of them.
/// </param>
public sealed record ModFamily(string Key, bool Prefix, string[] Groups, IReadOnlyList<ModTier> Tiers, string Title = null, string AnyOf = null)
{
    public const string Enchantment = "Enchantment", VaalUnique = "Vaal Unique Modifier"; // the game calls them that

    /// <summary>What the game calls the mods of a rune, such as "Decay", when only that rune lets the item roll it. Else null.</summary>
    public string Rune { get; init; }

    /// <summary>What kind of mod it is, such as "lightning" and "attack": what catalysts go by.</summary>
    public IReadOnlyCollection<string> Types { get; init; } = [];
}

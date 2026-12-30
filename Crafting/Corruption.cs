using System.Collections.Generic;
using System.Linq;

namespace Prophecy.Crafting;

/// <summary>What a currency that corrupts may do.</summary>
/// <param name="Odds">Null when nobody knows.</param>
/// <param name="Enchants">It adds one of the enchantments that only come from corruption.</param>
/// <param name="Destroys">The item is gone.</param>
public sealed record Outcome(string Text, double? Odds, bool Enchants = false, bool Destroys = false);

/// <summary>What a Vaal Cultivation Orb can do to a Unique.</summary>
/// <param name="IsVaal">A Vaal Unique, else it becomes another Unique.</param>
/// <param name="IsCultivated">It already has a Vaal Unique Modifier.</param>
/// <param name="Replaceable">The modifiers that can go, by key.</param>
/// <param name="Adds">What can come instead. Empty when that isn't known.</param>
public sealed record Cultivation(bool IsVaal, bool IsCultivated, IReadOnlyList<string> Replaceable, IReadOnlyList<ModFamily> Adds);

/// <summary>
/// The outcomes of a Vaal Orb. They aren't in the game's files: the list is from maxroll.gg (corruption outcomes, 1.0), and
/// that each is as likely is what players say. Only the enchantments are read from the game.
/// </summary>
public static class Corruption
{
    private const double Each = 0.25;

    /// <summary>For the Architect's Orb. The odds are from poe2wiki.net.</summary>
    public static readonly IReadOnlyList<Outcome> Again = [new("Adds another enchantment", 0.5, true), new("Destroys the item", 0.5, Destroys: true)];

    /// <summary>How often a Vaal Cultivation Orb replaces two modifiers and not one. An estimate by players, from poe2wiki.net.</summary>
    public const double ReplacesTwo = 0.2;

    private static readonly HashSet<string> Sockets =
    [
        "Helmet", "Gloves", "Boots", "Body Armour", "Shield", "TowerShield", "Targe", "CrestShield", "Buckler", "Focus",
        "Claw", "Dagger", "One Hand Sword", "One Hand Axe", "One Hand Mace", "Two Hand Sword", "Two Hand Axe", "Two Hand Mace",
        "Bow", "Crossbow", "Spear", "Flail", "Warstaff", "Talisman"
    ];
    private static readonly HashSet<string> Quality = ["Wand", "Staff"];
    private static readonly HashSet<string> NoSockets = ["Amulet", "Ring", "Belt", "Quiver"];

    /// <summary>Empty for a kind of item without known outcomes.</summary>
    /// <param name="itemClass">The id of its class.</param>
    public static IReadOnlyList<Outcome> Of(ItemState item, string itemClass)
    {
        var unique = item.Rarity == Rarity.Other;
        if (itemClass == "Map")
            return
            [
                new("Nothing", null), new("Tier +1 or -1", null), new("All modifiers become prefixes or suffixes", null),
                new("Adds random modifiers (Rare)", null)
            ];

        var jewel = item.Tags.Contains("jewel");
        var special = jewel ? unique ? "Nothing: no special outcome on a Unique jewel" : "Adds or removes a modifier, beyond the limit"
            : Sockets.Contains(itemClass) ? "Adds a socket, beyond the limit"
            : Quality.Contains(itemClass) ? "Raises quality, up to 23%"
            : NoSockets.Contains(itemClass) ? "Nothing: this item can't have sockets"
            : itemClass == "Sceptre" ? "Not known for sceptres" : null;
        if (special == null)
            return [];
        var change = unique ? "Multiplies the values of the modifiers by 0.78 to 1.22"
            : item.Mods.Count > 0 ? "Replaces 1 to 3 modifiers with random ones" : "Nothing: the item has no modifiers to replace";
        return [new("Nothing", Each), new("Adds one of the enchantments", Each, true), new(change, Each), new(special, Each)];
    }
}

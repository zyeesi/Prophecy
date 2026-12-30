using System;
using System.Collections.Generic;
using System.Linq;

namespace Prophecy.Crafting;

/// <summary>The kinds of currency that Prophecy knows. Alloys count as essences.</summary>
public enum OrbKind
{
    Random,
    Essence,
    Desecrate,
    Divine,
    Remove,
    Fracture,
    Corrupt,
    CorruptAgain,
    Cultivate
}

/// <summary>What an orb or essence needs and does.</summary>
/// <param name="Needs">The rarity it can be used on.</param>
/// <param name="Makes">The rarity after it, which decides how many mods fit.</param>
/// <param name="Removes">It first takes one random mod off (Chaos, Perfect and Corrupted essences, alloys).</param>
/// <param name="HasMinLevel">A Greater or Perfect orb: the game has a minimum modifier level for it.</param>
public sealed record Orb(Rarity Needs, Rarity Makes, bool Removes, bool HasMinLevel = false, OrbKind Kind = OrbKind.Random)
{
    public bool IsEssence => Kind == OrbKind.Essence;

    /// <summary>What it adds depends on what the item can roll.</summary>
    public bool NeedsPool => Kind is OrbKind.Random or OrbKind.Essence or OrbKind.Corrupt or OrbKind.CorruptAgain;

    public bool OnCorrupted => Kind is OrbKind.CorruptAgain or OrbKind.Cultivate;

    public bool WorksOn(Rarity rarity) => Kind switch
    {
        OrbKind.Divine => rarity != Rarity.Normal,
        OrbKind.Corrupt or OrbKind.CorruptAgain => true,
        OrbKind.Remove => rarity is Rarity.Magic or Rarity.Rare,
        _ => rarity == Needs
    };

    private const string Root = "Metadata/Items/Currency/";

    private static readonly IReadOnlyDictionary<string, Orb> ByPath = Build();
    private static readonly Orb Upgrading = new(Rarity.Magic, Rarity.Rare, false, Kind: OrbKind.Essence);
    private static readonly Orb Replacing = new(Rarity.Rare, Rarity.Rare, true, Kind: OrbKind.Essence);

    private static readonly Orb Desecrating = new(Rarity.Rare, Rarity.Rare, true, Kind: OrbKind.Desecrate);
    private static readonly Orb Divine = new(Rarity.Other, Rarity.Other, false, Kind: OrbKind.Divine);

    /// <summary>What the names start with. After it comes the kind, such as Life, or a number.</summary>
    private static readonly (string Start, Orb Orb)[] Groups =
    [
        ("CurrencyLesserEssence", Upgrading), ("CurrencyEssence", Upgrading), ("CurrencyGreaterEssence", Upgrading),
        ("CurrencyPerfectEssence", Replacing), ("CurrencyCorruptedEssence", Replacing), ("CurrencyVerisiumAlloy", Replacing),
        ("AbyssalBenchTicket", Desecrating), ("CurrencyModValues", Divine)
    ];

    /// <summary>By metadata path, which is the same in every language. Null for other items.</summary>
    public static Orb Find(string path) => path == null ? null
        : ByPath.GetValueOrDefault(path) ?? Groups.FirstOrDefault(e => path.StartsWith(Root + e.Start, StringComparison.Ordinal)).Orb;

    private static Dictionary<string, Orb> Build()
    {
        var result = new Dictionary<string, Orb>();
        void Add(string name, Orb orb)
        {
            result[Root + name] = orb;
            result[Root + name + "2"] = result[Root + name + "3"] = orb with { HasMinLevel = true };
        }

        Add("CurrencyUpgradeToMagic", new Orb(Rarity.Normal, Rarity.Magic, false));    // Transmutation
        Add("CurrencyAddModToMagic", new Orb(Rarity.Magic, Rarity.Magic, false));      // Augmentation
        Add("CurrencyUpgradeMagicToRare", new Orb(Rarity.Magic, Rarity.Rare, false));  // Regal
        Add("CurrencyAddModToRare", new Orb(Rarity.Rare, Rarity.Rare, false));         // Exalted
        Add("CurrencyRerollRare", new Orb(Rarity.Rare, Rarity.Rare, true));            // Chaos
        result[Root + "CurrencyRemoveMod"] = new Orb(Rarity.Rare, Rarity.Rare, true, Kind: OrbKind.Remove);
        result[Root + "CurrencyFractureRare"] = new Orb(Rarity.Rare, Rarity.Rare, false, Kind: OrbKind.Fracture);
        result[Root + "CurrencyCorrupt"] = new Orb(Rarity.Other, Rarity.Other, false, Kind: OrbKind.Corrupt);
        result[Root + "CurrencyIncursionDoubleCorrupt"] = new Orb(Rarity.Other, Rarity.Other, false, Kind: OrbKind.CorruptAgain); // Architect's Orb
        result[Root + "CurrencyIncursionMutateUnique"] = new Orb(Rarity.Other, Rarity.Other, true, Kind: OrbKind.Cultivate);      // Vaal Cultivation Orb
        return result;
    }
}

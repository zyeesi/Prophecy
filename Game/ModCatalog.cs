using System;
using System.Collections.Generic;
using System.Linq;
using ExileCore2;
using ExileCore2.PoEMemory.FilesInMemory;
using ExileCore2.Shared.Enums;
using Prophecy.Crafting;
using Prophecy.Mappings;
using Prophecy.Offsets;

namespace Prophecy.Game;

/// <summary>
/// Every mod an item can roll, by its tags, as families of tiers. Only the game's own files are used. Reading them
/// takes a moment, so it is made once, off the render thread.
/// </summary>
public sealed class ModCatalog
{
    /// <summary>What the ids of the enchantments start with that only Headhunter can get.</summary>
    public const string HeadhunterKeys = "HeadhunterCorruption";

    private readonly GameController _gc;
    private readonly MonsterModNames _monsterMods;
    private readonly List<ModsDat.ModRecord> _affixes, _corruptions, _headhunter;
    private readonly Dictionary<string, string[]> _types; // of each affix, by key: read once, because the addresses can change
    private readonly Dictionary<string, IReadOnlyList<ModFamily>> _byTags = new(), _enchantments = new();

    public ModSpawns Spawns { get; }
    public ModText Text { get; }
    public RareNames RareNames { get; }

    /// <summary>Why it isn't known what items can roll, or null. The texts are there anyway.</summary>
    public string Problem { get; }

    public ModCatalog(GameController gc)
    {
        _gc = gc;
        _monsterMods = new MonsterModNames(gc);
        Spawns = new ModSpawns(gc);
        if (gc.Files.Mods.records.Count == 0)
            throw new InvalidOperationException("Mods.dat is empty");
        if (!Spawns.OffsetFits)
            Problem = "the modifiers that items can roll can't be read: scan ModRecordSpawnValues with OffsetScanner";
        Text = new ModText(gc);
        RareNames = new RareNames(gc);
        _affixes = gc.Files.Mods.records.Values
            .Where(m => m is { AffixType: ModType.Prefix or ModType.Suffix } && Spawns.Values(m).Count > 0).ToList();
        _types = _affixes.ToDictionary(m => m.Key, m => DatRows.Ids(gc.Memory, m.Address + GameOffsets.ModRecordTypeTags));
        _headhunter = gc.Files.Mods.records.Values.Where(m => m.Key?.StartsWith(HeadhunterKeys, StringComparison.Ordinal) == true).ToList();
        _corruptions = gc.Files.Mods.records.Values.Where(m => m is { AffixType: ModType.Corrupted } && Spawns.Values(m).Count > 0).ToList();
    }

    /// <summary>The enchantments that corruption can add to an item with these tags.</summary>
    /// <param name="headhunter">It is Headhunter, which has five of its own.</param>
    public IReadOnlyList<ModFamily> Enchantments(HashSet<string> tags, bool headhunter)
    {
        var key = Key(tags);
        if (!_enchantments.TryGetValue(key, out var all))
            _enchantments[key] = all = _corruptions.Where(m => Spawns.Match(m, tags) != null)
                .Select(m => Family($"corrupted|{m.Key}", [m]) with { Title = ModFamily.Enchantment }).ToArray();
        return headhunter ? all.Concat(_headhunter.Select(Headhunter)).ToArray() : all; // its names can still be missing, so it isn't kept
    }

    /// <summary>
    /// "When stealing X, instead gain a random Abyss Modifier". X is stored as a number, and any of them is as likely.
    /// </summary>
    private ModFamily Headhunter(ModsDat.ModRecord mod)
    {
        var (_, min, max) = ModText.Stats(mod).First();
        var family = Family($"corrupted|{mod.Key}", [mod]);
        string With(string stolen) => family.Tiers[0].Text.Replace("#", stolen); // a number that isn't shown as one
        return family with
        {
            Title = ModFamily.Enchantment, AnyOf = With($"one of {max - min + 1} modifiers"),
            Tiers = Enumerable.Range(min, max - min + 1).Select(id => (Id: id, Name: _monsterMods.Find(id)))
                .Select(m => family.Tiers[0] with { Number = m.Id, Text = With(m.Name), Values = m.Name }).ToArray()
        };
    }

    /// <param name="runeTags">Those of the tags that the item has from socketed runes. Their mods are families of their own.</param>
    public IReadOnlyList<ModFamily> Families(HashSet<string> tags, IReadOnlyList<string> runeTags)
    {
        var key = Key(tags);
        if (_byTags.TryGetValue(key, out var known))
            return known;

        // Mods that share groups can still be different mods (+levels of fire, of minion skills...), hence the stats.
        // Faster and slower are the same stat, but not tiers of each other.
        return _byTags[key] = _affixes.Select(m => (Mod: m, Tag: Spawns.Match(m, tags))).Where(m => m.Tag != null)
            .GroupBy(m => (Rune: runeTags.Contains(m.Tag) ? m.Tag : null, Key: $"{m.Mod.AffixType}|{string.Join(",", Groups(m.Mod).Order(StringComparer.Ordinal))}|" +
                          string.Join(",", ModText.Stats(m.Mod).Select(s => s.Max < 0 ? $"-{s.Stat.Key}" : s.Stat.Key))), m => m.Mod)
            .Select(g => g.Key.Rune is { } rune ? Family($"{rune}|{g.Key.Key}", g) with { Rune = char.ToUpperInvariant(rune[0]) + rune[1..] } : Family(g.Key.Key, g)).ToArray();
    }

    private static string Key(HashSet<string> tags) => string.Join(",", tags.Order(StringComparer.Ordinal));

    /// <summary>
    /// What an essence can add to an item, as tiers of the families the item can roll. A mod that only comes from essences
    /// is a family of its own.
    /// </summary>
    /// <param name="weight">How likely a mod normally is on the item, by key. For outcomes without a weight of their own.</param>
    public IReadOnlyList<(ModFamily Family, string Key, int Weight)> Added(IReadOnlyList<EssenceMod> table, string itemClass, HashSet<string> tags, IReadOnlyList<string> runeTags, Func<string, int?> weight)
    {
        var result = new List<(ModFamily, string, int)>();
        foreach (var entry in table.Where(e => e.Classes.Contains(itemClass)))
        {
            // Outcomes without a weight (armour, evasion... or strength, dexterity...) have to fit the item's tags.
            var mods = entry.Outcomes.Count > 0 ? entry.Outcomes.Where(o => o.Weight != null || Spawns.Match(Record(o.Mod), tags) != null).ToList() : [(entry.Mod, null)];
            var known = mods.All(m => weight(m.Mod) > 0);
            foreach (var (key, own) in mods)
                if (Record(key) is { } mod)
                    result.Add((Families(tags, runeTags).FirstOrDefault(f => f.Tiers.Any(t => t.Key == key)) ?? Family($"essence|{key}", [mod]), key, own ?? (known ? weight(key) : null) ?? 1));
        }

        return result;
    }

    /// <summary>What a Vaal Cultivation Orb can add, by the keys of the mods.</summary>
    public IReadOnlyList<ModFamily> Cultivated(IEnumerable<string> keys) => keys.Select(Record).Where(m => m != null).Select(m =>
    {
        var family = Family($"cultivated|{m.Key}", [m]) with { Title = ModFamily.VaalUnique };
        return VaalUniqueMods.Texts.TryGetValue(m.Key, out var text)
            ? family with { Tiers = [family.Tiers[0] with { Text = text, Values = text }] } : family;
    }).ToArray();

    /// <summary>The text of any mod, by key.</summary>
    public string TextOf(string key) => Record(key) is { } mod ? Text.Ranges(mod) : key;

    private ModsDat.ModRecord Record(string key) => _gc.Files.Mods.records.TryGetValue(key, out var mod) ? mod : null;

    private ModFamily Family(string key, IEnumerable<ModsDat.ModRecord> mods)
    {
        var tiers = mods.OrderByDescending(m => m.MinLevel).ToList();
        return new ModFamily(key, tiers[0].AffixType == ModType.Prefix, Groups(tiers[0]),
            tiers.Select((m, i) => new ModTier(m.Key, i + 1, m.MinLevel, Text.Ranges(m), Text.Values(m))).ToArray())
            { Types = _types.GetValueOrDefault(tiers[0].Key, []) };
    }

    public static string[] Groups(ModsDat.ModRecord mod) => mod.Groups?.ToArray() ?? Array.Empty<string>();
}

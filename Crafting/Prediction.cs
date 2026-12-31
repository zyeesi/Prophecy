using System;
using System.Collections.Generic;
using System.Linq;

namespace Prophecy.Crafting;

/// <param name="Weight">With what quality adds to it.</param>
/// <param name="Odds">The chance that the orb adds this tier. Null when the weights aren't known.</param>
public sealed record TierOdds(ModTier Tier, int? Weight, bool CanRoll, double? Odds);

public sealed record FamilyOdds(ModFamily Family, IReadOnlyList<TierOdds> Tiers)
{
    /// <summary>The chance of any tier.</summary>
    public double? Odds { get; } = Tiers.Any(t => t.Odds != null) ? Tiers.Sum(t => t.Odds ?? 0) : null;

    /// <summary>The best tier the orb can add now.</summary>
    public TierOdds Best { get; private init; } = Tiers.FirstOrDefault(t => t.CanRoll) ?? Tiers[0];

    /// <summary>False when the orb can't add any tier now, because of what goes.</summary>
    public bool CanRoll { get; } = Tiers.Any(t => t.CanRoll);

    /// <summary>The same mod when the orb can't add it. Its text stays.</summary>
    public FamilyOdds Impossible() => new(Family, Tiers.Select(t => t with { CanRoll = false, Odds = 0 }).ToArray()) { Best = Best };

    /// <summary>The chance of this tier or a better one, by index. 0 for a tier that the orb can't add.</summary>
    public double? AtLeast(int index) =>
        Tiers[index].CanRoll ? UpTo(index) : 0;

    /// <summary>The chance of the tiers up to this one, also when the orb can't add this one itself. Without tiers, only of this one.</summary>
    public double? UpTo(int index) => Odds == null ? null
        : Family.AnyOf != null ? Tiers[index].Odds : Tiers.Take(index + 1).Sum(t => t.Odds ?? 0);

    /// <summary>What to show for the mod as a whole.</summary>
    public string Text => Family.AnyOf ?? Best.Tier.Text;
}

/// <summary>A mod on the item that the orb may pick: to take it off, or to fracture it.</summary>
/// <param name="Key">Of the mod.</param>
public sealed record Removal(string Key, string Text, bool Prefix, double Odds);

/// <summary>One way it can go: which mods are picked together, and what can be added when it is these.</summary>
/// <param name="Keys">Of the mods on the item.</param>
/// <param name="Firsts">What the first added mod can be then. Empty when the orb adds none, or a hidden one.</param>
public sealed record RemovalCase(IReadOnlyList<string> Keys, double Odds, IReadOnlyList<AddedMod> Firsts);

/// <summary>A mod that is added, by the key of its family, and what can be added after it.</summary>
/// <param name="Next">Empty when it is the last one, or there is no room for more.</param>
public sealed record AddedMod(string Key, double Odds, IReadOnlyList<AddedMod> Next);

/// <summary>What an orb can add to an item as it is now, and how likely each mod is.</summary>
public sealed record Prediction
{
    /// <summary>Why the orb can't be used, or null.</summary>
    public string Blocked { get; private init; }
    /// <summary>Those of runes last. Of each kind prefixes first, then the likeliest first.</summary>
    public IReadOnlyList<FamilyOdds> Families { get; private init; } = Array.Empty<FamilyOdds>();
    public int Prefixes { get; private init; }
    public int Suffixes { get; private init; }
    public int PrefixLimit { get; private init; }
    public int SuffixLimit { get; private init; }
    /// <summary>Mods that can roll but have no known weight. Their share is missing, so the other odds are a bit too high.</summary>
    public int Unweighted { get; private init; }

    private const string MarkOfTheAbyssalLord = "EssenceAbyss"; // ...Prefix and ...Suffix, from the Essence of the Abyss

    public OrbKind Kind { get; private init; }
    /// <summary>The odds depend on the weights of the mods.</summary>
    public bool ByWeight => Kind == OrbKind.Random;
    /// <summary>For currency that corrupts or cultivates.</summary>
    public IReadOnlyList<Outcome> Outcomes { get; private init; } = Array.Empty<Outcome>();
    /// <summary>When the orb takes a mod off: which one it can be, prefixes first.</summary>
    public IReadOnlyList<Removal> Removals { get; private init; } = Array.Empty<Removal>();
    /// <summary>The same with what is added after it, because that can depend on what went. Their odds add up to 1.</summary>
    public IReadOnlyList<RemovalCase> Cases { get; private init; } = Array.Empty<RemovalCase>();
    /// <summary>The prefixes and suffixes on the item, by key.</summary>
    public IReadOnlyList<string> Present { get; private init; } = Array.Empty<string>();

    /// <summary>What active omens change.</summary>
    public Omens Omens { get; private init; } = Omens.None;
    /// <summary>What an omen uses up, or null.</summary>
    public CatalystQuality Quality { get; private init; }
    /// <summary>How many mods it adds. The odds of the families are those of being any of them.</summary>
    public int Adds { get; private init; } = 1;
    /// <summary>What the first of them can be, and so on. Empty when it adds only one.</summary>
    public IReadOnlyList<AddedMod> Firsts { get; private init; } = Array.Empty<AddedMod>();

    /// <summary>For an orb that desecrates: the chance that the hidden mod is a prefix.</summary>
    public double Prefix { get; private init; }

    /// <param name="minLevel">The orb's minimum modifier level, or 0.</param>
    public static Prediction Make(ItemState item, Orb orb, int minLevel, IReadOnlyList<ModFamily> pool, Func<ModTier, int?> weight,
        Func<string, string> text = null, Omens omens = null)
    {
        omens ??= Omens.None;
        if (WhyNot(item, orb, omens) is { } reason)
            return Result(item, orb, reason, omens: omens);

        // Chaos takes a random mod off first (not a fractured one), so each mod it may take gives a pool of its own.
        var gone = orb.Removes ? Removable(item, omens) : [];
        var before = orb.Removes
            ? gone.Select(mod => item.Mods.Where(m => !ReferenceEquals(m, mod)).ToList()).ToList()
            : new List<List<ExistingMod>> { item.Mods.ToList() };
        if (before.Count == 0)
            return Result(item, orb, NothingToRemove(item, omens), omens: omens);

        var quality = omens.UsesQuality ? item.Quality : null;
        var choices = pool.Select(family =>
        {
            var tiers = Allowed(family, item.ItemLevel, minLevel).ToHashSet<ModTier>(ReferenceEqualityComparer.Instance);
            var weights = family.Tiers.Select(weight).ToArray();
            var sum = family.Tiers.Zip(weights).Where(t => tiers.Contains(t.First)).Sum(t => (long)(t.Second ?? 0));
            return new Choice(family, tiers, weights, sum, quality != null && family.Types.Contains(quality.Tag) ? quality.Multiplier : 1);
        }).Where(c => c.Tiers.Count > 0).ToList();

        var odds = new Dictionary<string, double>(); // by family, and only those it can add
        var adds = 0;
        var after = before.Select(mods => After(mods, omens.Count)).ToList();
        var firsts = after.SelectMany(mods => mods.Select(first => first with { Odds = first.Odds / before.Count })).ToList();
        Count(firsts, 1, 1);

        // Each one takes a place and its groups, so the next is drawn from what is left.
        List<AddedMod> After(List<ExistingMod> mods, int left) => left == 0 ? [] : Draw(item, orb, choices, mods, omens.Adds)
            .Select(c => new AddedMod(c.Choice.Family.Key, c.Chance,
                After([.. mods, new ExistingMod(c.Choice.Family.Key, c.Choice.Family.Prefix, c.Choice.Family.Groups, false)], left - 1))).ToList();

        void Count(IReadOnlyList<AddedMod> mods, double chance, int number)
        {
            foreach (var mod in mods)
            {
                adds = Math.Max(adds, number);
                odds[mod.Key] = odds.GetValueOrDefault(mod.Key) + chance * mod.Odds;
                Count(mod.Next, chance * mod.Odds, number + 1);
            }
        }

        if (odds.Count == 0)
            return Result(item, orb, pool.Count == 0 ? "No known modifiers for this kind of item"
                : $"The item has no room for a {(omens.Adds is { } prefix ? prefix ? "prefix" : "suffix" : "modifier")} that this currency can add", omens: omens);

        var known = odds.Values.Any(o => o > 0);
        var families = choices.Where(c => odds.ContainsKey(c.Family.Key)).Select(c => new FamilyOdds(c.Family, c.Family.Tiers.Select((tier, i) =>
        {
            var canRoll = c.Tiers.Contains(tier);
            return new TierOdds(tier, c.Weights[i] is { } w ? (int)Math.Round(w * c.Multiplier) : null, canRoll, !known || canRoll && c.Weights[i] == null ? null
                : canRoll && c.Sum > 0 ? odds[c.Family.Key] * (c.Weights[i] ?? 0) / c.Sum : 0);
        }).ToArray()));
        return Result(item, orb, null, families, orb.Removes ? Removed(gone, text) : null, omens: omens, quality: quality, adds: adds, firsts: adds > 1 ? firsts : null,
            cases: gone.Zip(after, (mod, added) => new RemovalCase([mod.Key], 1.0 / gone.Count, added)).ToArray());
    }

    /// <summary>
    /// The same with the odds of the added mods for when one of the marked mods goes, as if an omen made sure of that. Mods
    /// that can't be added then stay, so that the list doesn't change its size. Removals and Cases are still for all of them.
    /// </summary>
    public Prediction Given(Func<string, bool> marked)
    {
        var cases = Cases.Where(c => c.Keys.Any(marked)).ToList();
        var chance = cases.Sum(c => c.Odds);
        if (chance <= 0 || Families.Count == 0)
            return this;
        // Many cases share what can be added.
        var firsts = cases.GroupBy(c => c.Firsts, ReferenceEqualityComparer.Instance)
            .SelectMany(g => g.First().Firsts.Select(m => m with { Odds = m.Odds * g.Sum(c => c.Odds) / chance })).ToList();
        var odds = new Dictionary<string, double>();
        Count(firsts, 1);
        if (odds.Count == 0)
            return this;
        var families = Families.Select(f => !odds.ContainsKey(f.Family.Key) ? f.Impossible() : f.Odds is not > 0 ? f
            : new FamilyOdds(f.Family, f.Tiers.Select(t => t with { Odds = t.Odds * odds[f.Family.Key] / f.Odds }).ToArray()))
            .OrderBy(f => f.Family.Rune, StringComparer.Ordinal).ThenByDescending(f => f.Family.Prefix).ThenByDescending(f => f.Odds ?? -1).ToArray(); // equal ones keep their order
        return this with
        {
            Families = families, Firsts = Firsts.Count > 0 ? firsts : Firsts,
            Unweighted = Unweighted == 0 ? 0 : families.Count(f => f.Tiers.Any(t => t.CanRoll && t.Weight == null))
        };

        void Count(IReadOnlyList<AddedMod> mods, double before)
        {
            foreach (var mod in mods)
            {
                odds[mod.Key] = odds.GetValueOrDefault(mod.Key) + before * mod.Odds;
                Count(mod.Next, before * mod.Odds);
            }
        }
    }

    /// <summary>A mod that an orb could add.</summary>
    /// <param name="Tiers">Those it can have.</param>
    /// <param name="Weights">Of each tier of the family.</param>
    /// <param name="Sum">The weights of the tiers it can have.</param>
    /// <param name="Multiplier">Of the weights, because of quality.</param>
    private sealed record Choice(ModFamily Family, HashSet<ModTier> Tiers, int?[] Weights, long Sum, double Multiplier)
    {
        public double Weight => Sum * Multiplier;
    }

    /// <summary>One mod that is added to these. First it is decided whether it becomes a prefix or a suffix, each as likely, and only then which one by weight.</summary>
    /// <param name="only">Only prefixes (true), only suffixes, or either (null).</param>
    private static List<(Choice Choice, double Chance)> Draw(ItemState item, Orb orb, List<Choice> choices, List<ExistingMod> mods, bool? only)
    {
        var taken = mods.SelectMany(m => m.Groups).ToHashSet();
        bool Open(bool prefix) => (only ?? prefix) == prefix && mods.Count(m => m.Prefix == prefix) < item.Limit(orb.Makes, prefix);
        var (openPrefix, openSuffix) = (Open(true), Open(false));
        var sides = choices.Where(c => (c.Family.Prefix ? openPrefix : openSuffix) && !c.Family.Groups.Any(taken.Contains)).GroupBy(c => c.Family.Prefix).ToList();
        return sides.SelectMany(side =>
        {
            var total = side.Sum(c => c.Weight);
            return side.Select(c => (c, total > 0 ? c.Weight / total / sides.Count : 0));
        }).ToList();
    }

    /// <summary>The mods that an orb may take off. A fractured one stays.</summary>
    private static List<ExistingMod> Removable(ItemState item, Omens omens)
    {
        var mods = item.Mods.Where(m => !m.Fractured && (omens.Removes ?? m.Prefix) == m.Prefix && (!omens.RemovesDesecrated || m.Desecrated)).ToList();
        return omens.RemovesLowest && mods.Count > 0 ? mods.Where(m => m.Level == mods.Min(l => l.Level)).ToList() : mods;
    }

    private static string NothingToRemove(ItemState item, Omens omens) =>
        omens.RemovesDesecrated && !item.Mods.Any(m => m.Desecrated) ? "The item has no desecrated modifier to remove"
        : omens.Removes is { } prefix && item.Mods.Any(m => !m.Fractured) ? $"The item has no {(prefix ? "prefix" : "suffix")} that can be removed"
        : item.Mods.Count == 0 ? "The item has no modifier to remove" : "Every modifier is fractured, so none can be removed";

    /// <summary>
    /// For an orb that desecrates. With room for both a prefix and a suffix the hidden mod is either, as likely, however many
    /// are open. A full item first loses a random mod, and the hidden one takes its place, so it is a prefix when a prefix went.
    /// </summary>
    /// <param name="itemClass">The item's.</param>
    /// <param name="classes">What the orb works on.</param>
    /// <param name="maxItemLevel">0 when the orb has none.</param>
    public static Prediction Desecrate(ItemState item, Orb orb, string itemClass, IReadOnlyList<string> classes, int maxItemLevel,
        Func<string, string> text, Omens omens = null)
    {
        omens ??= Omens.None;
        const int fewClasses = 4; // more don't fit in a message
        bool Open(bool prefix) => (omens.Adds ?? prefix) == prefix && item.Mods.Count(m => m.Prefix == prefix) < item.Limit(orb.Makes, prefix);
        var (openPrefix, openSuffix) = (Open(true), Open(false));
        var full = !openPrefix && !openSuffix;
        // The game always replaces the Mark of the Abyssal Lord, also when there is room.
        var mark = item.Mods.Where(m => !m.Fractured && m.Key.StartsWith(MarkOfTheAbyssalLord, StringComparison.Ordinal)).Take(1).ToList();
        // The hidden mod takes the place of the one that goes, so with an omen only one of the right kind can go.
        var gone = mark.Count > 0 ? mark : full ? item.Mods.Where(m => !m.Fractured && (omens.Adds ?? m.Prefix) == m.Prefix).ToList() : [];

        // All reasons, not only the first.
        var reasons = new List<string>();
        if (WhyNot(item, orb, omens) is { } reason)
            reasons.Add(reason);
        if (!classes.Contains(itemClass))
            reasons.Add($"This currency doesn't work on this kind of item: {itemClass}" +
                        (classes.Count <= fewClasses ? $" (only {string.Join(", ", classes)})" : ""));
        if (maxItemLevel > 0 && item.ItemLevel > maxItemLevel)
            reasons.Add($"Item Level is too high for this currency: {item.ItemLevel}, maximum {maxItemLevel}");
        if (item.Mods.Any(m => m.Desecrated))
            reasons.Add("The item already has a desecrated modifier, and can have only one");
        if (omens is { Conflict: null, Adds: { } adds } && mark.Any(m => m.Prefix != adds))
            reasons.Add($"This combination is not valid:\n{string.Join("\n", omens.Active)}\n" +
                        $"{text?.Invoke(mark[0].Key) ?? mark[0].Key} ({(adds ? "suffix" : "prefix")})");
        if (reasons.Count == 0 && full && gone.Count == 0)
            reasons.Add(omens.Adds is { } side && item.Mods.Any(m => !m.Fractured)
                ? $"The item has no room for a {(side ? "prefix" : "suffix")}, and none that can be removed"
                : "The item is full and every modifier is fractured, so none can be removed");
        return Result(item, orb, Joined(reasons), removals: Removed(gone, text), omens: omens,
            prefix: full || mark.Count > 0 ? gone.Count(m => m.Prefix) / (double)Math.Max(1, gone.Count) : openPrefix && openSuffix ? 0.5 : openPrefix ? 1 : 0);
    }

    /// <summary>For the Orb of Annulment, which takes off one mod.</summary>
    public static Prediction Remove(ItemState item, Orb orb, Func<string, string> text, Omens omens = null)
    {
        omens ??= Omens.None;
        orb = orb with { Makes = item.Rarity };
        var gone = Removable(item, omens);
        return Result(item, orb, WhyNot(item, orb, omens) ?? (gone.Count == 0 ? NothingToRemove(item, omens) : null),
            removals: Removed(gone, text), omens: omens);
    }

    /// <summary>For the Fracturing Orb. A desecrated mod can't be fractured, and so doesn't count for the number it needs.</summary>
    public static Prediction Fracture(ItemState item, Orb orb, Func<string, string> text)
    {
        const int least = 4;
        var possible = item.Mods.Where(m => !m.Desecrated).ToList();
        var reasons = new List<string>();
        if (WhyNot(item, orb) is { } reason)
            reasons.Add(reason);
        if (item.Mods.Any(m => m.Fractured))
            reasons.Add("The item already has a fractured modifier");
        else if (possible.Count < least)
            reasons.Add($"The item needs at least {least} modifiers that can be fractured, and has {possible.Count}" +
                        (possible.Count < item.Mods.Count ? " (a desecrated one can't be)" : ""));
        return Result(item, orb, Joined(reasons), removals: Removed(possible, text));
    }

    /// <summary>For the Vaal Orb.</summary>
    /// <param name="enchantments">What corruption can add to the item. Nobody has measured how likely each is, so each is as likely.</param>
    public static Prediction Corrupt(ItemState item, Orb orb, IReadOnlyList<Outcome> outcomes, IReadOnlyList<ModFamily> enchantments,
        Omens omens = null, string blocked = null)
    {
        omens ??= Omens.None;
        var odds = outcomes.Where(o => o.Enchants).Sum(o => o.Odds);
        var families = enchantments.Where(e => odds > 0 && e.Tiers[0].Level <= item.ItemLevel).ToList();
        return Result(item, orb, blocked ?? WhyNot(item, orb, omens) ?? (outcomes.Count == 0 ? "What this does to this kind of item isn't known" : null),
            families.Select(f => new FamilyOdds(f, f.Tiers.Select(t => new TierOdds(t, null, true, odds / families.Count / f.Tiers.Count)).ToArray())),
            outcomes: outcomes, omens: omens);
    }

    /// <param name="mods">Each is as likely.</param>
    private static Removal[] Removed(IReadOnlyCollection<ExistingMod> mods, Func<string, string> text) =>
        mods.OrderByDescending(m => m.Prefix).Select(m => new Removal(m.Key, text?.Invoke(m.Key) ?? m.Key, m.Prefix, 1.0 / mods.Count)).ToArray();

    /// <summary>
    /// For an essence, which adds one of these mods for certain. A mod can't be added when the item has one of its groups,
    /// even if that one could be taken off.
    /// </summary>
    /// <param name="mods">What it can add to this kind of item, each as a tier of its family.</param>
    /// <param name="text">Of a mod, by key.</param>
    public static Prediction Make(ItemState item, Orb orb, IReadOnlyList<(ModFamily Family, string Key, int Weight)> mods,
        Func<string, string> text, Omens omens = null)
    {
        omens = orb.Removes ? omens ?? Omens.None : Omens.None;
        if (WhyNot(item, orb, omens) is { } reason)
            return Result(item, orb, reason, omens: omens);
        if (item.Mods.Count(m => m.Crafted) is var crafted && crafted >= item.CraftedLimit)
            return Result(item, orb, crafted == 1 ? "The item already has a crafted modifier, and can have only one"
                : $"The item already has {crafted} crafted modifiers, and can't have more", omens: omens);
        if (mods.Count == 0)
            return Result(item, orb, "This currency has no modifier for this kind of item", omens: omens);
        var taken = item.Mods.SelectMany(m => m.Groups).ToHashSet();
        var free = mods.Where(m => !m.Family.Groups.Any(taken.Contains)).ToList();
        if (free.Count == 0)
            return Result(item, orb, "The item already has a modifier of the same group as the one this currency adds", omens: omens);

        // It takes off a random mod, but only one that leaves room for what it adds: with full suffixes, an essence that
        // adds a suffix takes off a suffix.
        ExistingMod[] gone = orb.Removes ? Removable(item, omens).ToArray() : [null];
        if (gone.Length == 0)
            return Result(item, orb, NothingToRemove(item, omens), omens: omens);
        var cases = gone.Select(mod => (Gone: mod, Open: free.Where(m =>
            item.Mods.Count(e => !ReferenceEquals(e, mod) && e.Prefix == m.Family.Prefix) < item.Limit(orb.Makes, m.Family.Prefix)).ToList()))
            .Where(c => c.Open.Sum(m => m.Weight) > 0).ToList();
        if (cases.Count == 0)
            return Result(item, orb, "The item has no room for a modifier that this currency can add", omens: omens);

        double Odds(string key) => cases.Average(c => c.Open.Where(m => m.Key == key).Sum(m => m.Weight) / (double)c.Open.Sum(m => m.Weight));
        var families = cases.SelectMany(c => c.Open).Select(m => m.Family).Distinct().Select(family => new FamilyOdds(family,
            family.Tiers.Select(tier => (Tier: tier, Odds: Odds(tier.Key))).Select(t => new TierOdds(t.Tier, null, t.Odds > 0, t.Odds)).ToArray()));
        return Result(item, orb, null, families, orb.Removes ? Removed(cases.Select(c => c.Gone).ToList(), text) : null, omens: omens,
            cases: !orb.Removes ? null : cases.Select(c => new RemovalCase([c.Gone.Key], 1.0 / cases.Count, c.Open.GroupBy(m => m.Family.Key)
                .Select(g => new AddedMod(g.Key, g.Sum(m => m.Weight) / (double)c.Open.Sum(m => m.Weight), [])).ToArray())).ToArray());
    }

    /// <summary>Why the orb can't be used on the item, whatever it would add. Null when it can.</summary>
    public static string WhyNot(ItemState item, Orb orb, Omens omens = null) =>
        (orb.OnCorrupted ? item.Locked : item.Unchangeable) ?? omens?.Conflict
        ?? (orb.Makes == Rarity.Rare && !item.CanBeRare ? "This kind of item can't be Rare"
            : orb.WorksOn(item.Rarity) ? null : $"This currency needs a {Needs(orb)} item, this one is {Name(item.Rarity)}");

    private static string Needs(Orb orb) => orb.Kind switch
    {
        OrbKind.Divine => "Magic, Rare or Unique",
        OrbKind.Remove => "Magic or Rare",
        _ => Name(orb.Needs)
    };

    private static string Name(Rarity rarity) => rarity == Rarity.Other ? "Unique" : rarity.ToString();

    private static Prediction Result(ItemState item, Orb orb, string blocked, IEnumerable<FamilyOdds> families = null,
        IReadOnlyList<Removal> removals = null, double prefix = 0, IReadOnlyList<Outcome> outcomes = null,
        Omens omens = null, CatalystQuality quality = null, int adds = 1,
        IReadOnlyList<AddedMod> firsts = null, IReadOnlyList<RemovalCase> cases = null)
    {
        var prefixes = item.Mods.Count(m => m.Prefix);
        var sorted = (families ?? []).OrderBy(f => f.Family.Rune, StringComparer.Ordinal).ThenByDescending(f => f.Family.Prefix).ThenByDescending(f => f.Family.AnyOf != null).ThenByDescending(f => f.Odds ?? -1)
            .ThenBy(f => f.Family.Key, StringComparer.Ordinal).ToArray();
        return new Prediction
        {
            Blocked = blocked, Families = sorted, Kind = orb.Kind, Prefix = prefix, Removals = removals ?? Array.Empty<Removal>(),
            Cases = cases ?? (removals ?? []).Select(r => new RemovalCase([r.Key], r.Odds, [])).ToArray(), Present = item.Mods.Select(m => m.Key).ToArray(),
            Unweighted = orb.Kind != OrbKind.Random ? 0 : sorted.Count(f => f.Tiers.Any(t => t.CanRoll && t.Weight == null)),
            Outcomes = outcomes ?? Array.Empty<Outcome>(), Omens = omens ?? Omens.None, Quality = quality, Adds = adds, Firsts = firsts ?? Array.Empty<AddedMod>(),
            Prefixes = prefixes, Suffixes = item.Mods.Count - prefixes,
            PrefixLimit = item.Limit(orb.Makes, true), SuffixLimit = item.Limit(orb.Makes, false)
        };
    }

    /// <summary>For the Architect's Orb. It can't add an enchantment of the same group as one that the item has.</summary>
    /// <param name="classes">The item classes it works on.</param>
    public static Prediction CorruptAgain(ItemState item, Orb orb, string itemClass, IReadOnlyList<string> classes, IReadOnlyList<ModFamily> enchantments)
    {
        var reasons = new List<string>();
        if (WhyNot(item, orb) is { } reason)
            reasons.Add(reason);
        if (!item.Corrupted)
            reasons.Add("The item isn't corrupted");
        if (!classes.Contains(itemClass))
            reasons.Add($"This currency doesn't work on this kind of item: {itemClass}");
        if (item.TwiceCorrupted)
            reasons.Add("The item is already Twice Corrupted");
        return Corrupt(item, orb, Corruption.Again, enchantments.Where(e => !item.Enchantments.Any(groups => groups.Intersect(e.Groups).Any())).ToList(),
            blocked: Joined(reasons));
    }

    /// <summary>For the Vaal Cultivation Orb. Each modifier that can go, and each that can come, is as likely.</summary>
    public static Prediction Cultivate(ItemState item, Orb orb, Cultivation unique, Func<string, string> text)
    {
        var reasons = new List<string>();
        if (WhyNot(item, orb) is { } reason)
            reasons.Add(reason);
        if (item.Rarity == Rarity.Other && !unique.IsVaal)
            reasons.Add(item.Corrupted ? "Not a Vaal Unique, so it can't be modified while corrupted"
                : "Not a Vaal Unique: it will become another random Unique of the same item class, and corrupted");
        else if (item.Rarity == Rarity.Other)
        {
            if (!item.Corrupted)
                reasons.Add("This Vaal Unique isn't corrupted. Only corrupted ones get their modifiers replaced");
            if (unique.IsCultivated)
                reasons.Add("The item already has a Vaal Unique Modifier");
            else if (unique.Replaceable.Count == 0)
                reasons.Add("The item has no modifier that can be replaced");
            else if (unique.Adds.Count == 0 && item.Corrupted)
                reasons.Add("Which modifiers this Vaal Unique can get isn't known");
        }

        if (reasons.Count > 0)
            return Result(item, orb, Joined(reasons));

        var (gone, pool) = (unique.Replaceable, unique.Adds);
        var two = gone.Count > 1 && pool.Count > 1 ? Corruption.ReplacesTwo : 0;
        var each = 1 + two; // how many are replaced on average
        // The same one can't come twice.
        var afterOne = pool.Select(f => new AddedMod(f.Key, 1.0 / pool.Count, [])).ToArray();
        var afterTwo = two == 0 ? [] : pool.Select(f => new AddedMod(f.Key, 1.0 / pool.Count,
            pool.Where(o => o != f).Select(o => new AddedMod(o.Key, 1.0 / (pool.Count - 1), [])).ToArray())).ToArray();
        var firsts = afterOne.Select(m => m with { Odds = m.Odds * (1 - two) }).Concat(afterTwo.Select(m => m with { Odds = m.Odds * two }));
        var pairs = two == 0 ? [] : gone.SelectMany((a, i) => gone.Skip(i + 1).Select(b => new[] { a, b })).ToArray();
        var cases = gone.Select(key => new RemovalCase([key], (1 - two) / gone.Count, afterOne))
            .Concat(pairs.Select(pair => new RemovalCase(pair, two / pairs.Length, afterTwo)));
        return Result(item, orb, null, pool.Select(f => new FamilyOdds(f, f.Tiers.Select(t => new TierOdds(t, null, true, each / pool.Count)).ToArray())),
            gone.Select(key => new Removal(key, text(key), false, each / gone.Count)).ToArray(),
            outcomes: two > 0 ? [new("Replaces one modifier", 1 - two), new("Replaces two modifiers", two)] : [],
            adds: two > 0 ? 2 : 1, firsts: firsts.ToArray(), cases: cases.ToArray());
    }

    private static string Joined(List<string> reasons) => reasons.Count > 0 ? string.Join("\n", reasons) : null;

    /// <summary>
    /// The tiers an orb can add: up to the item's level, and from the orb's minimum level. A mod whose best possible
    /// tier is below the minimum isn't left out: it rolls that tier.
    /// </summary>
    public static IEnumerable<ModTier> Allowed(ModFamily family, int itemLevel, int minLevel)
    {
        var possible = family.Tiers.Where(t => t.Level <= itemLevel).ToList(); // best first
        var high = possible.Where(t => t.Level >= minLevel).ToList();
        return high.Count > 0 ? high : possible.Take(1);
    }
}

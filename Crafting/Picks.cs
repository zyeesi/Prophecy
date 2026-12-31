using System;
using System.Collections.Generic;
using System.Linq;

namespace Prophecy.Crafting;

/// <summary>A mod the user wants, with its worst tier that is still good enough.</summary>
/// <param name="Key">The mod's ModFamily.Key.</param>
/// <param name="Tier">By index, 0 is the best.</param>
public sealed record Pick(string Key, bool Prefix, int Tier, ModTier Text, string Title = null, string Rune = null);

/// <summary>A mod on the item that the user wants to lose, or to fracture.</summary>
/// <param name="Key">Of the mod.</param>
public sealed record Mark(string Key, string Text, bool Fracture);

/// <summary>The mods picked for one item, in the order they were picked.</summary>
public sealed class Picks
{
    private readonly List<Pick> _all = new();
    private readonly List<RollPick> _rolls = new();
    private readonly List<Mark> _marks = new();

    public IReadOnlyList<Pick> All => _all;
    /// <summary>For the Divine Orb.</summary>
    public IReadOnlyList<RollPick> Rolls => _rolls;
    public bool IsEmpty => _all.Count == 0 && _rolls.Count == 0 && _marks.Count == 0;

    /// <summary>Goes up with each change.</summary>
    public int Version { get; private set; }

    public Picks Copy()
    {
        var copy = new Picks();
        copy._all.AddRange(_all);
        copy._rolls.AddRange(_rolls);
        copy._marks.AddRange(_marks);
        return copy;
    }

    public Pick Find(string key) => _all.Find(p => p.Key == key);

    /// <summary>
    /// Moves the pick of a mod through the tiers that the orb can add. It goes round, with "not picked" between the lowest
    /// tier and the best: from there, down gives the best tier and up the lowest.
    /// </summary>
    /// <param name="notches">Down is positive.</param>
    public void Scroll(FamilyOdds family, int notches)
    {
        if (notches == 0)
            return;
        var tiers = Enumerable.Range(0, family.Tiers.Count).Where(i => family.Tiers[i].CanRoll).ToList();
        var none = tiers.Count; // the place after the lowest tier, and so also the one before the best
        var at = _all.FindIndex(p => p.Key == family.Family.Key);
        // With another orb the picked tier may be one that can't roll: go on from the closest better one that can.
        var from = at < 0 ? none : tiers.FindLastIndex(i => i <= _all[at].Tier);
        var to = ((from + notches) % (none + 1) + none + 1) % (none + 1);
        Version++;
        if (to == none)
        {
            if (at >= 0)
                _all.RemoveAt(at);
            return;
        }

        var pick = new Pick(family.Family.Key, family.Family.Prefix, tiers[to], family.Tiers[tiers[to]].Tier,
            family.Family.Title, family.Family.Rune);
        if (at < 0)
            _all.Add(pick);
        else
            _all[at] = pick;
    }

    /// <summary>Each notch marks the mod, or takes the mark off.</summary>
    public void Scroll(Removal removal, bool fracture, int notches)
    {
        if (notches % 2 == 0)
            return;
        Version++;
        if (_marks.RemoveAll(m => m.Key == removal.Key && m.Fracture == fracture) == 0)
            _marks.Add(new Mark(removal.Key, removal.Text, fracture));
    }

    public bool IsMarked(string key, bool fracture) => _marks.Exists(m => m.Key == key && m.Fracture == fracture);

    /// <summary>Forgets the marks of mods that are gone, or they would come back with the mod.</summary>
    /// <param name="present">The mods on the item, by key.</param>
    public void KeepMarks(IReadOnlyList<string> present)
    {
        if (_marks.RemoveAll(m => !present.Contains(m.Key)) > 0)
            Version++;
    }

    /// <summary>With the odds of the added mods for when a marked mod goes, or as it is without marks.</summary>
    public Prediction Given(Prediction prediction) =>
        _marks.Count == 0 ? prediction : prediction.Given(key => IsMarked(key, prediction.Kind == OrbKind.Fracture));

    /// <summary>The marks that matter for this orb. Also those it can't pick now, because of an omen for example.</summary>
    public IReadOnlyList<Mark> Marks(Prediction prediction) => prediction.Cases.Count == 0 ? []
        : _marks.Where(m => m.Fracture == (prediction.Kind == OrbKind.Fracture) &&
            (prediction.Present.Contains(m.Key) || prediction.Removals.Any(r => r.Key == m.Key))).ToArray();

    public RollPick FindRoll(string key) => _rolls.Find(p => p.Key == key);

    /// <summary>
    /// Moves the value wanted for a line along a bar that has its values twice, with the lowest in the middle. On the right
    /// it is that value or a higher one, on the left that value or a lower one. Up goes to the right. It starts in the
    /// middle. One notch past either end does nothing, in case the wheel went too far, and the next removes the pick.
    /// </summary>
    /// <param name="notches">Down is positive.</param>
    public void Scroll(RollLine line, int notches)
    {
        if (notches == 0 || !line.CanRoll)
            return;
        var count = line.Stops.Count;
        // The places on the bar: 0 and up is the right side, -1 and down the left side, both from the lowest value.
        int Place(RollPick pick) => (line.IndexOf(pick.Value) + (pick.Beyond ? 1 : 0)) is var place && pick.Lower ? -1 - place : place;
        var at = _rolls.FindIndex(p => p.Key == line.Key);
        // The first notch goes to the lowest value, on the side it is moved to.
        var to = at < 0 ? (notches < 0 ? -1 : 0) - notches : Place(_rolls[at]) - notches;
        var place = to < 0 ? -1 - to : to; // from the middle
        if (place > count)
        {
            if (at >= 0)
                _rolls.RemoveAt(at);
            return;
        }

        var pick = new RollPick(line.Key, line.Stops[Math.Min(place, count - 1)], to < 0, place == count);
        if (at < 0)
            _rolls.Add(pick);
        else
            _rolls[at] = pick;
    }

    /// <summary>The chance that one Divine Orb gives every picked line a value that is good enough. They roll independently.</summary>
    public double AllRolls(IReadOnlyList<RollLine> lines) => lines.Aggregate(1.0, (chance, line) =>
        line.CanRoll && FindRoll(line.Key) is { } pick ? chance * line.Chance(pick) : chance);

    /// <summary>The chance of the picked tier or a better one. 0 when the orb can't add the mod now, null without weights.</summary>
    public static double? Odds(Pick pick, Prediction prediction) =>
        prediction.Families.FirstOrDefault(f => f.Family.Key == pick.Key) is { } family ? family.UpTo(pick.Tier) : 0;

    /// <summary>
    /// The chance that at least this many of the mods that the orb adds are among them. Null when it isn't known.
    /// </summary>
    public double? Matches(Prediction prediction, int least)
    {
        if (Shares(prediction) is not { } shares)
            return null;
        if (prediction.Firsts.Count == 0) // it adds one mod, so the chances add up
            return least > 1 ? 0 : _all.Sum(p => Odds(p, prediction));
        return Chance(prediction.Firsts, least, shares);
    }

    /// <summary>The chance that a marked mod goes, or is fractured.</summary>
    public double Removes(Prediction prediction) => Wanted(prediction, false).Sum(c => c.Odds);

    /// <summary>The chance that no other mod than a marked one goes.</summary>
    public double RemovesOnlyMarked(Prediction prediction) => Wanted(prediction, true).Sum(c => c.Odds);

    /// <summary>
    /// The chance that a marked mod goes and a picked one is added. Not the two chances multiplied: what can be added depends
    /// on what went. Null when it isn't known.
    /// </summary>
    /// <param name="onlyMarked">No other mod than a marked one may go.</param>
    public double? RemovesAndMatches(Prediction prediction, bool onlyMarked) => Shares(prediction) is not { } shares ? null
        : Wanted(prediction, onlyMarked).Sum(c => c.Odds * Chance(c.Firsts, 1, shares));

    private IEnumerable<RemovalCase> Wanted(Prediction prediction, bool onlyMarked) =>
        prediction.Cases.Where(c => Marked(prediction, c) is var marked && (onlyMarked ? marked == c.Keys.Count : marked > 0));

    private int Marked(Prediction prediction, RemovalCase removed) => removed.Keys.Count(k => IsMarked(k, prediction.Kind == OrbKind.Fracture));

    /// <summary>
    /// How much of each picked mod's chance is in the tiers that are good enough. It is the same whichever comes first, and
    /// whatever is removed. Null without weights.
    /// </summary>
    private Dictionary<string, double> Shares(Prediction prediction)
    {
        var picked = _all.Select(p => (Pick: p, Family: prediction.Families.FirstOrDefault(f => f.Family.Key == p.Key))).Where(p => p.Family != null).ToList();
        return picked.Any(p => p.Family.Odds == null) ? null
            : picked.ToDictionary(p => p.Pick.Key, p => p.Family.Odds > 0 ? p.Family.UpTo(p.Pick.Tier).Value / p.Family.Odds.Value : 0);
    }

    /// <summary>The chance that at least so many of these mods are good enough.</summary>
    private static double Chance(IReadOnlyList<AddedMod> mods, int need, Dictionary<string, double> shares) => need == 0 ? 1
        : mods.Sum(m => m.Odds * (shares.GetValueOrDefault(m.Key) is var share and > 0
            ? share * Chance(m.Next, need - 1, shares) + (1 - share) * Chance(m.Next, need, shares) : Chance(m.Next, need, shares)));
}

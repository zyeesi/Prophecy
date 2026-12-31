using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Numerics;
using ExileCore2;
using Hexa.NET.ImGui;
using Prophecy.Crafting;
using Color = System.Drawing.Color;

namespace Prophecy.UI;

/// <summary>
/// Draws a card beside the item's label, as high as the label: the mods that may be removed, and under them the possible mods
/// in a list. Below that are the tiers of the selected one. Beside the card is a panel with the picked mods and their total.
/// </summary>
public sealed unsafe class Panels
{
    private readonly record struct Cell(string Text, Color Color, bool Right = false);

    /// <param name="Family">The index of the mod it is for, or -1.</param>
    private sealed record Row(Cell[] Cells, int Family = -1);

    private sealed record Table(List<Row> Rows, float[][] Sizes, float[] Columns, float Line, float Width)
    {
        /// <summary>How many rows there is room for. The rest are reached by scrolling.</summary>
        public int Shown { get; init; } = Rows.Count;

        public float Height(int rows) => rows * Line + Pad * 2;
    }

    private const float Pad = 8, Gap = 14, BarWidth = 3;
    private const int TierTitles = 2; // rows above the first tier
    private const int Reminder = int.MaxValue; // a row that can't be selected and isn't a title
    private static readonly Color Title = Color.FromArgb(255, 231, 180, 120);
    private static readonly Color Normal = Color.FromArgb(255, 200, 200, 200);
    private static readonly Color Good = Color.FromArgb(255, 136, 136, 255);
    private static readonly Color Dim = Color.FromArgb(255, 110, 110, 110);
    private static readonly Color Warn = Color.FromArgb(255, 230, 120, 90);
    private static readonly Color Chosen = Color.FromArgb(255, 150, 200, 130);
    private static readonly Color Select = Color.FromArgb(255, 70, 60, 35);

    private const float BarHeight = 14;

    private readonly Graphics _graphics;
    private readonly ProphecySettings _settings;
    private ((Prediction, Picks, int Version, nint Font, float FontSize, int MinRows, bool Weights) For, Table Mods, float Width, float TiersHeight) _measured;
    private ImDrawListPtr _list;
    private float _fontSize;

    public Panels(Graphics graphics, ProphecySettings settings)
    {
        _graphics = graphics;
        _settings = settings;
    }

    /// <param name="selected">Whose tiers to show.</param>
    /// <param name="removal">The selected one of those that may be removed. -1 when the selection is in the list of mods.</param>
    public void Draw(Prediction prediction, int selected, int removal, Picks picks, bool weightsLoaded, Rect label, Vector2 screen)
    {
        using var _ = Begin();
        if (prediction.Blocked != null)
        {
            Notice(prediction.Blocked, label, screen);
            return;
        }

        if (prediction.Kind == OrbKind.Desecrate) // what it adds stays hidden
        {
            DrawRemovals([.. Desecrated(prediction, picks), .. OmenRows(prediction.Omens, prediction)]);
            return;
        }

        if (prediction.Kind is OrbKind.Remove or OrbKind.Fracture)
        {
            DrawRemovals([.. Removed(prediction, picks), .. OmenRows(prediction.Omens, prediction)]);
            return;
        }

        var families = prediction.Families;
        if (families.Count == 0)
        {
            if (prediction.Outcomes.Count == 0)
                Notice("No modifier can be added", label, screen);
            else
            {
                var only = Measure([.. Outcomes(prediction), .. OmenRows(prediction.Omens, prediction)]);
                DrawTable(only, Layout.Place(Size(only), 0, label, screen));
            }

            return;
        }

        var (mods, width, tiersHeight) = MeasureAll(prediction, picks, weightsLoaded);
        var tiers = MeasureTiers(prediction, families[selected], weightsLoaded);
        var removed = prediction.Removals.Count > 0 ? Measure(Removed(prediction, picks)) : null;
        var (card, under) = DrawCard(mods, selected, tiers, Math.Max(width, removed?.Width ?? 0), tiersHeight, label, screen, above: removed, selectedAbove: removal);
        var picked = picks.Find(families[selected].Family.Key)?.Tier;
        DrawLower(tiers, card, under, picked + TierTitles);

        var others = new List<Rect> { label };
        if (prediction.Outcomes.Count > 0)
            others.Add(DrawBeside(Measure(Outcomes(prediction)), card, others, screen));
        if (OmenRows(prediction.Omens, prediction) is { Count: > 0 } omens)
            others.Add(DrawBeside(Measure(omens), card, others, screen));
        DrawPicked(card, under, others);
        return;

        // Only what may be removed, without a list of mods.
        void DrawRemovals(List<Row> rows)
        {
            var table = Measure(rows);
            var at = Layout.Place(Size(table), 0, label, screen);
            DrawTable(table, at, removal);
            DrawPicked(new Rect(at.X, at.Y, Size(table).X, Size(table).Y), at.Y, [label]);
        }

        void DrawPicked(Rect beside, float level, List<Rect> taken)
        {
            if ((prediction.Families.Count == 0 || picks.All.Count == 0) && picks.Marks(prediction).Count == 0)
                return;
            var (rows, totals) = Picked(prediction, picks);
            DrawTotal(Measure(rows), totals, beside, level, taken, screen);
        }
    }

    /// <summary>For the Divine Orb: the values of the item's mods.</summary>
    /// <param name="selected">Of the lines that can roll.</param>
    public void Draw(IReadOnlyList<RollLine> lines, int selected, Picks picks, Omens omens, Rect label, Vector2 screen)
    {
        using var _ = Begin();
        var rolling = lines.Where(l => l.CanRoll).ToList();
        var list = Measure(Lines(lines, picks));
        var details = rolling.Select(l => Measure(Values(l, picks.FindRoll(l.Key)))).ToList(); // as high for each
        var extra = BarHeight + list.Line * 2; // the bar, the numbers of its ends, and the picked one
        var lowerHeight = details[selected].Height(details[selected].Rows.Count) + extra;
        var (card, under) = DrawCard(list, selected, details[selected], Math.Max(list.Width, details.Max(d => d.Width)), lowerHeight, label, screen,
            extra);
        DrawLower(details[selected], card, under, null);
        DrawBar(rolling[selected], picks.FindRoll(rolling[selected].Key), card, list.Line);
        var others = new List<Rect> { label };
        if (OmenRows(omens) is { Count: > 0 } rows)
            others.Add(DrawBeside(Measure(rows), card, others, screen));
        if (rolling.Any(l => picks.FindRoll(l.Key) != null))
            DrawTotal(Measure(PickedRolls(rolling, picks)), 1, card, under, others, screen);
    }

    /// <summary>The list, and the frame and line of what goes under it.</summary>
    /// <param name="lowerHeight">What the lower part needs at most.</param>
    /// <param name="extra">Room under the rows of the lower part.</param>
    /// <param name="above">What goes above the list, or null.</param>
    /// <param name="selectedAbove">The selected one there, instead of the one in the list. Or -1.</param>
    private (Rect Card, float Under) DrawCard(Table list, int selected, Table lower, float width, float lowerHeight, Rect label, Vector2 screen,
        float extra = 0, Table above = null, int selectedAbove = -1)
    {
        var count = list.Rows.Count;
        var top = above?.Height(above.Rows.Count) ?? 0;
        var (visible, height) = Layout.List(count, list.Line, Pad, top, lowerHeight, label.Height, screen.Y, _settings.MinRows.Value);

        var corner = Layout.Place(new Vector2(width, top + height), lowerHeight, label, screen);
        Frame(corner, new Vector2(width, top + height + lower.Height(lower.Shown) + extra));
        if (above != null)
            DrawRows(above, corner, width, selectedAbove);
        var at = corner + new Vector2(0, top);
        if (above != null)
            _list.AddLine(at, at + new Vector2(width, 0), Paint(Dim));

        var selectedRow = list.Rows.FindIndex(r => r.Family == selected);
        var first = Layout.First(selectedRow, count, visible);
        var title = list.Rows.FindLastIndex(first, r => r.Family < 0);
        for (var i = 0; i < visible; i++)
        {
            var row = i == 0 ? title : first + i; // the title of what is at the top stays there
            DrawRow(list, row, at + new Vector2(0, Pad + i * list.Line), width, selectedAbove < 0 && row == selectedRow);
        }

        DrawScroll(new Rect(at.X, at.Y, width, height), first, visible, count);
        var under = at + new Vector2(0, height);
        _list.AddLine(under, under + new Vector2(width, 0), Paint(Dim));
        return (new Rect(corner.X, corner.Y, width, top + height + lowerHeight), under.Y);
    }

    private void DrawLower(Table table, Rect card, float under, int? selectedRow)
    {
        // The titles stay, and the picked row stays in the middle of the others.
        var (visible, count) = (table.Shown - TierTitles, table.Rows.Count - TierTitles);
        var first = Layout.First((selectedRow ?? TierTitles) - TierTitles, count, visible);
        for (var i = 0; i < table.Shown; i++)
        {
            var row = i < TierTitles ? i : i + first;
            DrawRow(table, row, new Vector2(card.X, under + Pad + i * table.Line), card.Width, selectedRow == row);
        }

        var top = under + Pad + TierTitles * table.Line;
        DrawScroll(new Rect(card.X, top, card.Width, visible * table.Line), first, visible, count);
    }

    /// <summary>At the right edge: which part of the rows is visible. Nothing when all are.</summary>
    private void DrawScroll(Rect area, int first, int visible, int count)
    {
        if (visible >= count)
            return;
        var bar = (area.Height - 2) / count;
        var top = new Vector2(area.Right - 1 - BarWidth, area.Y + 1 + first * bar);
        _list.AddRectFilled(top, top + new Vector2(BarWidth, visible * bar), Paint(Dim));
    }

    /// <summary>
    /// At the bottom of the card: the values twice, with the lowest in the middle. The right side is for a value or higher,
    /// the left side for a value or lower. What is good enough is coloured, and what the item has now is marked on both.
    /// </summary>
    private void DrawBar(RollLine line, RollPick pick, Rect card, float lineHeight)
    {
        const float handle = 3;
        var (low, high) = (Position(line, line.Values[0].Value), Position(line, line.Values[^1].Value));
        var y = card.Bottom - Pad / 2 - lineHeight * 2 - BarHeight / 2;
        var (left, right) = (card.X + Pad + handle, card.Right - Pad - handle);
        var middle = (left + right) / 2;
        float X(double value, bool lower) => middle + (right - middle) * (float)Math.Clamp(line.Part(value), 0, 1) * (lower ? -1 : 1);
        void Box(float from, float to, float half, Color color) =>
            _list.AddRectFilled(new Vector2(from, y - half), new Vector2(to, y + half), Paint(color));

        Box(left, right, 1, Dim);
        if (pick != null)
            Box(X(pick.Value, pick.Lower), pick.Lower ? middle : right, 2, Chosen);
        Box(middle - 1, middle + 1, 6, Dim);
        if (line.Now is { } now)
            foreach (var lower in new[] { false, true })
                Box(X(now, lower) - 1, X(now, lower) + 1, 4, Normal);
        if (pick != null)
            Box(X(pick.Value, pick.Lower) - handle, X(pick.Value, pick.Lower) + handle, 6, Chosen);

        var top = y + BarHeight / 2;
        Text(high, left - handle, 0);
        Text(low, middle, 0.5f);
        Text(high, right + handle, 1);
        if (pick != null)
        {
            // Under the handle, but not past the edges of the card.
            var text = Position(line, pick.Value);
            var half = MeasureText(text).X / 2;
            top += lineHeight;
            Text(text, Math.Clamp(X(pick.Value, pick.Lower), left - handle + half, right + handle - half), 0.5f, Chosen);
        }

        void Text(string text, float x, float align, Color? color = null) => _list.AddText(ImGui.GetFont().Handle, _fontSize,
            new Vector2(x - MeasureText(text).X * align, top), Paint(color ?? Normal), text);
    }

    private static Vector2 Size(Table table) => new(table.Width, table.Height(table.Rows.Count));

    /// <param name="selected">The index of the selected mod, or -1.</param>
    private void DrawTable(Table table, Vector2 at, int selected = -1)
    {
        Frame(at, Size(table));
        DrawRows(table, at, table.Width, selected);
    }

    /// <param name="selected">The index of the selected mod, or -1.</param>
    private void DrawRows(Table table, Vector2 at, float width, int selected)
    {
        for (var i = 0; i < table.Rows.Count; i++)
            DrawRow(table, i, at + new Vector2(0, Pad + i * table.Line), width, selected >= 0 && table.Rows[i].Family == selected);
    }

    /// <summary>Beside the list. Returns where it is.</summary>
    private Rect DrawBeside(Table table, Rect card, List<Rect> others, Vector2 screen)
    {
        var size = Size(table);
        var at = Layout.Beside(size, card, card.Y, others, screen);
        DrawTable(table, at);
        return new Rect(at.X, at.Y, size.X, size.Y);
    }

    /// <summary>What is picked, beside the lower part of the card.</summary>
    /// <param name="totals">How many rows at the end are totals.</param>
    private void DrawTotal(Table table, int totals, Rect card, float level, List<Rect> others, Vector2 screen)
    {
        var first = table.Rows.Count - totals;
        var size = new Vector2(table.Width, table.Height(table.Rows.Count) + Pad);
        var at = Layout.Beside(size, card, level, others, screen);
        Frame(at, size);
        for (var i = 0; i < table.Rows.Count; i++)
            DrawRow(table, i, at + new Vector2(0, Pad + i * table.Line + (i >= first ? Pad : 0)), size.X, false);
        var line = at + new Vector2(0, Pad + first * table.Line + Pad / 2 - 1);
        _list.AddLine(line, line + new Vector2(size.X, 0), Paint(Dim));
    }

    /// <summary>
    /// The mods, and the width and height that the card needs at most, whichever mod is selected. The card is placed for
    /// that, so that it stays where it is when the selection changes.
    /// </summary>
    private (Table Mods, float Width, float TiersHeight) MeasureAll(Prediction p, Picks picks, bool weightsLoaded)
    {
        var key = (p, picks, picks.Version, (nint)ImGui.GetFont().Handle, _fontSize, _settings.MinRows.Value, weightsLoaded);
        if (_measured.For != key)
        {
            var mods = Measure(Mods(p, picks));
            var tiers = p.Families.Select(f => MeasureTiers(p, f, weightsLoaded)).ToList();
            _measured = (key, mods, Math.Max(mods.Width, tiers.Max(t => t.Width)),
                tiers.Max(t => t.Height(t.Shown)));
        }

        return (_measured.Mods, _measured.Width, _measured.TiersHeight);
    }

    public void Message(string text, Rect label, Vector2 screen)
    {
        using var _ = Begin();
        Notice(text, label, screen);
    }

    private void Notice(string text, Rect label, Vector2 screen)
    {
        var table = Measure(text.Split('\n').Select(line => Line(line, Warn)).ToList());
        DrawTable(table, Layout.Place(Size(table), 0, label, screen));
    }

    /// <summary>
    /// The panels go to ImGui's foreground. What plugins draw with Graphics lies below it, whichever comes first.
    /// </summary>
    private IDisposable Begin()
    {
        var font = _graphics.UseCurrentFont();
        _list = ImGui.GetForegroundDrawList();
        _fontSize = ImGui.GetFontSize() * _settings.TextScale.Value;
        return font;
    }

    private Vector2 MeasureText(string text) => ImGui.CalcTextSize(text) * _settings.TextScale.Value;

    // ImGui wants the bytes in the order red, green, blue, alpha.
    private static uint Paint(Color c) => (uint)(c.A << 24 | c.B << 16 | c.G << 8 | c.R);

    /// <summary>
    /// All of them, each picked one with its tier under it. The rows don't depend on the selection, which is only drawn
    /// differently.
    /// </summary>
    private static List<Row> Mods(Prediction p, Picks picks)
    {
        var rows = new List<Row>();
        for (var i = 0; i < p.Families.Count; i++)
        {
            var family = p.Families[i];
            if (i == 0 || (family.Family.Rune, family.Family.Prefix) != (p.Families[i - 1].Family.Rune, p.Families[i - 1].Family.Prefix))
                rows.Add(AffixTitle(p, family.Family.Prefix, family.Family.Title, family.Family.Rune));
            rows.Add(new Row(new[] { new Cell(Percent(family.Odds), family.CanRoll ? Normal : Dim, true), new Cell(family.Text, family.CanRoll ? Good : Dim) }, i));
            if (picks.Find(family.Family.Key) is not { } pick)
                continue;
            var odds = Picks.Odds(pick, p);
            var color = family.CanRoll ? Chosen : Dim;
            rows.Add(new Row(new[]
            {
                new Cell(Name(pick, p), color, true),
                new Cell($"{Percent(odds)}  1 in {OneIn(odds)}  {pick.Text.Values}", color)
            }, Reminder));
        }

        return rows;
    }

    /// <summary>All tiers have room, but what isn't tiers can be a long list.</summary>
    private Table MeasureTiers(Prediction p, FamilyOdds family, bool weightsLoaded)
    {
        var table = Measure(Tiers(p, family, weightsLoaded));
        return family.Family.AnyOf == null ? table : table with { Shown = Math.Min(table.Rows.Count, TierTitles + _settings.MinRows.Value) };
    }

    /// <summary>"T1", or "ID 52" for what isn't a tier.</summary>
    private static string Name(Pick pick, Prediction p) =>
        (p.Families.Any(f => f.Family.Key == pick.Key && f.Family.AnyOf != null) ? "ID " : "T") + pick.Text.Number;

    private static List<Row> Tiers(Prediction p, FamilyOdds family, bool weightsLoaded)
    {
        if (family.Family.AnyOf is { } text)
            return new[] { Line(text, Color.White), new Row(new[] { new Cell("ID", Title, true), new Cell("Odds", Title, true), new Cell("1 in", Title, true), new Cell("Name", Title) }) }
                .Concat(family.Tiers.Select(t => new Row(new[]
                {
                    new Cell(t.Tier.Number.ToString(), Normal, true), new Cell(Percent(t.Odds), Normal, true), new Cell(OneIn(t.Odds), Normal, true),
                    new Cell(t.Tier.Values, Good)
                }))).ToList();
        var rows = new List<Row>
        {
            Line(family.Best.Tier.Text, Color.White),
            new(new[] { new Cell("Tier", Title), new Cell("Odds", Title, true), new Cell("1 in", Title, true),
                new Cell("Weight", Title, true), new Cell("Level", Title, true), new Cell("Values", Title) })
        };
        for (var i = 0; i < family.Tiers.Count; i++)
        {
            var (tier, weight, canRoll, _) = family.Tiers[i];
            var color = canRoll ? Normal : Dim;
            var odds = family.AtLeast(i);
            rows.Add(new Row(new[]
            {
                new Cell($"T{tier.Number}", color),
                new Cell(Percent(odds), color, true),
                new Cell(OneIn(odds), color, true),
                new Cell(!p.ByWeight ? "-" : weight?.ToString() ?? "?", color, true),
                new Cell(tier.Level.ToString(), color, true),
                new Cell(tier.Values, canRoll ? Good : Dim)
            }));
        }

        if (!p.ByWeight)
            return rows;
        if (!weightsLoaded)
            rows.Add(Line("weights not loaded", Warn));
        else if (family.Odds == null)
            rows.Add(Line("no known weights", Warn));
        else if (p.Unweighted > 0)
            rows.Add(Line($"without {p.Unweighted} mods of unknown weight", Dim));
        return rows;
    }

    /// <summary>What may go, and which kind the hidden mod is.</summary>
    private static List<Row> Desecrated(Prediction p, Picks picks)
    {
        var rows = new List<Row> { Line("Adds a desecrated modifier", Color.White) };
        if (p.Prefix > 0)
            rows.Add(Kind(p.Prefix, "Prefix"));
        if (p.Prefix < 1)
            rows.Add(Kind(1 - p.Prefix, "Suffix"));
        if (p.Removals.Count > 0)
            rows.AddRange(Removed(p, picks));
        else
            rows.Add(Line("Removes nothing: the item has room", Dim));
        return rows;

        static Row Kind(double odds, string name) => new(new[] { new Cell(Percent(odds), Normal, true), new Cell(name, Good) });
    }

    private static List<Row> Outcomes(Prediction p)
    {
        var rows = new List<Row> { Line(p.Kind == OrbKind.Cultivate ? "Outcomes (estimate)" : "Outcomes", Color.White) };
        rows.AddRange(p.Outcomes.Select(o => new Row(new[] { new Cell(Percent(o.Odds), Normal, true), new Cell(o.Text, o.Enchants ? Good : o.Destroys ? Warn : Normal) })));
        return rows;
    }

    private static List<Row> Removed(Prediction p, Picks picks)
    {
        var rows = new List<Row> { Line(p.Kind == OrbKind.Fracture ? "Fractures one of" : p.Adds > 1 && p.Kind == OrbKind.Cultivate ? "Removes one or two of" : "Removes one of", Color.White) };
        var fracture = p.Kind == OrbKind.Fracture;
        foreach (var affix in p.Removals.Select((r, i) => (Mod: r, Index: i)).GroupBy(r => r.Mod.Prefix)) // prefixes first
        {
            if (p.Kind != OrbKind.Cultivate) // a Unique has neither prefixes nor suffixes
                rows.Add(AffixTitle(p, affix.Key));
            rows.AddRange(affix.Select(r => picks.IsMarked(r.Mod.Key, fracture)
                ? new Row(new[] { new Cell(Percent(r.Mod.Odds), Chosen, true), new Cell(r.Mod.Text, Chosen) }, r.Index)
                : new Row(new[] { new Cell(Percent(r.Mod.Odds), Normal, true), new Cell(r.Mod.Text, fracture ? Good : Warn) }, r.Index)));
        }

        return rows;
    }

    /// <summary>The marked and picked mods, and how many rows at the end are totals.</summary>
    private static (List<Row> Rows, int Totals) Picked(Prediction p, Picks picks)
    {
        var (marks, added) = (picks.Marks(p), p.Families.Count > 0 ? picks.All : []);
        var fracture = p.Kind == OrbKind.Fracture;
        var rows = new List<Row> { Cells(added.Count > 0 ? "Tier" : "", "Picked", "Odds", "1 in", Title, Title) };
        if (marks.Count > 0)
            rows.Add(Line(fracture ? "Fracture" : "Remove", Title));
        foreach (var mark in marks)
        {
            var odds = p.Removals.FirstOrDefault(r => r.Key == mark.Key)?.Odds ?? 0;
            rows.Add(Cells("", mark.Text, Percent(odds), OneIn(odds), odds > 0 ? Normal : Dim, odds <= 0 ? Dim : fracture ? Good : Warn));
        }

        foreach (var affix in added.GroupBy(pick => (pick.Prefix, pick.Title, pick.Rune)).OrderBy(g => g.Key.Title != null)
                     .ThenBy(g => g.Key.Rune, StringComparer.Ordinal).ThenByDescending(g => g.Key.Prefix)) // as in the list
        {
            rows.Add(AffixTitle(p, affix.Key.Prefix, affix.Key.Title, affix.Key.Rune));
            foreach (var pick in affix)
            {
                var odds = Picks.Odds(pick, p);
                var canRoll = odds is not <= 0;
                rows.Add(Cells(Name(pick, p), pick.Text.Text, Percent(odds), OneIn(odds), canRoll ? Normal : Dim, canRoll ? Good : Dim));
            }
        }

        var picked = rows.Count;
        if (marks.Count > 0)
        {
            Total(fracture ? "Fractures a marked one" : "Removes a marked one", picks.Removes(p));
            AndAdds(false);
            if (p.Cases.Any(c => c.Keys.Count > 1))
            {
                Total("Removes only marked ones", picks.RemovesOnlyMarked(p));
                AndAdds(true);
            }
        }
        else
            for (var least = 1; least <= Math.Min(p.Adds, added.Count); least++)
                Total($"Matches >= {least}", picks.Matches(p, least));
        return (rows, rows.Count - picked);

        void AndAdds(bool onlyMarked)
        {
            if (added.Count > 0)
                Total("  and adds a picked one", picks.RemovesAndMatches(p, onlyMarked));
        }

        void Total(string text, double? odds) => rows.Add(Cells("", text, Percent(odds), OneIn(odds), Color.White, Color.White));
    }

    /// <summary>The active omens that the orb triggers. Empty without any.</summary>
    /// <param name="p">What they do to the item. Null for the Divine Orb.</param>
    private List<Row> OmenRows(Omens omens, Prediction p = null)
    {
        var rows = new List<Row>();
        if (_settings.ShowOmens.Value)
        {
            if (omens.Active.Count > 0)
                rows.Add(Line("Active omens", Color.White));
            rows.AddRange(omens.Active.Select(name => Line(name, Good)));
            rows.AddRange(OmenText.Of(omens, p).Select(sentence => Line(sentence, Normal)));
        }

        if (omens.Unknown.Count > 0)
            rows.Add(Line("Active, but not in the odds", Warn));
        rows.AddRange(omens.Unknown.Select(name => Line(name, Warn)));
        return rows;
    }

    /// <summary>What the item has now, and what it can have, each picked one with the values that are good enough under it.</summary>
    private static List<Row> Lines(IReadOnlyList<RollLine> lines, Picks picks)
    {
        var rows = new List<Row>();
        var index = 0;
        for (var i = 0; i < lines.Count; i++)
        {
            var line = lines[i];
            if (i == 0 || line.Group != lines[i - 1].Group)
                rows.Add(Line(line.Group, Title));
            rows.Add(new Row(new[]
            {
                new Cell(line.Now is { } now ? Value(line, now) : "", line.CanRoll ? Normal : Dim, true),
                new Cell(line.Fractured ? $"{line.Text} (fractured)" : line.Text, line.CanRoll ? Good : Dim)
            }, line.CanRoll ? index++ : Reminder));
            if (!line.CanRoll || picks.FindRoll(line.Key) is not { } pick)
                continue;
            var odds = line.Chance(pick);
            rows.Add(new Row(new[] { new Cell("", Chosen), new Cell($"{Wanted(line, pick)}  {Percent(odds)}  1 in {OneIn(odds)}", Chosen) }, Reminder));
        }

        return rows;
    }

    private static List<Row> Values(RollLine line, RollPick pick)
    {
        var now = line.Now ?? line.Values[0].Value;
        return new List<Row>
        {
            Line(line.Text, Color.White),
            Cells("", "Range", "Odds", "1 in", Title, Title),
            Of(new RollPick(line.Key, now), Normal), Of(new RollPick(line.Key, now, true), Normal),
            pick != null ? Of(pick, Chosen) : Cells("Picked", "-", "-", "-", Chosen, Chosen)
        };

        Row Of(RollPick wanted, Color color)
        {
            var odds = line.Chance(wanted);
            return Cells(Wanted(line, wanted), Range(line, wanted), Percent(odds), OneIn(odds), color, color);
        }
    }

    /// <summary>What is good enough, such as ">= 15".</summary>
    private static string Wanted(RollLine line, RollPick pick) => $"{(pick.Lower ? "<=" : ">=")} {Value(line, pick.Value)}";

    /// <summary>The same with both ends, such as "15 to 20".</summary>
    private static string Range(RollLine line, RollPick pick) => pick.Lower
        ? $"{Value(line, line.Values[0].Value)} to {Value(line, pick.Value)}"
        : $"{Value(line, pick.Value)} to {Value(line, line.Values[^1].Value)}";

    /// <summary>"~" marks an average.</summary>
    private static string Value(RollLine line, double value) => (line.Average ? "~" : "") + Number(value);

    /// <summary>For the range bar: the value, or for a long range how far in it is.</summary>
    private static string Position(RollLine line, double value) =>
        line.ByPercent ? $"{(line.Average ? "~" : "")}{(line.Part(value) * 100).ToString("0", CultureInfo.InvariantCulture)}%" : Value(line, value);

    private static List<Row> PickedRolls(IReadOnlyList<RollLine> lines, Picks picks)
    {
        var rows = new List<Row> { Cells("Value", "Picked", "Odds", "1 in", Title, Title) };
        string group = null;
        foreach (var line in lines)
        {
            if (picks.FindRoll(line.Key) is not { } pick)
                continue;
            if (line.Group != group)
                rows.Add(Line(group = line.Group, Title));
            var odds = line.Chance(pick);
            rows.Add(Cells(Wanted(line, pick), line.Text, Percent(odds), OneIn(odds), Normal, Good));
        }

        var total = picks.AllRolls(lines);
        rows.Add(Cells("", "Total", Percent(total), OneIn(total), Color.White, Color.White));
        return rows;
    }

    private static Row Cells(string first, string text, string odds, string oneIn, Color color, Color textColor) =>
        new(new[] { new Cell(first, color), new Cell(text, textColor), new Cell(odds, color, true), new Cell(oneIn, color, true) });

    private static string Number(double value) => value.ToString("0.##", CultureInfo.InvariantCulture);

    private static Row AffixTitle(Prediction p, bool prefix, string title = null, string rune = null) =>
        Line(title ?? (rune == null ? "" : $"{rune} ") + (prefix ? $"Prefix {p.Prefixes}/{p.PrefixLimit}" : $"Suffix {p.Suffixes}/{p.SuffixLimit}"), Title);

    private static Row Line(string text, Color color) => new(new[] { new Cell(text, color) });

    private static string Percent(double? odds) => odds is not { } o ? "?"
        : o <= 0 ? "0%"
        : (o * 100).ToString(o < 0.001 ? "0.000" : o < 0.1 ? "0.00" : "0.0", CultureInfo.InvariantCulture) + "%";

    private static string OneIn(double? odds) =>
        odds is > 0 ? (1 / odds.Value).ToString(odds > 0.1 ? "0.0" : "0", CultureInfo.InvariantCulture) : "-";

    /// <summary>Rows with one cell span the table and don't widen its columns.</summary>
    private Table Measure(List<Row> rows)
    {
        var sizes = rows.Select(r => r.Cells.Select(c => MeasureText(c.Text).X).ToArray()).ToArray();
        var columns = new float[rows.Max(r => r.Cells.Length)];
        for (var r = 0; r < rows.Count; r++)
            if (rows[r].Cells.Length > 1)
                for (var c = 0; c < sizes[r].Length; c++)
                    columns[c] = Math.Max(columns[c], sizes[r][c]);

        var line = MeasureText("Ay").Y + 3;
        var width = Math.Max(columns.Length > 1 ? columns.Sum() + Gap * (columns.Length - 1) : 0,
            rows.Select((r, i) => r.Cells.Length == 1 ? sizes[i][0] : 0).Max());
        return new Table(rows, sizes, columns, line, width + Pad * 2);
    }

    private void Frame(Vector2 at, Vector2 size)
    {
        _list.AddRectFilled(at, at + size, Paint(_settings.Background.Value));
        _list.AddRect(at, at + size, Paint(Dim));
    }

    private void DrawRow(Table table, int row, Vector2 at, float width, bool selected)
    {
        if (selected)
            _list.AddRectFilled(at + new Vector2(1, -1), at + new Vector2(width - 1, table.Line - 1), Paint(Select));
        var x = at.X + Pad;
        var cells = table.Rows[row].Cells;
        for (var c = 0; c < cells.Length; c++)
        {
            var cell = cells[c];
            var start = cell.Right ? x + table.Columns[c] - table.Sizes[row][c] : x;
            _list.AddText(ImGui.GetFont().Handle, _fontSize, new Vector2(start, at.Y), Paint(selected ? Color.White : cell.Color), cell.Text);
            x += table.Columns[c] + Gap;
        }
    }
}

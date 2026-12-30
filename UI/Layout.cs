using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Prophecy.UI;

public readonly record struct Rect(float X, float Y, float Width, float Height)
{
    public float Right => X + Width;
    public float Bottom => Y + Height;

    public float Overlap(Rect other) =>
        Math.Max(0, Math.Min(Right, other.Right) - Math.Max(X, other.X)) *
        Math.Max(0, Math.Min(Bottom, other.Bottom) - Math.Max(Y, other.Y));
}

/// <summary>
/// Finds a place for the card: a list as high as the item's label (with what may be removed above it), and more under it. It goes beside the label, left of it
/// if it fits and else right, with the list's end level with the label's bottom.
/// </summary>
public static class Layout
{
    private const float Gap = 6;

    /// <param name="list">The size of the list. Its width is the card's.</param>
    /// <param name="under">The most room the part under the list can need.</param>
    public static Vector2 Place(Vector2 list, float under, Rect label, Vector2 screen)
    {
        var size = new Vector2(list.X, list.Y + under);
        var screenRect = new Rect(0, 0, screen.X, screen.Y);
        // Rounded, because floats aren't exact. The sort keeps the order of the places for what is equally good.
        return Places()
            .OrderBy(at => Math.Round((size.X * size.Y - Card(at).Overlap(screenRect)) / 10))
            .ThenBy(at => Math.Round(Card(at).Overlap(label) / 10)).First();

        Rect Card(Vector2 at) => new(at.X, at.Y, size.X, size.Y);

        IEnumerable<Vector2> Places()
        {
            var y = Fit(label.Bottom - list.Y, size.Y, screen.Y);
            yield return new Vector2(label.X - Gap - size.X, y);
            yield return new Vector2(label.Right + Gap, y);
            // No side is free: below or above the label, or at the edge of the screen that leaves most of it visible.
            var x = Fit(label.X, size.X, screen.X);
            yield return new Vector2(x, label.Bottom + Gap);
            yield return new Vector2(x, label.Y - Gap - size.Y);
            yield return new Vector2(0, y);
            yield return new Vector2(Fit(screen.X, size.X, screen.X), y);
        }
    }

    /// <summary>
    /// How many rows of the list to show, and how high it is. As many as fit beside the label under what is above the list,
    /// but not too few, and not so many that the part under the list has no room left.
    /// </summary>
    /// <param name="line">The height of a row.</param>
    /// <param name="pad">The room above and below the rows.</param>
    /// <param name="least">The fewest rows, when there are that many.</param>
    public static (int Visible, float Height) List(int count, float line, float pad, float above, float under, float label, float screen, int least)
    {
        var room = label - above;
        var most = (int)((screen - above - under - pad * 2) / line);
        var visible = Math.Min(Math.Max((int)((room - pad * 2) / line), least), Math.Max(3, most));
        float Rows(int rows) => rows * line + pad * 2;
        return count <= visible ? (count, Rows(count)) : (visible, Math.Max(Rows(visible), Math.Min(room, Rows(visible + 1))));
    }

    /// <summary>A place for a panel next to the card, best right of it. The card and what else is there stay free.</summary>
    /// <param name="level">Where it starts if possible.</param>
    /// <param name="others">The label, and panels that already have their place.</param>
    public static Vector2 Beside(Vector2 size, Rect card, float level, IReadOnlyList<Rect> others, Vector2 screen)
    {
        var screenRect = new Rect(0, 0, screen.X, screen.Y);
        return Places()
            .OrderBy(at => Math.Round((size.X * size.Y - Panel(at).Overlap(screenRect)) / 10))
            .ThenBy(at => Math.Round((others.Sum(o => Panel(at).Overlap(WithGap(o))) + Panel(at).Overlap(card)) / 10)).First();

        Rect Panel(Vector2 at) => new(at.X, at.Y, size.X, size.Y);
        Rect WithGap(Rect r) => new(r.X, r.Y - Gap, r.Width, r.Height + 2 * Gap);

        IEnumerable<Vector2> Places()
        {
            foreach (var x in new[] { card.Right + Gap, card.X - Gap - size.X })
            {
                yield return new Vector2(x, level);
                foreach (var other in others)
                    yield return new Vector2(x, other.Bottom + Gap);
                yield return new Vector2(x, Fit(level, size.Y, screen.Y));
                foreach (var other in others)
                    yield return new Vector2(x, other.Y - Gap - size.Y);
            }

            yield return new Vector2(Fit(card.X, size.X, screen.X), card.Bottom + Gap);
            yield return new Vector2(Fit(card.X, size.X, screen.X), card.Y - Gap - size.Y);
        }
    }

    /// <summary>
    /// Moves the selection through the mods and then those that may be removed. Past either end of one it goes on in the
    /// other. With only one of the two it stops at the ends.
    /// </summary>
    /// <param name="at">The first removal comes after the last mod.</param>
    public static int Move(int at, int steps, int mods, int removals)
    {
        var count = mods + removals;
        return mods == 0 || removals == 0 ? Math.Clamp(at + steps, 0, count - 1) : ((at + steps) % count + count) % count;
    }

    /// <summary>The first row to show of a list that scrolls: the selected one stays in the middle, except near the ends.</summary>
    public static int First(int selected, int count, int visible) => Math.Clamp(selected - visible / 2, 0, Math.Max(0, count - visible));

    /// <summary>The start closest to the wanted one that keeps the whole size on the screen.</summary>
    private static float Fit(float wanted, float size, float screen) => Math.Max(0, Math.Min(wanted, screen - size));
}

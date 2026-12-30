using System;
using System.Collections.Generic;
using System.Linq;

namespace Prophecy.Crafting;

/// <summary>What an item can be recognised by. The game has no id for it.</summary>
/// <param name="Base">Base type and item level, which nothing changes. Only the base type for a unique item.</param>
/// <param name="Name">Of a rare item, which stays while it is rare, or of a unique item. Null for others.</param>
/// <param name="X">With Y, its place on the screen. Only used for an item without a name.</param>
public sealed record ItemId(string Base, string Name, int X, int Y);

/// <summary>The picks of the items that were hovered last. Only items with picks count.</summary>
public sealed class PickMemory
{
    private readonly List<(ItemId Item, Picks Picks)> _items = new(); // the one hovered last is at the end

    /// <summary>The picks of the item that is hovered now. Forgets the items hovered longest ago when there are too many.</summary>
    /// <param name="most">How many items to remember. This one always stays.</param>
    public Picks Of(ItemId item, int most)
    {
        var at = Find(item);
        var picks = at < 0 ? new Picks() : _items[at].Picks;
        if (at >= 0)
            _items.RemoveAt(at);
        _items.RemoveAll(i => i.Picks.IsEmpty);
        var others = Math.Max(0, most - (picks.IsEmpty ? 0 : 1));
        if (_items.Count > others)
            _items.RemoveRange(0, _items.Count - others);
        _items.Add((item, picks));
        return picks;
    }

    public void Clear() => _items.Clear();

    private int Find(ItemId item)
    {
        var at = item.Name == null ? -1 : _items.FindIndex(i => i.Item.Base == item.Base && i.Item.Name == item.Name);
        // By its place also for a rare item: an orb may just have made it one.
        return at >= 0 ? at : _items.FindIndex(i => i.Item.Base == item.Base && i.Item.Name == null && i.Item.X == item.X && i.Item.Y == item.Y);
    }
}

using System;
using System.Collections.Generic;
using System.Linq;

namespace Prophecy.Crafting;

/// <summary>What an item can be recognised by. The game has no id for it.</summary>
/// <param name="Base">Base type and item level, which nothing changes. Only the base type for a unique item.</param>
/// <param name="Name">Of a rare item, which stays while it is rare, or of a unique item. Null for normal and magic items, so those with the same base share their picks.</param>
/// <param name="Place">On the screen. Only used to tell which item an orb has just made rare.</param>
public sealed record ItemId(string Base, string Name, (int X, int Y)? Place);

/// <summary>The picks of the items that were hovered last. Only items with picks count.</summary>
public sealed class PickMemory
{
    private readonly List<(ItemId Item, Picks Picks)> _items = new(); // the one hovered last is at the end

    /// <summary>The picks of the item that is hovered now. Forgets the items hovered longest ago when there are too many.</summary>
    /// <param name="most">How many items to remember. This one always stays.</param>
    public Picks Of(ItemId item, int most)
    {
        var picks = Take(item);
        _items.RemoveAll(i => i.Picks.IsEmpty);
        var others = Math.Max(0, most - (picks.IsEmpty ? 0 : 1));
        if (_items.Count > others)
            _items.RemoveRange(0, _items.Count - others);
        _items.Add((item, picks));
        return picks;
    }

    public void Clear() => _items.Clear();

    private Picks Take(ItemId item)
    {
        var at = _items.FindIndex(i => i.Item.Base == item.Base && i.Item.Name == item.Name);
        if (at >= 0)
        {
            var picks = _items[at].Picks;
            _items.RemoveAt(at);
            return picks;
        }

        // An orb may just have made it rare. The other items like it keep their picks, so this one gets a copy, once.
        at = _items.FindIndex(i => i.Item.Base == item.Base && i.Item.Name == null && i.Item.Place == item.Place);
        if (at < 0)
            return new Picks();
        _items[at] = (_items[at].Item with { Place = null }, _items[at].Picks);
        return _items[at].Picks.Copy();
    }
}

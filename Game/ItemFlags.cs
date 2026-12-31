using System;
using System.Collections.Generic;
using ExileCore2.PoEMemory.Components;
using ExileCore2.PoEMemory.MemoryObjects;
using ExileCore2.Shared.Interfaces;
using Prophecy.Offsets;

namespace Prophecy.Game;

/// <summary>How a mod got on the item. An item can have at most one desecrated mod, and one crafted mod unless a rune allows more.</summary>
[Flags]
public enum ModOrigin : byte
{
    Normal = 0,
    Desecrated = 1,
    Crafted = 2,
    Conquerors = 8 // the tooltip marks these "CoW" instead of a tier
}

/// <summary>What HUD doesn't expose.</summary>
public static class ItemFlags
{
    private const byte TwiceCorrupted = 0x40;

    public static bool IsTwiceCorrupted(IMemory memory, Base itemBase) =>
        itemBase is { Address: not 0 } && (memory.Read<byte>(itemBase.Address + GameOffsets.BaseCorruption) & TwiceCorrupted) != 0;

    public static byte FracturedCount(IMemory memory, Mods mods) => memory.Read<byte>(mods.Address + GameOffsets.ModsFracturedCount);

    public static byte OriginByte(IMemory memory, ItemMod mod) => memory.Read<byte>(mod.Address + GameOffsets.ItemModOrigin);

    public static ModOrigin Origin(IMemory memory, ItemMod mod) => (ModOrigin)OriginByte(memory, mod);

    /// <summary>The fractured mods are the first ones of the explicit list.</summary>
    public static bool IsFractured(IMemory memory, Mods mods, IReadOnlyList<ItemMod> explicitMods, int index) =>
        index >= 0 && index < explicitMods.Count && index < FracturedCount(memory, mods);
}

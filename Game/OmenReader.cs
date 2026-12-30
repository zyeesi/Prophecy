using System.Collections.Generic;
using System.Linq;
using ExileCore2;
using ExileCore2.Shared.Enums;
using Prophecy.Offsets;

namespace Prophecy.Game;

/// <summary>The omens that are switched on. They only count in the main inventory.</summary>
public static class OmenReader
{
    private const string Start = "Metadata/Items/Currency/Omen";
    private const string Component = "Toggleable"; // HUD has no class for it

    /// <summary>Their metadata paths, and their names in the game's language.</summary>
    public static IReadOnlyList<(string Path, string Name)> Active(GameController gc) =>
        (gc.IngameState.ServerData.GetPlayerInventoryBySlot(InventorySlotE.MainInventory1)?.InventorySlotItems ?? [])
        .Select(slot => slot.Item)
        .Where(item => item?.Path?.StartsWith(Start, System.StringComparison.Ordinal) == true
                       && item.CacheComp?.GetValueOrDefault(Component) is { } toggle and not 0
                       && gc.Memory.Read<int>(toggle + GameOffsets.ToggleableActive) == 1)
        .Select(item => (item.Path, gc.Files.BaseItemTypes.Translate(item.Path)?.BaseName ?? item.Path)).ToArray();
}

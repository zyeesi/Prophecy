using System.Collections.Generic;
using System.Linq;
using ExileCore2;
using ExileCore2.PoEMemory;
using ExileCore2.PoEMemory.FilesInMemory;
using ExileCore2.Shared.Interfaces;
using Prophecy.Offsets;

namespace Prophecy.Game;

/// <summary>Reads tables of the game that HUD doesn't have. A reference in a row is the address of a row, then that of its file.</summary>
public static class DatRows
{
    public const int ReferenceSize = 16;
    private const int MostInList = 1000;

    private sealed class Row : RemoteMemoryObject;

    /// <summary>The addresses of the rows. Empty when the file isn't loaded.</summary>
    public static IEnumerable<long> Of(GameController gc, string file) =>
        gc.Files.AllFiles.TryGetValue(file, out var info) && info.Ptr != 0
            ? new UniversalFileWrapper<Row>(gc.Memory, () => info.Ptr).EntriesList.Select(r => r.Address) : [];

    /// <summary>The metadata path of the base type that a reference is to, or null.</summary>
    public static string BaseType(GameController gc, long address) =>
        gc.Files.BaseItemTypes.ContentsAddr.TryGetValue(gc.Memory.Read<long>(address), out var type) ? type?.Metadata : null;

    /// <summary>The text of a row of Words.dat.</summary>
    public static string Word(IMemory memory, long row) => memory.ReadStringU(memory.Read<long>(row + GameOffsets.WordText));

    /// <summary>The addresses of the entries of a list: int64 count, then the address of the first.</summary>
    public static IEnumerable<long> List(IMemory memory, long address, int size)
    {
        var count = memory.Read<long>(address);
        var first = memory.Read<long>(address + sizeof(long));
        return count is > 0 and <= MostInList && first > 0x10000
            ? Enumerable.Range(0, (int)count).Select(i => first + i * size) : [];
    }

    /// <summary>The ids of the rows that a list refers to, such as item classes. A row starts with the address of its id.</summary>
    public static string[] Ids(IMemory memory, long address) =>
        List(memory, address, ReferenceSize).Select(at => memory.ReadStringU(memory.Read<long>(memory.Read<long>(at)))).ToArray();
}

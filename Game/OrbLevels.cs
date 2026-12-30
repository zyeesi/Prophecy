using System;
using System.Collections.Generic;
using System.Linq;
using ExileCore2;
using ExileCore2.PoEMemory;
using ExileCore2.PoEMemory.FilesInMemory;
using Prophecy.Offsets;

namespace Prophecy.Game;

/// <summary>
/// The minimum modifier levels of the Greater and Perfect orbs, from TieredCurrency.dat. It has a row for each of them,
/// which starts with the address of the orb's base type.
/// </summary>
public sealed class OrbLevels
{
    private const string File = "Data/Balance/TieredCurrency.dat";
    private const int MaxLevel = 100, RetryMs = 5000;

    private sealed class Row : RemoteMemoryObject;

    private readonly GameController _gc;
    private Dictionary<string, int> _byPath = new();
    private long _retryAt;

    public OrbLevels(GameController gc) => _gc = gc;

    /// <summary>Null when the table doesn't have the orb, isn't loaded, or doesn't hold levels where they should be.</summary>
    public int? Find(string path)
    {
        if (_byPath.Count == 0 && Environment.TickCount64 >= _retryAt)
        {
            _retryAt = Environment.TickCount64 + RetryMs;
            _byPath = Read();
        }

        return _byPath.TryGetValue(path, out var level) ? level : null;
    }

    private Dictionary<string, int> Read()
    {
        var result = new Dictionary<string, int>();
        if (!_gc.Files.AllFiles.TryGetValue(File, out var file) || file.Ptr == 0)
            return result;
        foreach (var row in new UniversalFileWrapper<Row>(_gc.Memory, () => file.Ptr).EntriesList)
            if (_gc.Files.BaseItemTypes.ContentsAddr.TryGetValue(_gc.Memory.Read<long>(row.Address), out var type) && type?.Metadata is { } path)
                result[path] = _gc.Memory.Read<int>(row.Address + GameOffsets.TieredCurrencyLevel);
        if (result.Values.Any(level => level is <= 0 or > MaxLevel))
            result.Clear();
        return result;
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using ExileCore2;
using Prophecy.Offsets;

namespace Prophecy.Game;

/// <summary>
/// The item classes that an Architect's Orb works on, from Incursion2CorruptionCurrencies.dat. Each row starts with a
/// reference to the orb's base type.
/// </summary>
public sealed class ArchitectTable
{
    private const string File = "Data/Balance/Incursion2CorruptionCurrencies.dat";
    private const int RetryMs = 5000;

    private readonly GameController _gc;
    private IReadOnlyList<string> _classes = [];
    private long _retryAt;

    public ArchitectTable(GameController gc) => _gc = gc;

    /// <summary>Empty when the table can't be read.</summary>
    /// <param name="path">The metadata path of the orb.</param>
    public IReadOnlyList<string> Classes(string path)
    {
        if (_classes.Count == 0 && Environment.TickCount64 >= _retryAt)
        {
            _retryAt = Environment.TickCount64 + RetryMs;
            var classes = DatRows.Of(_gc, File).Where(row => DatRows.BaseType(_gc, row) == path)
                .SelectMany(row => DatRows.Ids(_gc.Memory, row + GameOffsets.CorruptionCurrencyClasses)).ToArray();
            _classes = classes.Any(string.IsNullOrEmpty) ? [] : classes; // else the offset isn't right any more
        }

        return _classes;
    }
}

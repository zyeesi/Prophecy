using System;
using System.Collections.Generic;
using System.Linq;
using ExileCore2;
using Prophecy.Offsets;

namespace Prophecy.Game;

/// <summary>What an orb that desecrates works on.</summary>
/// <param name="MaxItemLevel">0 when it has none.</param>
public sealed record AbyssOrb(IReadOnlyList<string> Classes, int MaxItemLevel);

/// <summary>The orbs that desecrate, from AbyssBenchTicketTypes.dat. Each row starts with a reference to the orb's base type.</summary>
public sealed class AbyssTable
{
    private const string File = "Data/Balance/AbyssBenchTicketTypes.dat";
    private const int RetryMs = 5000, MostLevel = 1000;

    private readonly GameController _gc;
    private Dictionary<string, AbyssOrb> _byPath = new();
    private long _retryAt;

    public AbyssTable(GameController gc) => _gc = gc;

    /// <summary>By metadata path. Null when the table doesn't have it or can't be read.</summary>
    public AbyssOrb Find(string path)
    {
        if (_byPath.Count == 0 && Environment.TickCount64 >= _retryAt)
        {
            _retryAt = Environment.TickCount64 + RetryMs;
            _byPath = Read();
        }

        return _byPath.GetValueOrDefault(path);
    }

    private Dictionary<string, AbyssOrb> Read()
    {
        var result = new Dictionary<string, AbyssOrb>();
        foreach (var row in DatRows.Of(_gc, File))
        {
            if (DatRows.BaseType(_gc, row) is not { } path)
                continue;
            var orb = new AbyssOrb(DatRows.Ids(_gc.Memory, row + GameOffsets.AbyssTicketClasses),
                _gc.Memory.Read<int>(row + GameOffsets.AbyssTicketMaxItemLevel));
            if (orb.Classes.Count == 0)
                continue;
            // One row that makes no sense means that the offsets aren't right any more.
            if (orb.Classes.Any(string.IsNullOrEmpty) || orb.MaxItemLevel is < 0 or > MostLevel)
                return new Dictionary<string, AbyssOrb>();
            result[path] = orb;
        }

        return result;
    }
}

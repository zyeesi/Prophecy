using System;
using System.Collections.Generic;
using System.Linq;
using ExileCore2;
using Prophecy.Mappings;
using Prophecy.Offsets;

namespace Prophecy.Game;

/// <summary>
/// The names of the monster mods that Headhunter's enchantments have a number for, in the game's language. The numbers are
/// in IndexableMonsterMods.dat, whose rows start with it, and the names in ArchnemesisMods.dat, whose rows start with a
/// reference to the mod.
/// </summary>
/// <remarks>The game doesn't always have the table with the numbers. Then they come from Mappings/HeadhunterIds.cs.</remarks>
public sealed class MonsterModNames
{
    private const string Numbers = "Data/Balance/IndexableMonsterMods.dat", Names = "Data/Balance/ArchnemesisMods.dat";
    private const int RetryMs = 5000;

    private readonly GameController _gc;
    private Dictionary<int, string> _byNumber = new();
    private bool _live; // the numbers are from the game, so there is nothing left to read
    private long _retryAt;

    public MonsterModNames(GameController gc) => _gc = gc;

    /// <summary>"?" when it isn't known.</summary>
    public string Find(int number)
    {
        if (!_live && Environment.TickCount64 >= _retryAt)
        {
            _retryAt = Environment.TickCount64 + RetryMs;
            Read();
        }

        return _byNumber.GetValueOrDefault(number, "?");
    }

    private void Read()
    {
        IReadOnlyDictionary<int, string> ids = ReadIds();
        var fromGame = ids.Count > 0;
        if (!fromGame)
        {
            if (_byNumber.Count > 0)
                return; // nothing new
            ids = HeadhunterIds.Mods;
        }

        var names = ReadNames();
        _byNumber = ids.Where(i => names.ContainsKey(i.Value)).ToDictionary(i => i.Key, i => names[i.Value]);
        _live = fromGame && _byNumber.Count > 0;
    }

    private Dictionary<int, string> ReadIds()
    {
        var result = new Dictionary<int, string>();
        foreach (var row in DatRows.Of(_gc, Numbers))
            if (ModId(row + GameOffsets.IndexableMonsterModMod) is { Length: > 0 } id)
                result[_gc.Memory.Read<int>(row)] = id;
        return result;
    }

    /// <summary>By the id of the mod.</summary>
    private Dictionary<string, string> ReadNames()
    {
        var result = new Dictionary<string, string>();
        foreach (var row in DatRows.Of(_gc, Names))
            if (_gc.Memory.ReadStringU(_gc.Memory.Read<long>(row + GameOffsets.ArchnemesisModName)) is { Length: > 0 } name &&
                ModId(row) is { Length: > 0 } id)
                result.TryAdd(id, name);
        return result;
    }

    /// <summary>The id of the mod that a reference is to. Its row starts with the address of the id.</summary>
    private string ModId(long reference) => _gc.Memory.ReadStringU(_gc.Memory.Read<long>(_gc.Memory.Read<long>(reference)));
}

using System;
using System.Collections.Generic;
using System.Linq;
using ExileCore2;
using Prophecy.Offsets;

namespace Prophecy.Game;

/// <summary>What an essence adds to the items of some classes: the mod, or one of the outcomes.</summary>
/// <param name="Mod">Null when there are outcomes instead.</param>
/// <param name="Outcomes">Without weights when it depends on the item which of them can roll (armour, evasion...).</param>
public sealed record EssenceMod(IReadOnlyList<string> Classes, string Mod, IReadOnlyList<(string Mod, int? Weight)> Outcomes);

/// <summary>
/// Which mods the essences add, from EssenceMods.dat. Each row starts with a reference to a row of Essences.dat, and
/// that one with a reference to the essence's base type.
/// </summary>
public sealed class EssenceTable
{
    private const string File = "Data/Balance/EssenceMods.dat";
    private const int RetryMs = 5000;

    private readonly GameController _gc;
    private Dictionary<string, List<EssenceMod>> _byPath = new();
    private long _retryAt;

    public EssenceTable(GameController gc) => _gc = gc;

    /// <summary>By the metadata path of the essence, empty when the table doesn't have it. Null when the table can't be read.</summary>
    public IReadOnlyList<EssenceMod> Find(string path)
    {
        if (_byPath.Count == 0 && Environment.TickCount64 >= _retryAt)
        {
            _retryAt = Environment.TickCount64 + RetryMs;
            _byPath = Read();
        }

        return _byPath.Count == 0 ? null : _byPath.GetValueOrDefault(path) ?? [];
    }

    private Dictionary<string, List<EssenceMod>> Read()
    {
        var result = new Dictionary<string, List<EssenceMod>>();
        var memory = _gc.Memory;
        var mods = new Dictionary<long, string>();
        foreach (var mod in _gc.Files.Mods.records.Values)
            mods[mod.Address] = mod.Key;

        foreach (var row in DatRows.Of(_gc, File))
        {
            var essence = memory.Read<long>(row);
            if (essence == 0 || DatRows.BaseType(_gc, essence) is not { } path)
                continue;
            var category = memory.Read<long>(row + GameOffsets.EssenceModCategory);
            var classes = DatRows.Ids(memory, category + GameOffsets.EssenceCategoryClasses);
            var outcomes = DatRows.List(memory, row + GameOffsets.EssenceModOutcomes, DatRows.ReferenceSize)
                .Select(at => mods.GetValueOrDefault(memory.Read<long>(at))).ToArray();
            var weights = DatRows.List(memory, row + GameOffsets.EssenceModWeights, sizeof(int)).Select(at => memory.Read<int>(at)).ToArray();
            var only = mods.GetValueOrDefault(memory.Read<long>(row + GameOffsets.EssenceModMod));
            // One row that makes no sense means that the offsets aren't right any more.
            if (classes.Length == 0 || classes.Any(string.IsNullOrEmpty) || outcomes.Contains(null) || weights.Length > 0 && weights.Length != outcomes.Length ||
                only == null && outcomes.Length == 0)
                return new Dictionary<string, List<EssenceMod>>();
            if (!result.TryGetValue(path, out var list))
                result[path] = list = new List<EssenceMod>();
            list.Add(new EssenceMod(classes, only, outcomes.Select((mod, i) => (mod, weights.Length > 0 ? weights[i] : (int?)null)).ToArray()));
        }

        return result;
    }
}

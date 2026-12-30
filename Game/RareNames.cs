using System.Collections.Generic;
using System.Linq;
using ExileCore2;
using Prophecy.Offsets;

namespace Prophecy.Game;

/// <summary>
/// Which items can be Rare. The game has no setting for it, but every Rare item gets a random name, and Words.dat says for
/// which items each word is. No word is for flasks, charms or relics.
/// </summary>
public sealed class RareNames
{
    private const int FirstWords = 1; // the list with the words that the name of a Rare item starts with

    private readonly List<(string Tag, int Value)[]> _words = new();

    /// <summary>0 when the table can't be read. Then every item counts as one that can be Rare.</summary>
    public int Count => _words.Count;

    public RareNames(GameController gc)
    {
        var memory = gc.Memory;
        foreach (var address in gc.Files.Words.EntriesList.Select(w => w.Address).Where(a => memory.Read<int>(a) == FirstWords))
        {
            var tags = DatRows.Ids(memory, address + GameOffsets.WordTags);
            var values = DatRows.List(memory, address + GameOffsets.WordValues, sizeof(int)).Select(at => memory.Read<int>(at)).ToArray();
            if (tags.Length == values.Length && tags.Length > 0 && !tags.Any(string.IsNullOrEmpty))
                _words.Add(tags.Zip(values).ToArray());
        }

        if (!_words.Any(w => w.Any(t => t.Value > 0)))
            _words.Clear();
    }

    /// <summary>As for mods, the first tag that the item has decides.</summary>
    public bool Fit(HashSet<string> tags) => _words.Count == 0 || _words.Any(w => w.FirstOrDefault(t => tags.Contains(t.Tag)).Value > 0);
}

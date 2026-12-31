using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using ExileCore2;
using ExileCore2.PoEMemory;
using ExileCore2.PoEMemory.Components;
using ExileCore2.PoEMemory.Elements;
using ExileCore2.PoEMemory.FilesInMemory;
using ExileCore2.PoEMemory.MemoryObjects;
using ExileCore2.PoEMemory.Models;
using ExileCore2.Shared.Enums;
using Prophecy.Crafting;
using Prophecy.Game;
using Prophecy.Offsets;
using Prophecy.Weights;

namespace Prophecy.Debugging;

/// <summary>
/// Writes what the HUD reads for the cursor, the hovered item and the mods that fit its tags, as raw
/// `field: value` lines. It only shows raw data: a mod's MinLevel and Groups are listed, but not checked
/// against the item, and the spawn values are the client's own (0 or 1), not real odds.
/// </summary>
public sealed class ItemDump
{
    private readonly GameController _gc;
    private readonly StringBuilder _sb = new();

    private readonly WeightData _weights; // null when coe_data.json isn't loaded
    private string _path;
    private readonly Prophet _prophet;
    private ModText _text;
    private ModSpawns _spawns;

    public ItemDump(GameController gc, WeightData weights, Prophet prophet)
    {
        _prophet = prophet;
        _gc = gc;
        _weights = weights;
    }

    public string Build()
    {
        Section("ModSpawns");
        var watch = System.Diagnostics.Stopwatch.StartNew();
        Field("Loaded", () => (_spawns = new ModSpawns(_gc)) != null);
        Line("ms", watch.ElapsedMilliseconds.ToString());
        Field("ModText.Entries", () => (_text = new ModText(_gc)).Entries);
        DumpCursor();
        Section("Omens active");
        Field("OmenReader.Active", () => Join(OmenReader.Active(_gc)));
        var tags = DumpHoveredItem();
        DumpSpawns();
        if (tags != null)
            DumpMods(tags);
        return _sb.ToString();
    }

    private void DumpCursor()
    {
        Section("Cursor");
        var cursor = _gc.IngameState.IngameUi.Cursor;
        Field("Action", () => cursor.Action);
        Field("ActionString", () => cursor.ActionString);
        Field("ItemInventoryId", () => cursor.ItemInventoryId);
        Field("ItemPosition", () => cursor.ItemPosition);
        Field("BaseItemType.BaseName", () => cursor.BaseItemType?.BaseName);
        Field("BaseItemType.Metadata", () => cursor.BaseItemType?.Metadata);
        Field("ItemInventoryHolder.TypeId", () => cursor.ItemInventoryHolder?.TypeId);
        Field("ItemSlot.Item.Path", () => cursor.ItemSlot?.Item?.Path);
        Field("Cursor1.Items", () => Join(_gc.IngameState.ServerData
            .GetPlayerInventoryBySlot(InventorySlotE.Cursor1)?.Items?.Select(i => i?.Path)));
    }

    /// <summary>Returns the item's tags, or null when no item is hovered.</summary>
    private HashSet<string> DumpHoveredItem()
    {
        Section("UIHover");
        var state = _gc.IngameState;
        var hover = state.UIHover;
        Field("UIHover.Address", () => (state.UIHover?.Address ?? 0).ToString("X"));
        Field("UIHoverElement.Address", () => (state.UIHoverElement?.Address ?? 0).ToString("X"));
        if (hover is null or { Address: 0 })
            hover = state.UIHoverElement;
        if (hover is null or { Address: 0 })
            return null;

        var icon = hover.AsObject<HoverItemIcon>();
        Field("ToolTipType", () => icon.ToolTipType);
        Field("Tooltip.GetClientRect", () => icon.Tooltip?.GetClientRect());
        var item = icon.Item;
        Field("Item.Path", () => item?.Path);
        if (item is null or { Address: 0 } || !item.IsValid)
            return null;

        Section("Item Id");
        Field("ItemReader.Id", () =>
        {
            var place = hover.GetClientRect();
            return ItemReader.Id(_gc.Memory, item, new System.Numerics.Vector2(place.X, place.Y));
        });

        Section("Item");
        BaseItemType type = null;
        Field("Metadata", () => (type = _gc.Files.BaseItemTypes.Translate(item.Path))?.Metadata);
        Field("BaseName", () => type?.BaseName);
        Field("ClassName", () => type?.ClassName);
        Field("DropLevel", () => type?.DropLevel);
        Field("Tags", () => Join(type?.Tags));
        Field("MoreTagsFromPath", () => Join(type?.MoreTagsFromPath));

        Field("coe_data loaded", () => _weights != null);
        _path = item.Path;
        Field("coe_data class", () => _weights?.Class(_path));

        var itemBase = item.GetComponent<Base>();
        Field("Base.Info.TagsDat", () => Join(itemBase?.Info?.TagsDat?.Select(t => t?.Key)));
        Field("LocalStats", () => Join(item.GetComponent<LocalStats>()?.StatDictionary?.Select(s => $"{s.Key}={s.Value}")));
        Field("Sockets.SocketedItems", () => Join(ItemReader.Socketed(item)));
        IReadOnlyList<string> runeTags = null;
        Field("WarpingRunes.Tags", () => (runeTags = _prophet?.RuneTags(item)) == null ? null : Join(runeTags));
        Field("RenderItem.ResourcePath", () => item.GetComponent<RenderItem>()?.ResourcePath);
        Field("Base.isCorrupted", () => itemBase?.isCorrupted);

        var mods = item.GetComponent<Mods>();
        Field("ItemRarity", () => mods?.ItemRarity);
        Field("ItemLevel", () => mods?.ItemLevel);
        Field("RequiredLevel", () => mods?.RequiredLevel);
        Field("Identified", () => mods?.Identified);
        Field("IsMirrored", () => mods?.IsMirrored);
        Field("IsSanctified", () => mods?.IsSanctified);
        Field("IsTwiceCorrupted", () => ItemFlags.IsTwiceCorrupted(_gc.Memory, itemBase));
        Field("FracturedModsCount", () => mods?.ModsStruct.FracturedModsCount);
        Field("ModsFracturedCount", () => ItemFlags.FracturedCount(_gc.Memory, mods));
        Field("Quality", () => ItemReader.Read(_gc, item)?.Quality);
        ItemMods("ImplicitMods", () => mods?.ImplicitMods);
        ItemMods("EnchantedMods", () => mods?.EnchantedMods);
        ItemMods("ExplicitMods", () => mods?.ExplicitMods);
        DumpRaw(mods);
        DumpTooltip(icon.Tooltip);

        var tags = ItemReader.Tags(item); // not MoreTagsFromPath: it is wrong for sceptres
        tags.UnionWith(runeTags ?? []);
        DumpPrediction(item);
        return tags;
    }

    private void ItemMods(string name, Func<IEnumerable<ItemMod>> get)
    {
        Section(name);
        try
        {
            foreach (var mod in get() ?? Enumerable.Empty<ItemMod>())
            {
                Field("RawName", () => mod.RawName);
                Field("  DisplayName", () => mod.DisplayName);
                Field("  Level", () => mod.Level);
                Field("  ItemModOrigin", () => $"{ItemFlags.OriginByte(_gc.Memory, mod)} {ItemFlags.Origin(_gc.Memory, mod)}");
                Field("  Values", () => Join(mod.Values));
                Field("  ModRecord.Key", () => mod.ModRecord?.Key);
                Field("  ModRecord.AffixType", () => mod.ModRecord?.AffixType);
                Field("  ModRecord.Domain", () => mod.ModRecord?.Domain);
                Field("  ModRecord.Groups", () => Join(mod.ModRecord?.Groups));
                Field("  ModRecord.Stats", () => mod.ModRecord == null ? null : Join(ModText.Stats(mod.ModRecord)
                    .Select(s => $"{s.Stat.Key} MatchingStat={s.Stat.MatchingStat}({(int)s.Stat.MatchingStat}) ID={s.Stat.ID} {s.Min}..{s.Max}")));
                Field("  StatDescriptions.EntriesList", () => Description(mod.ModRecord));
                Field("  Spawn values", () => Join(_spawns?.Values(mod.ModRecord).Select(t => $"{t.Tag}={t.Value}")));
            }
        }
        catch (Exception e)
        {
            Line(name, $"{e.GetType().Name} {e.Message}");
        }
    }

    private string Description(ModsDat.ModRecord mod) => _text?.Template(mod);

    /// <summary>What the panels show for this item and the orb on the cursor.</summary>
    private void DumpPrediction(Entity item)
    {
        Section("Prediction");
        Field("ItemReader.Read", () => ItemReader.Read(_gc, item));
        Field("ItemReader.Fingerprint", () => ItemReader.Fingerprint(_gc.Memory, item));
        Field("RareNames.Count", () => _prophet?.Catalog()?.RareNames.Count);
        Field("RareNames.Fit", () => _prophet?.Catalog()?.RareNames.Fit(ItemReader.Tags(item)));
        string path = null;
        Field("Orb", () => (path = Prophet.OrbPath(_gc)) == null ? null : $"{path} {Orb.Find(path)}");
        if (Orb.Find(path) is not { } orb)
            return;
        if (orb.IsEssence)
            foreach (var entry in new EssenceTable(_gc).Find(path) ?? [])
                Line("EssenceMods", $"{Join(entry.Classes)} | {entry.Mod} | {Join(entry.Outcomes.Select(o => $"{o.Mod} {o.Weight}"))} | " +
                                    Join(entry.Outcomes.Select(o => o.Mod).Append(entry.Mod).Where(k => k != null).Select(k => _gc.Files.Mods.records[k].AffixType.ToString())));
        if (orb.Kind == OrbKind.Desecrate)
            Field("AbyssBenchTicketTypes", () => new AbyssTable(_gc).Find(path) is { } abyss ? $"{Join(abyss.Classes)} | {abyss.MaxItemLevel}" : null);

        if (orb.Kind == OrbKind.Divine)
        {
            IReadOnlyList<RollLine> lines = null;
            Field("Rolls", () => _prophet?.Catalog() is { } catalog ? (lines = _prophet.Rolls(catalog, item)).Count : null);
            foreach (var l in lines ?? [])
                Line($"  {l.Key}", $"{l.Text} | now={l.Now} average={l.Average} fractured={l.Fractured} | {Join(l.Values.Select(v => $"{v.Value:0.##}:{v.AtLeast:0.####}"))}");
            return;
        }

        int? minLevel = null;
        Field("MinLevel", () => minLevel = _prophet?.MinLevel(path, orb));
        if (minLevel == null)
            return;
        Prediction p = null;
        Field("Catalog loaded", () => _prophet?.Catalog() is { } catalog && (p = _prophet.Predict(catalog, _weights, item, path, orb, minLevel.Value)) != null);
        if (p == null)
            return;
        Line("Blocked", p.Blocked?.Replace("\n", " | "));
        if (orb.Kind == OrbKind.Desecrate)
            Line("Prefix odds", $"{p.Prefix:0.000000}");
        Line("Prefixes", $"{p.Prefixes}/{p.PrefixLimit}");
        Line("Suffixes", $"{p.Suffixes}/{p.SuffixLimit}");
        Line("Unweighted", p.Unweighted.ToString());
        Line("Omens", $"{Join(p.Omens.Active)} | unknown {Join(p.Omens.Unknown)} | adds {p.Omens.Adds} removes {p.Omens.Removes} count {p.Omens.Count}");
        Line("Quality used", $"{p.Quality} {p.Quality?.Multiplier}");
        Line("Adds", $"{p.Adds} | {Join(OmenText.Of(p.Omens, p))}");
        foreach (var o in p.Outcomes)
            Line("Outcome", $"odds={o.Odds} {o.Text}");
        foreach (var r in p.Removals)
            Line("Removal", $"{(r.Prefix ? "Prefix" : "Suffix")} odds={r.Odds:0.000000} {r.Key} {r.Text}");
        foreach (var f in p.Families)
        {
            Line("Family", $"{f.Family.Key} | {Join(f.Family.Types)}");
            foreach (var t in f.Tiers)
                Line($"  T{t.Tier.Number}", $"{t.Tier.Key} level={t.Tier.Level} weight={t.Weight?.ToString() ?? "null"} " +
                                           $"canRoll={t.CanRoll} odds={t.Odds?.ToString("0.000000") ?? "null"} {t.Tier.Text}");
        }
    }

    /// <summary>
    /// Raw bytes around the mods, to check the offsets in GameOffsets and find more by comparing known items.
    /// </summary>
    private void DumpRaw(Mods mods)
    {
        if (mods is null or { Address: 0 })
            return;

        Section("Raw Mods");
        Field("Address", () => mods.Address.ToString("X"));
        Field("explicitMods", () => mods.ModsStruct.explicitMods.ToString());
        Field("Bytes", () => RawMemory.WithVectors(_gc.Memory, mods.Address, 0x400));

        Section("Raw ItemMods");
        Field("STRUCT_SIZE", () => ItemMod.STRUCT_SIZE);
        foreach (var mod in mods.ItemMods ?? new List<ItemMod>())
        {
            Field("RawName", () => mod.RawName);
            Field("  Address", () => mod.Address.ToString("X"));
            Field("  Bytes", () => RawMemory.Hex(_gc.Memory, mod.Address, ItemMod.STRUCT_SIZE));
        }
    }

    /// <summary>The tooltip's own texts and textures: with Alt held the game shows tiers and mod kinds there.</summary>
    private void DumpTooltip(Element tooltip)
    {
        Section("Tooltip");
        var left = 400; // elements; a tooltip has far fewer
        Walk(tooltip, "0", 0);

        void Walk(Element element, string path, int depth)
        {
            if (element is null or { Address: 0 } || depth > 12 || left-- <= 0)
                return;
            string text = null, texture = null;
            try { text = element.Text; } catch { /* not a text element */ }
            try { texture = element.TextureName; } catch { /* no texture */ }
            if (!string.IsNullOrEmpty(text) || !string.IsNullOrEmpty(texture))
                Line(path, $"{text?.ReplaceLineEndings(" | ")} [{texture}]");
            IList<Element> children = null;
            try { children = element.Children; } catch { /* unreadable: skip the branch */ }
            for (var i = 0; i < (children?.Count ?? 0); i++)
                Walk(children[i], $"{path}/{i}", depth + 1);
        }
    }

    private void DumpSpawns()
    {
        Section("Mods.records");
        Field("Count", () => _gc.Files.Mods.records.Count);
        if (_spawns == null)
            return;
        Line("GameOffsets.ModRecordSpawnValues", GameOffsets.ModRecordSpawnValues.ToString("X"));
        Line("OffsetFits", _spawns.OffsetFits.ToString());
        Line("Prefix/Suffix read", _spawns.Read.ToString());
        Line("Prefix/Suffix skipped", _spawns.Skipped.ToString());
        Field("Spawn values", () => string.Join(", ", _gc.Files.Mods.records.Values
            .Where(m => m != null).SelectMany(m => _spawns.Values(m))
            .GroupBy(v => v.Value).OrderBy(g => g.Key).Select(g => $"{g.Key} x{g.Count()}")));
    }

    /// <summary>Do the game and Craft of Exile list the same mods for this item?</summary>
    private void ComparePools(List<ModsDat.ModRecord> mods, ModDomain domain)
    {
        Section("Pool: game / coe_data");
        Line("Domain", $"{domain} ({(int)domain})");
        Line("game", mods.Count.ToString());
        if (_weights == null)
            return;
        var weights = _weights.Raw(_path);
        Line("coe", weights.Count.ToString()); // also has the desecrated, essence and influence mods
        foreach (var mod in mods.Where(m => !weights.ContainsKey(m.Key)).OrderBy(m => m.Key, StringComparer.Ordinal))
            Line("not in coe", mod.Key);
    }

    private void DumpMods(HashSet<string> tags)
    {
        if (_spawns == null)
            return;
        var fitting = new List<(ModsDat.ModRecord Mod, string Tag)>();
        foreach (var mod in _gc.Files.Mods.records.Values)
        {
            if (mod != null && _spawns.Match(mod, tags) is { } tag)
                fitting.Add((mod, tag));
        }

        ComparePools(fitting.Select(f => f.Mod).ToList(), ModSpawns.DomainOf(tags));

        foreach (var affix in fitting
                     .GroupBy(f => f.Mod.AffixType).OrderBy(g => (int)g.Key))
        {
            Section(affix.Key.ToString());
            foreach (var (mod, tag) in affix
                         .OrderBy(f => Join(f.Mod.Groups), StringComparer.Ordinal).ThenBy(f => f.Mod.MinLevel))
            {
                Line("Key", mod.Key);
                Field("  UserFriendlyName", () => mod.UserFriendlyName);
                Field("  Domain", () => mod.Domain);
                Field("  Groups", () => Join(mod.Groups));
                Field("  MinLevel", () => mod.MinLevel);
                Field("  IsEssence", () => mod.IsEssence);
                Field("  Tier", () => mod.Tier);
                Field("  Tags", () => Join(mod.Tags?.Select(t => t?.Key)));
                Field("  Stats", () => Join(ModText.Stats(mod).Select(s => $"{s.Stat.Key} {s.Min}..{s.Max}")));
                Field("  StatDescriptions.EntriesList", () => Description(mod));
                Field("  coe weight", () => _weights != null && _weights.Raw(_path).TryGetValue(mod.Key, out var weight) ? weight : null);
                Line("  Spawn match", tag);
                Field("  Spawn values", () => Join(_spawns.Values(mod).Select(t => $"{t.Tag}={t.Value}")));
            }
        }
    }

    private static string Join<T>(IEnumerable<T> values) => values == null ? null : string.Join(", ", values);

    private void Section(string name) => _sb.AppendLine().Append("== ").AppendLine(name);

    private void Line(string name, string value) => _sb.Append(name).Append(": ").AppendLine(value);

    /// <summary>One bad offset must not lose the rest of the dump, so each field is read on its own.</summary>
    private void Field(string name, Func<object> read)
    {
        string value;
        try
        {
            value = read()?.ToString() ?? "null";
        }
        catch (Exception e)
        {
            value = $"{e.GetType().Name} {e.Message}";
        }

        Line(name, value);
    }
}

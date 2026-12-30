using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Threading.Tasks;
using System.Windows.Forms;
using ExileCore2;
using ExileCore2.PoEMemory.Elements;
using ExileCore2.PoEMemory.MemoryObjects;
using ExileCore2.Shared;
using ExileCore2.Shared.Enums;
using Hexa.NET.ImGui;
using Prophecy.Crafting;
using Prophecy.Game;
using Prophecy.UI;
using Prophecy.Weights;

namespace Prophecy;

/// <summary>Every frame: which orb is ready, which item is under the mouse, what the one can do to the other.</summary>
public sealed class Prophet : IDisposable
{
    private const int RefreshMs = 200; // the item can change under the mouse, when several orbs are used in a row

    private readonly GameController _gc;
    private readonly ProphecySettings _settings;
    private readonly Panels _panels;
    private readonly OrbLevels _levels;
    private readonly EssenceTable _essences;
    private readonly AbyssTable _abyss;
    private readonly ArchitectTable _architect;
    private readonly VaalUniques _vaalUniques;
    private readonly MouseHook _mouse = new();
    private readonly Action<string> _error;

    private Task<ModCatalog> _loading;
    private long _retryAt, _nextRefresh;
    private bool _mouseErrorShown;
    private (long Item, string Orb, WeightData Weights) _shown;
    private Prediction _prediction;
    private ((Prediction, Picks, int Version) For, Prediction Prediction) _given; // the same for when a marked mod goes
    private IReadOnlyList<RollLine> _lines; // for the Divine Orb
    private Omens _omens = Omens.None; // the same
    private string _locked;
    private readonly PickMemory _picks = new();
    private Picks _current;
    private string _selected, _selectedRemoval, _selectedLine; // the key, so it stays selected on the next item

    public Prophet(GameController gc, Graphics graphics, ProphecySettings settings, Action<string> error)
    {
        _gc = gc;
        _settings = settings;
        _panels = new Panels(graphics, settings);
        _levels = new OrbLevels(gc);
        _essences = new EssenceTable(gc);
        _abyss = new AbyssTable(gc);
        _architect = new ArchitectTable(gc);
        _vaalUniques = new VaalUniques(gc);
        _error = error;
    }

    public void Dispose() => _mouse.Dispose();

    /// <summary>The metadata path of the orb that is ready to be used, or null.</summary>
    public static string OrbPath(GameController gc)
    {
        var cursor = gc.IngameState.IngameUi.Cursor;
        // The upper bits of the action aren't cleared by the game.
        return ((int)cursor.Action & 0xFFFF) == (int)MouseActionType.UseItem ? cursor.BaseItemType?.Metadata : null;
    }

    private bool InPeacefulArea() => _gc.Area.CurrentArea is { IsHideout: true } or { IsTown: true } or { IsPeaceful: true };

    public void Render(WeightData weights)
    {
        // While Alt is held the game has no hovered item, so there is nothing to show then either.
        if (_settings.OnlyInPeacefulAreas.Value && !InPeacefulArea() || OrbPath(_gc) is not { } path || Orb.Find(path) is not { } orb || !_settings.Currency.IsOn(orb) || !_gc.Window.IsForeground() ||
            Hovered() is not var (item, label, slot) || MouseHook.IsDown((int)Keys.ShiftKey)) // Shift compares items, which leaves no room
        {
            _mouse.Release();
            _prediction = null;
            _lines = null;
            if (_settings.SavedItems.Value == 0)
                _picks.Clear();
            return;
        }

        var window = _gc.Window.GetWindowRectangleTimeCache;
        var screen = new Vector2(window.Width, window.Height);
        if (Catalog() is not { } catalog)
        {
            _panels.Message("reading the game's mods...", label, screen);
            return;
        }

        if (MinLevel(path, orb) is not { } minLevel)
        {
            _mouse.Release();
            _panels.Message("this orb's minimum modifier level can't be read: scan TieredCurrencyLevel with OffsetScanner", label, screen);
            return;
        }

        if (orb.IsEssence && _essences.Find(path) == null)
        {
            _mouse.Release();
            _panels.Message("the table of essence modifiers can't be read: scan EssenceMod... with OffsetScanner", label, screen);
            return;
        }

        if (orb.Kind == OrbKind.Desecrate && _abyss.Find(path) == null)
        {
            _mouse.Release();
            _panels.Message("the table of orbs that desecrate can't be read: scan AbyssTicket... with OffsetScanner", label, screen);
            return;
        }

        if (orb.Kind == OrbKind.CorruptAgain && _architect.Classes(path).Count == 0 || orb.Kind == OrbKind.Cultivate && !_vaalUniques.Load())
        {
            _mouse.Release();
            _panels.Message("the game's tables for this orb can't be read: scan UniqueOrigin..., MutatedUnique... and CorruptionCurrency... with OffsetScanner", label, screen);
            return;
        }

        var now = Environment.TickCount64;
        var key = (item.Address, path, weights);
        if (orb.Kind == OrbKind.Divine)
        {
            if (_lines == null || key != _shown || now >= _nextRefresh)
            {
                _nextRefresh = now + RefreshMs;
                _shown = key;
                _locked = ItemReader.Read(_gc, item)?.Unchangeable;
                _omens = ActiveOmens(orb);
                _lines = Rolls(catalog, item);
                if (_omens.OnlyImplicits)
                    _lines = _lines.Select(l => l with { Fixed = !l.IsImplicit }).ToArray();
                _current = _picks.Of(ItemReader.Id(_gc.Memory, item, slot), _settings.SavedItems.Value);
            }

            RenderRolls(label, screen);
            return;
        }

        if (_prediction == null || key != _shown || now >= _nextRefresh)
        {
            _nextRefresh = now + RefreshMs;
            _shown = key;
            _prediction = Predict(catalog, weights, item, path, orb, minLevel);
            _current = _picks.Of(ItemReader.Id(_gc.Memory, item, slot), _settings.SavedItems.Value);
            if (_prediction?.Present.Count > 0) // none on a Unique, whose picks are for all its copies
                _current.KeepMarks(_prediction.Present);
        }

        if (_prediction == null) // not an item with mods
        {
            _mouse.Release();
            return;
        }

        if (_given.For != (_prediction, _current, _current.Version))
            _given = ((_prediction, _current, _current.Version), _current.Given(_prediction));
        var prediction = _given.Prediction;
        var (families, removals) = (prediction.Families, prediction.Removals);
        var (selected, removal) = (0, -1);
        if (prediction.Blocked == null && families.Count + removals.Count > 0)
        {
            HoldMouse();
            var open = Enumerable.Range(0, families.Count).Where(i => families[i].CanRoll).ToList(); // the others are passed over
            var place = Math.Max(0, open.FindIndex(i => families[i].Family.Key == _selected));
            removal = removals.Select(r => r.Key).ToList().IndexOf(_selectedRemoval);
            var (steps, tierSteps) = _mouse.Take();
            var at = Layout.Move(removal < 0 ? place : open.Count + removal, steps, open.Count, removals.Count);
            removal = at < open.Count ? -1 : at - open.Count;
            if (open.Count > 0)
                selected = open[removal < 0 ? at : place];
            if (steps != 0 || tierSteps != 0)
            {
                _selectedRemoval = removal < 0 ? null : removals[removal].Key;
                if (removal < 0)
                    _selected = families[selected].Family.Key;
            }

            if (removal < 0)
                _current.Scroll(families[selected], tierSteps);
            else
                _current.Scroll(removals[removal], orb.Kind == OrbKind.Fracture, tierSteps);
        }
        else
            _mouse.Release();

        BlockClicks(_panels.Draw(prediction, selected, removal, _current, weights != null, label, screen));
    }

    private void RenderRolls(Rect label, Vector2 screen)
    {
        var rolling = _lines.Where(l => l.CanRoll).ToList();
        if (_locked != null || rolling.Count == 0)
        {
            _mouse.Release();
            if (_lines.Count > 0)
                _panels.Message(_locked ?? (_omens.OnlyImplicits ? $"{_omens.Active[0]}: no implicit modifier of this item can change" : "No value of this item can change"), label, screen);
            return;
        }

        HoldMouse();
        var selected = Math.Max(0, rolling.FindIndex(l => l.Key == _selectedLine));
        var (steps, valueSteps) = _mouse.Take();
        selected = Math.Clamp(selected + steps, 0, rolling.Count - 1);
        if (steps != 0 || valueSteps != 0)
            _selectedLine = rolling[selected].Key;
        _current.Scroll(rolling[selected], valueSteps);
        BlockClicks(_panels.Draw(_lines, selected, _current, _omens, label, screen));
    }

    /// <summary>With the setting on, an orb can only be used on an item with picks while Shift is held.</summary>
    private void BlockClicks(bool hasPicks) =>
        _mouse.BlockClicks(hasPicks && _settings.ShiftToUse.Value && !ImGui.GetIO().WantCaptureMouse); // a HUD window may be over the item

    private void HoldMouse()
    {
        _mouse.Hold();
        if (_mouse.Error == null || _mouseErrorShown)
            return;
        _mouseErrorShown = true;
        _error(_mouse.Error);
    }

    /// <summary>What a Divine Orb can do to the item.</summary>
    public IReadOnlyList<RollLine> Rolls(ModCatalog catalog, Entity item) => RollReader.Read(_gc.Memory, item, catalog.Text);

    /// <summary>0 for an orb without one, null when it can't be read.</summary>
    public int? MinLevel(string path, Orb orb) => orb.HasMinLevel ? _levels.Find(path) : 0;

    /// <summary>Null when it isn't an item with mods.</summary>
    public Prediction Predict(ModCatalog catalog, WeightData weights, Entity item, string path, Orb orb, int minLevel)
    {
        if (ItemReader.Read(_gc, item) is not { } state)
            return null;
        var itemClass = _gc.Files.BaseItemTypes.Translate(state.Path)?.ClassName;
        var omens = ActiveOmens(orb);
        if (orb.Kind == OrbKind.Remove)
            return Prediction.Remove(state, orb, catalog.TextOf, omens);
        if (orb.Kind == OrbKind.Corrupt)
            return Prediction.Corrupt(state, orb, Corruption.Of(state, itemClass), catalog.Enchantments(state.Tags, ItemReader.IsHeadhunter(item)), omens);
        if (orb.Kind == OrbKind.CorruptAgain)
            return Prediction.CorruptAgain(state, orb, itemClass, _architect.Classes(path), catalog.Enchantments(state.Tags, ItemReader.IsHeadhunter(item)));
        if (orb.Kind == OrbKind.Cultivate)
            return _vaalUniques.Of(catalog, item) is { } unique ? Prediction.Cultivate(state, orb, unique, catalog.TextOf) : null;
        if (orb.Kind == OrbKind.Fracture)
            return Prediction.Fracture(state, orb, catalog.TextOf);
        if (orb.Kind == OrbKind.Desecrate)
            return _abyss.Find(path) is { } abyss
                ? Prediction.Desecrate(state, orb, itemClass, abyss.Classes, abyss.MaxItemLevel, catalog.TextOf, omens) : null;
        if (orb.IsEssence)
            return Prediction.Make(state, orb, catalog.Added(_essences.Find(path) ?? [], itemClass, state.Tags,
                key => weights?.Weight(state.Path, key)), catalog.TextOf, omens);
        return Prediction.Make(state, orb, minLevel, catalog.Families(state.Tags), tier => weights?.Weight(state.Path, tier.Key),
            catalog.TextOf, omens);
    }

    /// <summary>Those that the orb triggers.</summary>
    private Omens ActiveOmens(Orb orb) => Omens.For(orb, OmenReader.Active(_gc));

    private (Entity Item, Rect Label, Vector2 Slot)? Hovered()
    {
        var hover = _gc.IngameState.UIHover;
        if (hover is null or { Address: 0 })
            return null;
        var icon = hover.AsObject<HoverItemIcon>();
        Entity item;
        try
        {
            item = icon.Item;
        }
        catch (NullReferenceException) // HUD's own, when the label closes while it is read
        {
            return null;
        }

        if (item is not { Address: not 0, IsValid: true })
            return null;
        var label = icon.Tooltip?.GetClientRect() ?? RectangleF.Empty;
        var slot = hover.GetClientRect();
        var rect = label is { Width: > 1, Height: > 1 } ? label : slot;
        return (item, new Rect(rect.X, rect.Y, rect.Width, rect.Height), new Vector2(slot.X, slot.Y));
    }

    /// <summary>Null while it is being read. When that fails, it is tried again after a while.</summary>
    public ModCatalog Catalog()
    {
        if (_loading == null && Environment.TickCount64 >= _retryAt)
            _loading = Task.Run(() => new ModCatalog(_gc));
        if (_loading is not { IsCompleted: true })
            return null;
        if (_loading.IsCompletedSuccessfully)
            return _loading.Result;
        _error($"reading the game's mods failed: {_loading.Exception?.InnerException}");
        _loading = null;
        _retryAt = Environment.TickCount64 + 30_000;
        return null;
    }
}

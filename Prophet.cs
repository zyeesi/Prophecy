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
    private readonly WarpingRunes _runes;
    private readonly MouseHook _mouse = new();
    private readonly Action<string> _error;

    private Task<ModCatalog> _loading;
    private ModCatalog _catalog;
    private string _catalogError; // why the last reading failed
    private long _retryAt, _retryMs = 30_000, _nextRefresh;
    private string _mouseError;
    private (long Item, string Orb, WeightData Weights, ModCatalog Catalog) _shown;
    private string _fingerprint; // of what was calculated last, or null
    private Prediction _prediction;
    private ((Prediction, Picks, int Version) For, Prediction Prediction) _given; // the same for when a marked mod goes
    private IReadOnlyList<RollLine> _lines; // for the Divine Orb
    private Omens _omens = Omens.None; // the same
    private string _locked;
    private IReadOnlyList<string> _runeTags = []; // null when they can't be read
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
        _runes = new WarpingRunes(gc);
        _error = error;
    }

    public void Dispose() => _mouse.Dispose();

    public void LeaveArea() => _mouse.Unhook();

    /// <summary>The metadata path of the orb that is ready to be used, or null.</summary>
    public static string OrbPath(GameController gc)
    {
        var cursor = gc.IngameState.IngameUi.Cursor;
        // The action is one byte. The game does not clear the three after it.
        return (byte)cursor.Action == (byte)MouseActionType.UseItem ? cursor.BaseItemType?.Metadata : null;
    }

    private bool InPeacefulArea() => _gc.Area.CurrentArea is { IsHideout: true } or { IsTown: true } or { IsPeaceful: true };

    public void Render(WeightData weights)
    {
        if (ReadyOrb() is not var (path, orb) || !_settings.Currency.IsOn(orb) && !Blocks(orb))
        {
            _mouse.Unhook();
            Close();
            return;
        }

        KeepMouse(); // already before an item is hovered, so that not even the first click gets through
        // While Alt is held the game has no hovered item, so there is nothing to show then either.
        if (Hovered() is not var (item, label, slot))
        {
            _mouse.Release();
            Close(MouseHook.IsDown((int)Keys.ShiftKey)); // using an orb can make the game lose the item for a moment
            return;
        }

        // First, so that it doesn't depend on what the panels show. A HUD window may be over the item.
        _mouse.BlockClicks(Blocks(orb) && ItemReader.HasMods(item) && !ImGui.GetIO().WantCaptureMouse);
        if (!_settings.Currency.IsOn(orb))
        {
            _mouse.ReleaseWheel();
            Close();
        }
        else if (MouseHook.IsDown((int)Keys.ShiftKey)) // it compares items, which leaves no room
        {
            _mouse.ReleaseWheel();
            _nextRefresh = 0; // the orb may be used now
        }
        else if (!RenderPanels(weights, path, orb, item, label, slot))
            _mouse.ReleaseWheel();
    }

    /// <summary>The orb that is ready to be used, where the plugin works.</summary>
    private (string Path, Orb Orb)? ReadyOrb() =>
        (!_settings.OnlyInPeacefulAreas.Value || InPeacefulArea()) && OrbPath(_gc) is { } path && Orb.Find(path) is { } orb && _gc.Window.IsForeground()
            ? (path, orb) : null;

    /// <summary>It can only be used while Shift is held.</summary>
    private bool Blocks(Orb orb) => _settings.ShiftToUse.Value && _settings.BlockedCurrency.IsOn(orb);

    private void Close(bool keepPicks = false)
    {
        _shown = default;
        _fingerprint = null;
        _prediction = null;
        _lines = null;
        if (_settings.SavedItems.Value == 0 && !keepPicks)
            _picks.Clear();
    }

    /// <summary>False when there is nothing to select, so the wheel isn't needed.</summary>
    private bool RenderPanels(WeightData weights, string path, Orb orb, Entity item, Rect label, Vector2 slot)
    {
        var window = _gc.Window.GetWindowRectangleTimeCache;
        var screen = new Vector2(window.Width, window.Height);
        var catalog = Catalog();
        if (catalog == null || orb.NeedsPool && catalog.Problem != null)
            return Message(catalog?.Problem ?? _catalogError ?? "reading the game's mods...");
        if (MinLevel(path, orb) is not { } minLevel)
            return Message("this orb's minimum modifier level can't be read: scan TieredCurrencyLevel with OffsetScanner");
        if (orb.IsEssence && _essences.Find(path) == null)
            return Message("the table of essence modifiers can't be read: scan EssenceMod... with OffsetScanner");
        if (orb.Kind == OrbKind.Desecrate && _abyss.Find(path) == null)
            return Message("the table of orbs that desecrate can't be read: scan AbyssTicket... with OffsetScanner");
        if (orb.Kind == OrbKind.CorruptAgain && _architect.Classes(path).Count == 0 || orb.Kind == OrbKind.Cultivate && !_vaalUniques.Load())
            return Message("the game's tables for this orb can't be read: scan UniqueOrigin..., MutatedUnique... and CorruptionCurrency... with OffsetScanner");

        Refresh(catalog, weights, path, orb, item, slot, minLevel);
        if (orb.NeedsPool && _runeTags == null)
            return Message("the modifiers that this item's rune allows can't be read: scan WarpingRuneTag with OffsetScanner");
        if (orb.Kind == OrbKind.Divine)
            return _lines != null && RenderRolls(label, screen);
        if (_prediction == null) // not an item with mods
            return false;

        if (_given.For != (_prediction, _current, _current.Version))
            _given = ((_prediction, _current, _current.Version), _current.Given(_prediction));
        var prediction = _given.Prediction;
        var (families, removals) = (prediction.Families, prediction.Removals);
        var (selected, removal) = (0, -1);
        var canSelect = prediction.Blocked == null && families.Count + removals.Count > 0;
        if (canSelect)
        {
            _mouse.HoldWheel();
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

        _panels.Draw(prediction, selected, removal, _current, weights != null, label, screen);
        return canSelect;

        bool Message(string text)
        {
            _panels.Message(text, label, screen);
            return false;
        }
    }

    /// <summary>
    /// Looks at the item now and then, and only calculates again when something about it has changed. When that fails, it is
    /// tried again the next time.
    /// </summary>
    private void Refresh(ModCatalog catalog, WeightData weights, string path, Orb orb, Entity item, Vector2 slot, int minLevel)
    {
        var now = Environment.TickCount64;
        var key = (item.Address, path, weights, catalog);
        if (key == _shown && now < _nextRefresh)
            return;
        _nextRefresh = now + RefreshMs;
        var id = ItemReader.Id(_gc.Memory, item, slot);
        _current = _picks.Of(id, _settings.SavedItems.Value);
        var active = OmenReader.Active(_gc);
        _runeTags = RuneTags(item);
        var fingerprint = ItemReader.Fingerprint(_gc.Memory, item) is { } text
            ? $"{text}|{string.Join("|", active.Select(o => o.Path).Concat(_runeTags ?? []))}" : null;
        if (key == _shown && fingerprint != null && fingerprint == _fingerprint)
            return;

        _shown = key;
        _fingerprint = null;
        _prediction = null;
        _lines = null;
        if (fingerprint == null) // not an item with mods
            return;
        if (orb.Kind == OrbKind.Divine)
        {
            _omens = Omens.For(orb, active);
            if (ItemReader.Read(_gc, item) is not { } state)
                return;
            _locked = Prediction.WhyNot(state, orb, _omens);
            var lines = Rolls(catalog, item);
            _lines = _omens.OnlyImplicits ? lines.Select(l => l with { Fixed = !l.IsImplicit }).ToArray() : lines;
        }
        else
        {
            _prediction = Predict(catalog, weights, item, path, orb, minLevel);
            if (_prediction == null)
                return;
            if (id.Name != null && _prediction.Present.Count > 0) // only for a Rare: the others share their picks, and a Unique has none here
                _current.KeepMarks(_prediction.Present);
        }

        _fingerprint = fingerprint;
    }

    private bool RenderRolls(Rect label, Vector2 screen)
    {
        var rolling = _lines.Where(l => l.CanRoll).ToList();
        if (_locked != null || rolling.Count == 0)
        {
            _panels.Message(_locked ?? (_omens.OnlyImplicits ? $"{_omens.Active[0]}: no implicit modifier of this item can change" : "No value of this item can change"), label, screen);
            return false;
        }

        _mouse.HoldWheel();
        var selected = Math.Max(0, rolling.FindIndex(l => l.Key == _selectedLine));
        var (steps, valueSteps) = _mouse.Take();
        selected = Math.Clamp(selected + steps, 0, rolling.Count - 1);
        if (steps != 0 || valueSteps != 0)
            _selectedLine = rolling[selected].Key;
        _current.Scroll(rolling[selected], valueSteps);
        _panels.Draw(_lines, selected, _current, _omens, label, screen);
        return true;
    }

    private void KeepMouse()
    {
        _mouse.Keep();
        if (_mouse.Error == _mouseError)
            return;
        _mouseError = _mouse.Error;
        if (_mouseError != null)
            _error(_mouseError);
    }

    /// <summary>What a Divine Orb can do to the item.</summary>
    public IReadOnlyList<RollLine> Rolls(ModCatalog catalog, Entity item) => RollReader.Read(_gc.Memory, item, catalog.Text);

    /// <summary>0 for an orb without one, null when it can't be read.</summary>
    public int? MinLevel(string path, Orb orb) => orb.HasMinLevel ? _levels.Find(path) : 0;

    /// <summary>What its socketed runes add to its tags. Null when that can't be read.</summary>
    public IReadOnlyList<string> RuneTags(Entity item) => _runes.Tags(item);

    /// <summary>Null when it isn't an item with mods.</summary>
    public Prediction Predict(ModCatalog catalog, WeightData weights, Entity item, string path, Orb orb, int minLevel)
    {
        if (ItemReader.Read(_gc, item) is not { } state)
            return null;
        var runeTags = RuneTags(item) ?? [];
        state = state with { CanBeRare = catalog.RareNames.Fit(state.Tags), Tags = [.. state.Tags, .. runeTags], RuneTags = runeTags };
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
            return Prediction.Make(state, orb, catalog.Added(_essences.Find(path) ?? [], itemClass, state.Tags, state.RuneTags,
                key => weights?.Weight(state.Path, key)), catalog.TextOf, omens);
        return Prediction.Make(state, orb, minLevel, catalog.Families(state.Tags, state.RuneTags), tier => weights?.Weight(state.Path, tier.Key),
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

    /// <summary>
    /// Null while it is being read. When that fails, or something is missing, it is tried again after a while, and less and
    /// less often.
    /// </summary>
    public ModCatalog Catalog()
    {
        if (_loading is { IsCompleted: true })
        {
            if (_loading.IsCompletedSuccessfully)
                _catalog = _loading.Result;
            else
                _catalogError = $"the game's modifiers can't be read: {_loading.Exception?.InnerException?.Message}";
            if (!_loading.IsCompletedSuccessfully || _catalog.Problem != null)
            {
                _error(_loading.Exception?.InnerException?.ToString() ?? _catalog.Problem);
                _retryAt = Environment.TickCount64 + _retryMs;
                _retryMs *= 2;
            }

            _loading = null;
        }

        if (_loading == null && _catalog is not { Problem: null } && Environment.TickCount64 >= _retryAt)
            _loading = Task.Run(() => new ModCatalog(_gc));
        return _catalog;
    }
}

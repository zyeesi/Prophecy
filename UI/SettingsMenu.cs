using System;
using System.Numerics;
using ExileCore2.Shared.Nodes;
using Hexa.NET.ImGui;
using Prophecy.Weights;
using Color = System.Drawing.Color;

namespace Prophecy.UI;

/// <summary>The plugin's page in HUD's settings.</summary>
public sealed class SettingsMenu
{
    private const float SliderWidth = 240, TipWidth = 420;
    private const int CurrencyColumns = 3;

    private readonly ProphecySettings _settings;
    private readonly WeightStore _weights;
    private readonly (string Name, ToggleNode Node)[] _currency, _blocked;

    public SettingsMenu(ProphecySettings settings, WeightStore weights)
    {
        _settings = settings;
        _weights = weights;
        _currency = Toggles(settings.Currency);
        _blocked = Toggles(settings.BlockedCurrency);
    }

    private static (string Name, ToggleNode Node)[] Toggles(CurrencySettings currency) =>
        [
            ("Transmutation, Augmentation", currency.TransmutationAndAugmentation), ("Regal Orb", currency.Regal), ("Exalted Orb", currency.Exalted),
            ("Chaos Orb", currency.Chaos), ("Essences, alloys", currency.EssencesAndAlloys), ("Orb of Annulment", currency.Annulment),
            ("Fracturing Orb", currency.Fracturing), ("Divine Orb", currency.Divine), ("Abyssal bones", currency.AbyssalBones),
            ("Vaal Orb", currency.Vaal), ("Architect's Orb", currency.Architect), ("Vaal Cultivation Orb", currency.VaalCultivation)
        ];

    public void Draw()
    {
        Section("General");
        Toggle("Only in peaceful areas", _settings.OnlyInPeacefulAreas, "Hideouts, towns and other areas without monsters. Anywhere else the plugin does nothing.");
        Slider("Items to remember", _settings.SavedItems,
            "How many items keep the modifiers you picked, until HUD closes. After that, the item you hovered longest ago is forgotten.\n\n0 forgets them as soon as the panels close.");

        Section("Currency");
        ImGui.TextDisabled("Nothing is shown for currency that is off, and the mouse wheel works as usual.");
        DrawCurrency("Currency", _currency);

        Section("Accidental clicks");
        Toggle("Hold Shift to use currency", _settings.ShiftToUse,
            "A left click with currency on an item is blocked unless you hold Shift. This also goes for currency that is off above, and when it can't be used on the item.");
        ImGui.BeginDisabled(!_settings.ShiftToUse.Value);
        ImGui.TextDisabled("Currency that is off here can be used without Shift.");
        DrawCurrency("Blocked", _blocked);
        ImGui.EndDisabled();

        Section("Panels");
        Toggle("Show active omens", _settings.ShowOmens,
            "Lists the active omens and what they do together. The odds include them either way, and you still see a warning for an omen that isn't included.");
        var scale = _settings.TextScale.Value;
        ImGui.SetNextItemWidth(SliderWidth);
        if (ImGui.SliderFloat("Text size", ref scale, _settings.TextScale.Min, _settings.TextScale.Max, "%.2f"))
            _settings.TextScale.Value = Math.Clamp(scale, _settings.TextScale.Min, _settings.TextScale.Max);
        Slider("Fewest rows in the list", _settings.MinRows, "The list is as high as the item's description. Next to a short one, it still has this many rows.");
        Colour("Background", _settings.Background);

        Section("Weights");
        DrawWeights();

        Section("Debugging");
        _settings.DumpKey.DrawPickerButton($"Debug dump: {_settings.DumpKey.Value}###Dump");
        Tip("Hover an item, with currency on the cursor or not, and press this key. It writes what the plugin reads to a file in config/Prophecy/Logs.");
    }

    private static void DrawCurrency(string id, (string Name, ToggleNode Node)[] currency)
    {
        if (!ImGui.BeginTable(id, CurrencyColumns, ImGuiTableFlags.SizingFixedFit | ImGuiTableFlags.NoHostExtendX))
            return;
        foreach (var (name, node) in currency)
        {
            ImGui.TableNextColumn();
            Toggle(name, node);
        }

        ImGui.EndTable();
    }

    private void DrawWeights()
    {
        ImGui.AlignTextToFramePadding();
        ImGui.TextUnformatted(_weights.Data is { } data ? $"{data.Count} weights from {_weights.Saved:yyyy-MM-dd}" : "No weights yet, so most odds can't be shown");
        ImGui.SameLine();
        var busy = _weights.IsBusy;
        ImGui.BeginDisabled(busy);
        if (ImGui.Button(busy ? "Please wait...###Download" : "Download###Download"))
            _ = _weights.Download();
        ImGui.EndDisabled();
        Tip("Gets the current weights from Craft of Exile. This is only done by itself when there are none yet. Do it again after a patch.");
    }

    private static void Section(string title)
    {
        ImGui.Spacing();
        ImGui.SeparatorText(title);
    }

    private static void Toggle(string name, ToggleNode node, string tip = null)
    {
        var value = node.Value;
        if (ImGui.Checkbox(name, ref value))
            node.Value = value;
        Tip(tip);
    }

    private static void Slider(string name, RangeNode<int> node, string tip)
    {
        var value = node.Value;
        ImGui.SetNextItemWidth(SliderWidth);
        if (ImGui.SliderInt(name, ref value, node.Min, node.Max))
            node.Value = Math.Clamp(value, node.Min, node.Max);
        Tip(tip);
    }

    private static void Colour(string name, ColorNode node)
    {
        var now = node.Value;
        var value = new Vector4(now.R, now.G, now.B, now.A) / 255;
        if (!ImGui.ColorEdit4(name, ref value, ImGuiColorEditFlags.NoInputs | ImGuiColorEditFlags.AlphaBar | ImGuiColorEditFlags.AlphaPreviewHalf))
            return;
        value = Vector4.Clamp(value, Vector4.Zero, Vector4.One) * 255;
        node.Value = Color.FromArgb((int)MathF.Round(value.W), (int)MathF.Round(value.X), (int)MathF.Round(value.Y), (int)MathF.Round(value.Z));
    }

    /// <summary>A (?) after the last control, with a hint when it is hovered.</summary>
    private static void Tip(string text)
    {
        if (text == null)
            return;
        ImGui.SameLine();
        ImGui.TextDisabled("(?)");
        if (!ImGui.IsItemHovered())
            return;
        ImGui.BeginTooltip();
        ImGui.PushTextWrapPos(TipWidth);
        ImGui.TextUnformatted(text);
        ImGui.PopTextWrapPos();
        ImGui.EndTooltip();
    }
}

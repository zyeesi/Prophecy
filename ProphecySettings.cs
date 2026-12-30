using System.Drawing;
using System.Windows.Forms;
using ExileCore2.Shared.Attributes;
using ExileCore2.Shared.Interfaces;
using ExileCore2.Shared.Nodes;
using Prophecy.Crafting;

namespace Prophecy;

/// <summary>The names and hints that the user sees are in UI/SettingsMenu.cs.</summary>
public class ProphecySettings : ISettings
{
    public ToggleNode Enable { get; set; } = new ToggleNode(true);

    public ToggleNode OnlyInPeacefulAreas { get; set; } = new ToggleNode(true);
    public ToggleNode ShiftToUse { get; set; } = new ToggleNode(false);
    public RangeNode<int> SavedItems { get; set; } = new RangeNode<int>(10, 0, 60);

    [Submenu]
    public CurrencySettings Currency { get; set; } = new();
    /// <summary>What ShiftToUse is for.</summary>
    [Submenu]
    public CurrencySettings BlockedCurrency { get; set; } = new();

    public ToggleNode ShowOmens { get; set; } = new ToggleNode(true);
    public RangeNode<float> TextScale { get; set; } = new RangeNode<float>(1f, 0.5f, 2f);
    public RangeNode<int> MinRows { get; set; } = new RangeNode<int>(12, 5, 40);
    public ColorNode Background { get; set; } = new ColorNode(Color.FromArgb(235, 10, 10, 12));

    public HotkeyNodeV2 DumpKey { get; set; } = new HotkeyNodeV2(Keys.NumPad6);
}

/// <summary>A toggle for each kind of currency.</summary>
[Submenu]
public class CurrencySettings
{
    public ToggleNode TransmutationAndAugmentation { get; set; } = new ToggleNode(true);
    public ToggleNode Regal { get; set; } = new ToggleNode(true);
    public ToggleNode Exalted { get; set; } = new ToggleNode(true);
    public ToggleNode Chaos { get; set; } = new ToggleNode(true);
    public ToggleNode EssencesAndAlloys { get; set; } = new ToggleNode(true);
    public ToggleNode Annulment { get; set; } = new ToggleNode(true);
    public ToggleNode Fracturing { get; set; } = new ToggleNode(true);
    public ToggleNode Divine { get; set; } = new ToggleNode(true);
    public ToggleNode Vaal { get; set; } = new ToggleNode(true);
    public ToggleNode Architect { get; set; } = new ToggleNode(true);
    public ToggleNode VaalCultivation { get; set; } = new ToggleNode(true);
    public ToggleNode AbyssalBones { get; set; } = new ToggleNode(true);

    public bool IsOn(Orb orb) => Of(orb).Value;

    private ToggleNode Of(Orb orb) => orb.Kind switch
    {
        OrbKind.Essence => EssencesAndAlloys,
        OrbKind.Remove => Annulment,
        OrbKind.Fracture => Fracturing,
        OrbKind.Divine => Divine,
        OrbKind.Corrupt => Vaal,
        OrbKind.CorruptAgain => Architect,
        OrbKind.Cultivate => VaalCultivation,
        OrbKind.Desecrate => AbyssalBones,
        _ when orb.Removes => Chaos,
        _ when orb.Makes == Rarity.Magic => TransmutationAndAugmentation,
        _ when orb.Needs == Rarity.Magic => Regal,
        _ => Exalted
    };
}

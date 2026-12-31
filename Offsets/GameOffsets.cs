namespace Prophecy.Offsets;

/// <summary>What HUD doesn't have. OffsetScanner finds these again after a game patch and writes them here.</summary>
internal static class GameOffsets
{
    /// <summary>Base component: byte, bit 0x01 when the item is corrupted, and also bit 0x40 when it is Twice Corrupted.</summary>
    public const int BaseCorruption = 0xC7;

    /// <summary>Mods component: byte, how many mods are fractured. They are the first ones of the explicit list.</summary>
    public const int ModsFracturedCount = 0x92;

    /// <summary>ItemMod: byte, how the mod got on the item, see ModOrigin. The bytes after it are not cleared by the game.</summary>
    public const int ItemModOrigin = 0x38;

    /// <summary>
    /// Row of Mods.dat: int64 count, then the address of that many int32 values, one per tag of the row. 1 means that
    /// the mod can roll on an item with the tag, 0 that it can't.
    /// </summary>
    public const int ModRecordSpawnValues = 0x2A5;

    /// <summary>Row of TieredCurrency.dat: int32, the minimum modifier level of a Greater or Perfect orb.</summary>
    public const int TieredCurrencyLevel = 0x14;

    /// <summary>Row of EssenceMods.dat: reference to the row of EssenceTargetItemCategories.dat with the item classes.</summary>
    public const int EssenceModCategory = 0x10;

    /// <summary>Row of EssenceMods.dat: reference to the row of Mods.dat that the essence adds.</summary>
    public const int EssenceModMod = 0x20;

    /// <summary>Row of EssenceMods.dat: list (int64 count, then address) of references to Mods.dat, one of which is added.</summary>
    public const int EssenceModOutcomes = 0x48;

    /// <summary>Row of EssenceMods.dat: list (int64 count, then address) of int32 weights for those.</summary>
    public const int EssenceModWeights = 0x58;

    /// <summary>Row of EssenceTargetItemCategories.dat: list (int64 count, then address) of references to ItemClasses.dat.</summary>
    public const int EssenceCategoryClasses = 0x8;

    /// <summary>Row of AbyssBenchTicketTypes.dat: list (int64 count, then address) of references to ItemClasses.dat.</summary>
    public const int AbyssTicketClasses = 0x10;

    /// <summary>Row of AbyssBenchTicketTypes.dat: int32, the maximum item level of an orb that desecrates.</summary>
    public const int AbyssTicketMaxItemLevel = 0x28;

    /// <summary>Row of IndexableMonsterMods.dat: reference to the row of Mods.dat that the number is for.</summary>
    public const int IndexableMonsterModMod = 0x4;

    /// <summary>Row of ArchnemesisMods.dat: address of the name that the game shows for a monster mod.</summary>
    public const int ArchnemesisModName = 0x10;

    /// <summary>Row of UniqueOrigins.dat: reference to the row of Origin.dat, such as Vaal.</summary>
    public const int UniqueOriginOrigin = 0x10;

    /// <summary>Row of Incursion2MutatedUniqueModsClient.dat: list (int64 count, then address) of references to Mods.dat.</summary>
    public const int MutatedUniqueMods = 0x8;

    /// <summary>Row of Incursion2CorruptionCurrencies.dat: list (int64 count, then address) of references to ItemClasses.dat.</summary>
    public const int CorruptionCurrencyClasses = 0x10;

    /// <summary>Row of Mods.dat: list (int64 count, then address) of references to Tags.dat: what kind of mod it is, such as lightning.</summary>
    public const int ModRecordTypeTags = 0x20B;

    /// <summary>Mods component: reference to the row of AlternateQualityTypes.dat of its catalyst quality, or 0.</summary>
    public const int ModsQualityType = 0x1C0;

    /// <summary>Mods component: int32, how much of that quality.</summary>
    public const int ModsQualityAmount = 0x1D0;

    /// <summary>Row of AlternateQualityTypes.dat: address of its name in the tooltip.</summary>
    public const int QualityTypeName = 0x8;

    /// <summary>Row of AlternateQualityTypes.dat: reference to the row of ModEffectStats.dat with what it is for.</summary>
    public const int QualityTypeEffect = 0x20;

    /// <summary>Row of ModEffectStats.dat: list (int64 count, then address) of references to Tags.dat, the kind of mods.</summary>
    public const int ModEffectTags = 0x10;

    /// <summary>Row of Words.dat: address of the word.</summary>
    public const int WordText = 0x4;

    /// <summary>Row of Words.dat: list (int64 count, then address) of references to Tags.dat, the items that the word is for.</summary>
    public const int WordTags = 0xC;

    /// <summary>Row of Words.dat: list (int64 count, then address) of int32 values for those. 0 means that it is not for them.</summary>
    public const int WordValues = 0x1C;

    /// <summary>Row of Expedition2WarpingRuneStatToTag.dat: reference to the row of Tags.dat that an item with the rune gets.</summary>
    public const int WarpingRuneTag = 0x10;

    /// <summary>Toggleable component of an omen: int32, 1 when it is active.</summary>
    public const int ToggleableActive = 0x18;
}

using System.Collections.Generic;

namespace Prophecy.Mappings;

/// <summary>Which monster mod each ID of Headhunter's corruption enchantments stands for.</summary>
/// <remarks>
/// The game has this in IndexableMonsterMods.dat, but doesn't always have that table in memory. It seems to load it only
/// once you have seen an item with one of these enchantments, such as if you already own one. MonsterModNames tries the
/// game's table first and only uses this copy without it.
/// The names are always read from the game, in its language. Those in the comments are only there to read this list.
/// Read from the game on 2026-12-29. A patch may change it.
/// </remarks>
public static class HeadhunterIds
{
    public static readonly IReadOnlyDictionary<int, string> Mods = new Dictionary<int, string>
    {
        [1] = "MonsterDamageGainedAsFire1", // Extra Fire Damage
        [2] = "MonsterDamageGainedAsCold1", // Extra Cold Damage
        [3] = "MonsterDamageGainedAsLightning1", // Extra Lightning Damage
        [4] = "MonsterIncreasedSpeed1", // Hasted
        [5] = "MonsterCriticalStrikeChance1", // Extra Crits
        [6] = "MonsterStunDamageIncrease1", // Stuns
        [7] = "MonsterExtraArmour1", // Armoured
        [8] = "MonsterExtraEvasion1", // Evasive
        [9] = "MonsterExtraEnergyShield1", // Extra Energy Shield
        [10] = "MonsterAlwaysPoison1", // Always Poisons
        [11] = "MonsterAlwaysBleed1", // Always Bleeds
        [12] = "MonsterBurningGroundOnDeath1", // Periodically unleashes Fire
        [13] = "MonsterChilledGroundOnDeath1", // Periodically unleashes Ice
        [14] = "MonsterShockedGroundOnDeath1", // Periodically unleashes Lightning
        [15] = "MonsterImmuneToStun1", // Increased Stun Threshold
        [16] = "MonsterStunResilience1", // Stun Resistant
        [17] = "MonsterFireResistance1", // Fire Resistant
        [18] = "MonsterColdResistance1", // Cold Resistant
        [19] = "MonsterLightningResistance1", // Lightning Resistant
        [20] = "MonsterArmourPenetration1", // Breaks Armour
        [21] = "MonsterIncreasedAccuracy1", // Accurate
        [22] = "MonsterDamageGainedAsChaos1", // Extra Chaos Damage
        [23] = "MonsterLifeRegenerationRatePercentage1", // Regenerates Life
        [24] = "MonsterAdditionalProjectiles1", // Additional Projectiles
        [25] = "MonsterAreaOfEffect1", // Increased Area of Effect
        [26] = "MonsterIgniteChanceIncrease1", // All Damage Ignites
        [27] = "MonsterFreezeDamageIncrease1", // All Damage Chills
        [28] = "MonsterShockChanceIncrease1", // All Damage Shocks
        [29] = "MonsterBurningGroundTrail1", // Trail of Fire
        [30] = "MonsterChilledGroundTrail1", // Trail of Ice
        [31] = "MonsterShockedGroundTrail1", // Trail of Lightning
        [32] = "MonsterImmuneToSlow1", // Slow Resistant
        [33] = "MonsterModReducedCritMulti1", // Crit Resistant
        [34] = "MonsterChaosResistance1", // Chaos Resistant
        [35] = "MonsterFlameBeacons1", // Periodic Fire Explosions
        [36] = "MonsterFrostBeacons1", // Periodic Cold Explosions
        [37] = "MonsterLightningBeacons1", // Periodic Lightning Explosions
        [38] = "MonsterPrismaticBeacons1", // Periodic Elemental Explosions
        [39] = "MonsterPhysicalDamageAura1", // Extra Physical Damage Aura
        [40] = "MonsterIncreasedSpeedAura1", // Haste Aura
        [41] = "MonsterEnergyShieldAura1", // Energy Shield Aura
        [42] = "MonsterResistanceAura1", // Elemental Resistance Aura
        [43] = "MonsterTemporalAura1", // Temporal Bubble
        [44] = "MonsterHinderAura1", // Hinder Aura
        [45] = "MonsterPreventRecoveryAura1", // Prevents Recovery Above 50%
        [46] = "MonsterImmuneAura1", // Periodic Invulnerability Aura
        [47] = "MonsterManaSiphonAura1", // Siphons Mana and Deals Lightning Damage
        [48] = "MonsterHealingNova1", // Heals Allies and Suppresses Foe Recovery
        [49] = "MonsterFlaskRemovalAura1", // Siphons Flask Charges
        [50] = "MonsterRevivesMinions1", // Reviving Minions
        [51] = "MonsterMinionsTakeLifeInstead1", // Damage Taken From Minions First
        [52] = "MonsterShroudWalker1", // Shroud Walker
        [53] = "MonsterPeriodicEnrage1", // Periodically Enrages
        [54] = "MonsterCorpseExploder1", // Explodes Nearby Corpses
        [55] = "MonsterLightningMirage1", // Lightning Mirage When Hit
        [56] = "MonsterMagmaBarrier1", // Magma Barrier
        [57] = "MonsterGlacialPrison1", // Conjures Ice Prisons
        [58] = "MonsterFlamewaller1", // Conjures Flamewalls
        [59] = "MonsterLightningStorms1", // Conjures Lightning Storms
        [60] = "MonsterLivingCrystals1", // Volatile Crystals
        [61] = "MonsterVolatilePlants1", // Volatile Plants
        [62] = "MonsterVolatileRocks1", // Volatile Crag
        [63] = "MonsterProximalTangibility1", // Proximal Tangibility
        [64] = "MonsterBombardier1", // Bombardier
        [65] = "MonsterSoulEater1", // Soul Eater
        [66] = "MonsterImmuneAura2", // Empowered Periodic Invulnerability Aura
        [67] = "MonsterManaSiphonAura2", // Siphons Mana and Deals Lightning Damage
        [68] = "MonsterRevivesMinions2", // Empowered Reviving Minions
        [69] = "MonsterShroudWalker2", // Shroud Walker
        [70] = "MonsterPeriodicEnrage2", // Enraged
        [71] = "MonsterLightningMirage2", // Lightning Mirages When Hit
        [72] = "MonsterVolatilePlants2", // Empowering Volatile Plants
        [73] = "MonsterVolatileRocks2", // Empowering Volatile Crag
    };
}

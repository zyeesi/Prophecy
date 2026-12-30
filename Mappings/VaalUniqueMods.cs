using System;
using System.Collections.Generic;

namespace Prophecy.Mappings;

/// <summary>Which modifiers a Vaal Cultivation Orb can add to each Vaal Unique.</summary>
/// <remarks>
/// The game doesn't have this. It only has the modifiers themselves, and a list of those that can be replaced
/// (Incursion2MutatedUniqueModsClient.dat). No table says which Unique gets which, so the server probably decides.
/// From poe2db.tw (Vaal Cultivation Orb, Cultivated Uniques) on 2026-12-29. A patch may change it.
/// Ligurium Talisman isn't there. Three of its modifiers were seen on items in the game. The one for Self Sacrifice wasn't,
/// but no other item has that skill.
/// A Unique goes by the path of its picture, which is on the item itself and the same in every language. The comments are only there to read this list.
/// </remarks>
public static class VaalUniqueMods
{
    public static readonly IReadOnlyDictionary<string, string[]> ByPicture = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
    {
        ["Art/2DItems/Offhand/Foci/Uniques/ApepsSupremacy.dds"] = // Apep's Supremacy
        [
            "UniqueMutatedVaalChaosResistance1", // +(16-26)% to Chaos Resistance
            "UniqueMutatedVaalLifeRegenerationRatePercentage", // Regenerate (1.5-3)% of maximum Life per second
            "UniqueMutatedVaalPoisonEffectWhilePoisoned" // (30-40)% increased Magnitude of Poison you inflict while Poisoned
        ],
        ["Art/2DItems/Armours/Gloves/Uniques/AtzirisAcuity.dds"] = // Atziri's Acuity
        [
            "UniqueMutatedVaalAddedMaximumEnergyShield", // +(100-150) to maximum Energy Shield
            "UniqueMutatedVaalMaximumLifeIncreasePercent", // (5-10)% increased maximum Life
            "UniqueMutatedVaalChanceToBleed", // (30-50)% increased chance to inflict Bleeding
            "UniqueMutatedVaalLifeLeechAmount" // (20-25)% increased amount of Life Leeched
        ],
        ["Art/2DItems/Weapons/OneHandWeapons/OneHandSpears/Uniques/AtziriStaffBlood.dds"] = // Atziri's Contempt
        [
            "UniqueMutatedVaalIncreasedWeaponElementalDamagePercent", // (100-150)% increased Elemental Damage with Attacks
            "UniqueMutatedVaalLocalBaseCriticalStrikeChance", // +(2-4)% to Critical Hit Chance
            "UniqueMutatedVaalTreatResistsAsInvertedChance", // Hits have (15-30)% chance to treat Enemy Monster Elemental Resistance values as inverted
            "UniqueMutatedVaalProjectileForkChanceIfMeleeRecently" // Projectiles have (50-75)% chance to Fork if you've dealt a Melee Hit in the past eight seconds
        ],
        ["Art/2DItems/Armours/Helmets/Uniques/AtzirisDisdain.dds"] = // Atziri's Disdain
        [
            "UniqueMutatedVaalDamageRemovedFromManaBeforeLife", // 10% of Damage is taken from Mana before Life
            "UniqueMutatedVaalMaximumLifeIncreasePercent", // (5-10)% increased maximum Life
            "UniqueMutatedVaalPercentDamageGoesToMana" // (6-10)% of Damage taken Recouped as Mana
        ],
        ["Art/2DItems/Weapons/TwoHandWeapons/Staves/Uniques/AtziriStaff.dds"] = // Atziri's Rule
        [
            "UniqueMutatedVaalSpellChanceToFireTwoAdditionalProjectiles1", // (10-25)% chance for Spell Skills to fire 2 additional Projectiles
            "UniqueMutatedVaalLifeCostEfficiency2", // (10-20)% increased Life Cost Efficiency
            "UniqueMutatedVaalMaximumLifeConvertedToEnergyShield", // (10-15)% of Maximum Life Converted to Energy Shield
            "UniqueMutatedVaalSpellDamageLifeLeech" // 5% of Spell Damage Leeched as Life
        ],
        ["Art/2DItems/Armours/BodyArmours/Uniques/AtzirisSplendour.dds"] = // Atziri's Splendour
        [
            "UniqueMutatedVaalSkillCostEfficiency2", // (10-20)% increased Cost Efficiency
            "UniqueMutatedVaalLocalSoulCoreEffect", // (10-20)% increased effect of Socketed Soul Cores
            "UniqueMutatedVaalAtziriSplendourArmour1", // +(100-200) to Armour
            "UniqueMutatedVaalAtziriSplendourEvasion1", // +(100-200) to Evasion Rating
            "UniqueMutatedVaalAtziriSplendourEnergyShield1", // +(66-100) to maximum Energy Shield
            "UniqueMutatedVaalLocalSoulCoreAlsoGainBenefitsFromBoots", // This item gains bonuses from Socketed Soul Cores as though it was also Boots
            "UniqueMutatedVaalLocalSoulCoreAlsoGainBenefitsFromGloves", // This item gains bonuses from Socketed Soul Cores as though it was also Gloves
            "UniqueMutatedVaalLocalSoulCoreAlsoGainBenefitsFromHelmet" // This item gains bonuses from Socketed Soul Cores as though it was also a Helmet
        ],
        ["Art/2DItems/Armours/Boots/Uniques/AtzirisStep.dds"] = // Atziri's Step
        [
            "UniqueMutatedVaalGlobalDeflectionRatingWhileMoving", // (15-25)% increased Deflection Rating while moving
            "UniqueMutatedVaalLocalEvasionRating", // +(50-150) to Evasion Rating
            "UniqueMutatedVaalGlancingBlows" // Glancing Blows
        ],
        ["Art/2DItems/Armours/BodyArmours/Uniques/BellyOfTheBeast.dds"] = // Belly of the Beast
        [
            "UniqueMutatedVaalLifeFlaskChargePercentGeneration", // (15-30)% increased Life Flask Charges gained
            "UniqueMutatedVaalGlobalFlaskLifeRecovery", // (25-50)% increased Life Recovery from Flasks
            "UniqueMutatedVaalLifeLeechFromThorns", // (5-10)% of Thorns Damage Leeched as Life
            "UniqueMutatedVaalLocalPhysicalDamageReductionRating2" // +(220-320) to Armour
        ],
        ["Art/2DItems/Offhand/Shields/Uniques/BloodBarrier.dds"] = // Bloodbarrier
        [
            "UniqueMutatedVaalIncreasedStunThreshold", // (20-30)% increased Stun Threshold
            "UniqueMutatedVaalDamageTakenGainedAsLife", // (5-10)% of Damage taken Recouped as Life
            "UniqueMutatedVaalMaximumLifeIncreasePercent" // (5-10)% increased maximum Life
        ],
        ["Art/2DItems/Weapons/TwoHandWeapons/WarStaves/Uniques/CollapsingHorizon.dds"] = // Collapsing Horizon
        [
            "UniqueMutatedVaalIncreasedAttackSpeed2", // (20-28)% increased Attack Speed
            "UniqueMutatedVaalBleedMagnitude" // (30-50)% increased Magnitude of Bleeding you inflict
        ],
        ["Art/2DItems/Armours/Helmets/Uniques/ConstrictingCommand.dds"] = // Constricting Command
        [
            "UniqueMutatedVaalAttackDamageWhileSurrounded", // (-40-40)% increased Attack Damage while Surrounded
            "UniqueMutatedVaalLifeRegenerationWhileSurrounded", // Regenerate (0.5-1.5)% of maximum Life per second while Surrounded
            "UniqueMutatedVaalLocalPhysicalDamageReductionRating1", // +(60-75) to Armour
            "UniqueMutatedVaalSurroundedAreaOfEffect1" // (20-60)% increased Surrounded Area of Effect
        ],
        ["Art/2DItems/Armours/Helmets/Uniques/Cornathaum.dds"] = // Cornathaum
        [
            "UniqueMutatedVaalLocalArmourAndEnergyShield", // (100-150)% increased Armour and Energy Shield
            "UniqueMutatedVaalGoldFoundIncrease1", // (5-10)% increased Quantity of Gold Dropped by Slain Enemies
            "UniqueMutatedVaalLightRadiusModifiersApplyToAreaOfEffect" // Increases and Reductions to Light Radius also apply to Area of Effect at (25-50)% of their value
        ],
        ["Art/2DItems/Armours/Helmets/Uniques/CoronaOfTheRedSun.dds"] = // Corona of the Red Sun
        [
            "UniqueMutatedVaalGlobalIncreaseMinionSpellSkillGemLevel", // +(1-2) to Level of all Minion Skills
            "UniqueMutatedVaalPresenceRadius2", // (25-50)% increased Presence Area of Effect
            "UniqueMutatedVaalLocalPhysicalDamageReductionRating" // +(100-150) to Armour
        ],
        ["Art/2DItems/Belts/Uniques/CowardsLegacy.dds"] = // Coward's Legacy
        [
            "UniqueMutatedVaalLifeRegenerationOnLowLife", // Regenerate (2-3)% of maximum Life per second while on Low Life
            "UniqueMutatedVaalBeltIncreasedFlaskChargesGained", // (20-30)% increased Flask Charges gained
            "UniqueMutatedVaalEvasionOnLowLife" // +(100-150) to Evasion Rating while on Low Life
        ],
        ["Art/2DItems/Armours/Gloves/Uniques/DemonStitcher.dds"] = // Demon Stitcher
        [
            "UniqueMutatedVaalSkillCostEfficiency", // (20-30)% increased Cost Efficiency
            "UniqueMutatedVaalMaximumLifeConvertedToEnergyShield", // (10-15)% of Maximum Life Converted to Energy Shield
            "UniqueMutatedVaalSpellLifeCostPercent", // (25-50)% of Spell Mana Cost Converted to Life Cost
            "UniqueMutatedVaalArcaneSurgeEffect" // (20-40)% increased effect of Arcane Surge on you
        ],
        ["Art/2DItems/Armours/BodyArmours/Uniques/DoryanisPrototype.dds"] = // Doryani's Prototype
        [
            "UniqueMutatedVaalLightningResistancePenetration", // Damage Penetrates (10-20)% Lightning Resistance
            "UniqueMutatedVaalLightningResistance", // +(-60-60)% to Lightning Resistance
            "UniqueMutatedVaalElementalPenetrationBelowZero", // Your Hits can Penetrate Elemental Resistances down to a minimum of -50%
            "UniqueMutatedVaalLocalPhysicalDamageReductionRating3" // +(260-400) to Armour
        ],
        ["Art/2DItems/Rings/Uniques/DreamFragments.dds"] = // Dream Fragments
        [
            "UniqueMutatedVaalDamageRemovedFromManaBeforeLife", // 10% of Damage is taken from Mana before Life
            "UniqueMutatedVaalIceCrystalMaximumLife", // (40-60)% increased Ice Crystal Life
            "UniqueMutatedVaalMaximumManaOnKillPercent", // Recover (1-2)% of maximum Mana on Kill
            "UniqueMutatedVaalVolatilityDamageTakenAsColdPercent" // (50-100)% of Volatility Physical Damage Taken as Cold Damage
        ],
        ["Art/2DItems/Quivers/Uniques/Drillneck.dds"] = // Drillneck
        [
            "UniqueMutatedVaalProjectileSpeed", // (16-24)% increased Projectile Speed
            "UniqueMutatedVaalEvasionRatingPercentWhileSprinting", // (100-150)% increased Evasion Rating while Sprinting
            "UniqueMutatedVaalAdditionalArrowPierce" // Arrows Pierce an additional Target
        ],
        ["Art/2DItems/Jewels/Uniques/Vivisection.dds"] = // Flesh Crucible
        [
            "UniqueMutatedVaalRandomKeystoneFromTable",
            "UniqueMutatedVaalVivisectionPriceDamage", // (10-20)% less Damage
            "UniqueMutatedVaalVivisectionPriceDefences", // (10-20)% less Armour, Evasion and Energy Shield
            "UniqueMutatedVaalVivisectionPriceLife", // (10-20)% less maximum Life
            "UniqueMutatedVaalVivisectionPriceMana", // (10-20)% less maximum Mana
            "UniqueMutatedVaalVivisectionPriceMovementSpeed", // (10-20)% less Movement Speed
            "UniqueMutatedVaalVivisectionPriceSpirit" // (10-20)% less Spirit
        ],
        ["Art/2DItems/Armours/Helmets/Uniques/GlimpseOfChaos.dds"] = // Glimpse of Chaos
        [
            "UniqueMutatedVaalLocalEnegyShield", // +(50-150) to maximum Energy Shield
            "UniqueMutatedVaalChaosDamagePercentage", // (1-60)% increased Chaos Damage
            "UniqueMutatedVaalColdDamagePercentage", // (1-60)% increased Cold Damage
            "UniqueMutatedVaalLightningDamagePercentage", // (1-60)% increased Lightning Damage
            "UniqueMutatedVaalFireDamagePercentage", // (1-60)% increased Fire Damage
            "UniqueMutatedVaalChaosResistance" // +(1-60)% to Chaos Resistance
        ],
        ["Art/2DItems/Armours/BodyArmours/Uniques/GreedsEmbrace.dds"] = // Greed's Embrace
        [
            "UniqueMutatedVaalPresenceRadius", // 100% reduced Presence Area of Effect
            "UniqueMutatedVaalAttackDamageWhileSurrounded" // (-40-40)% increased Attack Damage while Surrounded
        ],
        ["Art/2DItems/Armours/Gloves/Uniques/Hateforge.dds"] = // Hateforge
        [
            "UniqueMutatedVaalIncreasedAttackSpeed", // 25% increased Attack Speed
            "UniqueMutatedVaalMaximumRagePerGlorySkillUsed", // +(8-10) maximum Rage if you've used a Skill that Requires Glory in the past 20 seconds
            "UniqueMutatedVaalMaxRageFromRageOnHitChance" // (12-16)% chance that if you would gain Rage on Hit, you instead gain up to your maximum Rage
        ],
        ["Art/2DItems/Armours/Gloves/Uniques/IdleHands.dds"] = // Idle Hands
        [
            "UniqueMutatedVaalManaLeechPermyriad", // Leech (4-6)% of Physical Attack Damage as Mana
            "UniqueMutatedVaalMaximumManaIncreasePercent", // (10-20)% increased maximum Mana
            "UniqueMutatedVaalManaCostEfficiency", // 25% increased Mana Cost Efficiency
            "UniqueMutatedVaalEnergyOnFullMana" // Meta Skills gain 25% increased Energy while on Full Mana
        ],
        ["Art/2DItems/Offhand/Shields/Uniques/MahuxotlsMachination.dds"] = // Mahuxotl's Machination
        [
            "UniqueMutatedVaalEnergyShieldDelay1", // (33-66)% faster start of Energy Shield Recharge
            "UniqueMutatedVaalArmourAppliesToElementalDamage" // +(33-66)% of Armour also applies to Elemental Damage
        ],
        ["Art/2DItems/Amulets/Uniques/LiguriumTalisman.dds"] = // Ligurium Talisman
        [
            "UniqueMutatedVaalLifeCostEfficiency4", // (10-25)% increased Life Cost Efficiency
            "UniqueMutatedVaalMaximumLifeConvertedToEnergyShield3", // (8-12)% of Maximum Life Converted to Energy Shield
            "UniqueMutatedUnaffectedByBleed1", // Unaffected by Bleeding
            "UniqueMutatedVaalSelfSacrificedGainedAsEnergyShield1"
        ],
        ["Art/2DItems/Armours/Helmets/Uniques/MaskOfTheStitchedDemon.dds"] = // Mask of the Stitched Demon
        [
            "UniqueMutatedVaalLocalEnergyShield2", // +(70-100) to maximum Energy Shield
            "UniqueMutatedVaalIncreasedLife1", // +(60-80) to maximum Life
            "UniqueMutatedVaalAllAttributes" // +(17-23) to all Attributes
        ],
        ["Art/2DItems/Armours/Gloves/Uniques/Plaguefinger.dds"] = // Plaguefinger
        [
            "UniqueMutatedVaalGlobalChaosGemLevel", // +1 to Level of all Chaos Skills
            "UniqueMutatedVaalGlobalChanceToBlindOnHit", // (5-10)% Global chance to Blind Enemies on Hit
            "UniqueMutatedVaalPoisonEffect", // (10-16)% increased Magnitude of Poison you inflict
            "UniqueMutatedVaalPoisonEffectOnNonPoisoned" // (30-60)% increased Magnitude of Poison you inflict on targets that are not Poisoned
        ],
        ["Art/2DItems/Armours/Boots/Uniques/Powertread.dds"] = // Powertread
        [
            "UniqueMutatedVaalCriticalStrikeMultiplierIfConsumedPowerChargeRecently", // (-60-60)% increased Critical Damage Bonus if you've consumed a Power Charge Recently
            "UniqueMutatedVaalIncreasedPowerChargeDuration", // (-60-60)% increased Power Charge Duration
            "UniqueMutatedVaalChanceToGainAdditionalPowerCharge" // 10% chance when you gain a Power Charge to gain an additional Power Charge
        ],
        ["Art/2DItems/Armours/BodyArmours/Uniques/QuatlsMolt.dds"] = // Quatl's Molt
        [
            "UniqueMutatedVaalIncreasedChaosDamage", // (60-80)% increased Chaos Damage
            "UniqueMutatedVaalDeflectDamageTakenRecoupedAsLife", // (10-20)% of Damage taken from Deflected Hits Recouped as Life
            "UniqueMutatedVaalPoisonStackCount" // Targets can be affected by +1 of your Poisons at the same time
        ],
        ["Art/2DItems/Weapons/TwoHandWeapons/TwoHandMaces/Uniques/Quecholli.dds"] = // Quecholli
        [
            "UniqueMutatedVaalAreaOfEffectIfKilledRecently", // (10-25)% increased Area of Effect if you've Killed Recently
            "UniqueMutatedVaalAftershockChance", // (5-10)% Surpassing chance for Slam Skills you use yourself to cause an Aftershock
            "UniqueMutatedVaalPercentageStrength", // (5-10)% increased Strength
            "UniqueMutatedVaalLocalPhysicalDamage1" // Adds (40-60) to (70-90) Physical Damage
        ],
        ["Art/2DItems/Offhand/Foci/Uniques/RathpithGlobe.dds"] = // Rathpith Globe
        [
            "UniqueMutatedVaalLifeCostEfficiency", // (8-15)% increased Life Cost Efficiency
            "UniqueMutatedVaalSpellAilmentEffectPerLife", // Non-Channelling Spells have 3% increased Magnitude of Ailments per 100 maximum Life
            "UniqueMutatedVaalSpellCriticalChancePerMana", // Non-Channelling Skills have 3% increased Spell Critical Hit Chance per 100 maximum Mana
            "UniqueMutatedVaalSpellDamagePerMana", // Non-Channelling Skills deal 6% increased Spell Damage per 100 maximum Mana
            "UniqueMutatedVaalDamageOverTimeAndDecayPerLife1", // Lose 4% of maximum Life per second, 7% increased Damage over Time per 100 maximum Life, 3% increased Decay inflicted per 100 maximum Life
            "UniqueMutatedVaalMinionDamageAndCritPerLife1" // Lose 4% of maximum Life per second, Minions deal 7% increased Damage per 100 of your maximum Life, Minions have 2% increased Critical Hit Chance per 100 of your maximum Life
        ],
        ["Art/2DItems/Quivers/Uniques/Rearguard.dds"] = // Rearguard
        [
            "UniqueMutatedVaalLocalEvasionRating", // +(50-150) to Evasion Rating
            "UniqueMutatedVaalSurroundedAreaOfEffect", // (20-30)% increased Surrounded Area of Effect
            "UniqueMutatedVaalIncreasedAttackSpeed", // 25% increased Attack Speed
            "UniqueMutatedVaalGlobalDeflectionRating" // (15-25)% increased Deflection Rating
        ],
        ["Art/2DItems/Armours/BodyArmours/Uniques/RedflareConduit.dds"] = // Redflare Conduit
        [
            "UniqueMutatedVaalLocalIncreasedEvasionAndEnergyShield", // (150-300)% increased Evasion and Energy Shield
            "UniqueMutatedVaalManaGainedOnPowerChargeConsumption", // Recover (2-5)% of maximum Mana when you consume a Power Charge
            "UniqueMutatedVaalGainPowerChargesNotLostRecently", // Gain a Power Charge every Second if you haven't lost Power Charges Recently
            "UniqueMutatedVaalReducedShockEffectOnSelf" // (25-50)% reduced effect of Shock on you
        ],
        ["Art/2DItems/Offhand/Shields/Uniques/RisenPhoenix.dds"] = // Rise of the Phoenix
        [
            "UniqueMutatedVaalBurningEnemiesExplodeChance", // Burning Enemies you kill have a (5-10)% chance to Explode, dealing a / tenth of their maximum Life as Fire Damage
            "UniqueMutatedVaalIgniteChanceIncrease", // 25% increased Flammability Magnitude
            "UniqueMutatedVaalGlobalFireGemLevel", // +1 to Level of all Fire Skills
            "UniqueMutatedVaalLifeRegenerationRatePercentageWhileIgnited" // Regenerate 3% of maximum Life per second while Ignited
        ],
        ["Art/2DItems/Weapons/OneHandWeapons/OneHandSpears/Uniques/SaithasSpear.dds"] = // Saitha's Spear
        [
            "UniqueMutatedVaalFireExposureOnHit", // (30-50)% chance to inflict Exposure on Hit
            "UniqueMutatedVaalIgniteChanceIncrease1", // (15-25)% increased Flammability Magnitude
            "UniqueMutatedVaalLocalPhysicalDamagePercent", // (300-400)% increased Physical Damage
            "UniqueMutatedVaalGlobalFireGemLevel", // +1 to Level of all Fire Skills
            "UniqueMutatedVaalCullingStrikeLocalVsBleeding" // Hits with this Weapon have Culling Strike against Bleeding Enemies
        ],
        ["Art/2DItems/Rings/Uniques/SeedOfCataclysm.dds"] = // Seed of Cataclysm
        [
            "UniqueMutatedVaalCastSpeedIfCriticalStrikeDealtRecently", // (-15-15)% increased Cast Speed if you've dealt a Critical Hit Recently
            "UniqueMutatedVaalVolatilityOnCritChance", // (30-50)% chance to grant Volatility on Critical Hit
            "UniqueMutatedVaalSpellsFire8AdditionalProjectileChance" // (5-10)% chance for Spell Skills to fire 8 additional Projectiles in a circle
        ],
        ["Art/2DItems/Amulets/Uniques/TheSerpentsEgg.dds"] = // Serpent's Egg
        [
            "UniqueMutatedVaalChanceToGainAdditionalRandomCharge", // 50% chance to gain an additional random Charge when you gain a Charge
            "UniqueMutatedVaalChargeDuration", // (-60-60)% increased Endurance, Frenzy and Power Charge Duration
            "UniqueMutatedVaalChargeChanceToNotConsume" // Skills have (10-15)% chance to not remove Charges but still count as consuming them
        ],
        ["Art/2DItems/Offhand/Foci/Uniques/TonesOfFate.dds"] = // Serpent's Lesson
        [
            "UniqueMutatedVaalLocalEnergyShield1", // +(60-100) to maximum Energy Shield
            "UniqueMutatedVaalDamageTakenGoesToLifeManaESPercent" // (5-10)% of Damage Taken Recouped as Life, Mana and Energy Shield
        ],
        ["Art/2DItems/Armours/Gloves/Uniques/ShacklesOfTheWretched.dds"] = // Shackles of the Wretched
        [
            "UniqueMutatedVaalCurseEffectiveness", // (10-20)% increased Curse Magnitudes
            "UniqueMutatedVaalFreezeDuration", // (10-20)% increased Freeze Duration on Enemies
            "UniqueMutatedVaalIgniteEffect1", // (20-40)% increased Ignite Magnitude
            "UniqueMutatedVaalShockEffect", // (20-40)% increased Magnitude of Shock you inflict
            "UniqueMutatedVaalChillEffect", // (20-40)% increased Magnitude of Chill you inflict
            "UniqueMutatedVaalDamagePerCurse" // (10-15)% increased Damage per Curse on you
        ],
        ["Art/2DItems/Armours/Gloves/Uniques/Snakebite.dds"] = // Snakebite
        [
            "UniqueMutatedVaalPoisonDurationIfConsumedFrenzyChargeRecently", // (30-40)% increased Duration of Poisons you inflict when you've consumed a Frenzy Charge Recently
            "UniqueMutatedVaalReducedPoisonDuration", // (40-60)% reduced Poison Duration on you
            "UniqueMutatedVaalRecoverLifeOnKillingPoisonedEnemyPerPoison" // Recover (0.5-1)% of maximum Life per Poison affecting Enemies you Kill
        ],
        ["Art/2DItems/Rings/Uniques/Snakepit.dds"] = // Snakepit
        [
            "UniqueMutatedVaalSpellChanceToFireTwoAdditionalProjectiles", // (5-10)% chance for Spell Skills to fire 2 additional Projectiles
            "UniqueMutatedVaalManaCostEfficiency3", // (-30-30)% increased Mana Cost Efficiency
            "UniqueMutatedVaalEnergyGeneration", // Meta Skills gain (-30-30)% increased Energy
            "UniqueMutatedVaalSpellSkillProjectileSpeed", // (-30-30)% increased Projectile Speed for Spell Skills
            "UniqueMutatedVaalChanceToNotConsumeInfusion" // Skills have (5-10)% chance to not remove Elemental Infusions but still count as consuming them
        ],
        ["Art/2DItems/Armours/BodyArmours/Uniques/SoulMantle.dds"] = // Soul Mantle
        [
            "UniqueMutatedVaalAttackAndCastSpeedOnPlacingTotem", // 25% increased Attack and Cast Speed if you've summoned a Totem Recently
            "UniqueMutatedVaalTotemDamagePerCurseOnSelf", // (10-20)% increased Totem Damage per Curse on you
            "UniqueMutatedVaalTotemDuration", // (-30-30)% increased Totem Duration
            "UniqueMutatedVaalBaseSpirit1", // +(40-50) to Spirit
            "UniqueMutatedVaalLocalEnergyShield3" // +(50-80) to maximum Energy Shield
        ],
        ["Art/2DItems/Belts/Uniques/SoulTether.dds"] = // Soul Tether
        [
            "UniqueMutatedVaalEnergyShieldRecoveryRate", // (10-15)% increased Energy Shield Recovery rate
            "UniqueMutatedVaalLifeDegenerationPercentGracePeriod", // Lose (2.5-5)% of maximum Life per second
            "UniqueMutatedVaalIncreasedLifeLeechRate", // Leech Life (-25-25)% faster
            "UniqueMutatedVaalZealotsOath" // Life Regeneration is applied to Energy Shield instead
        ],
        ["Art/2DItems/Armours/BodyArmours/Uniques/TetzlapokalsDesire.dds"] = // Tetzlapokal's Desire
        [
            "UniqueMutatedVaalEnergyShieldRechargeRatePer4Strength", // 1% increased Energy Shield Recharge Rate per 4 Strength
            "UniqueMutatedVaalMaximumLifeConvertedToEnergyShield2", // (10-15)% of Maximum Life Converted to Energy Shield
            "UniqueMutatedVaalIncreasedLife" // +(70-100) to maximum Life
        ],
        ["Art/2DItems/Jewels/TrialmasterJewel.dds"] = // The Adorned
        [
            "UniqueMutatedVaalPhysicalDamagePercent", // (-30-30)% increased Global Physical Damage
            "UniqueMutatedVaalCorruptedRareJewelModEffect", // (3-29)% increased Effect of Jewel Socket Passive Skills / containing Corrupted Rare Jewels
            "UniqueMutatedVaalFireDamagePercentage1", // (-30-30)% increased Fire Damage
            "UniqueMutatedVaalColdDamagePercentage1", // (-30-30)% increased Cold Damage
            "UniqueMutatedVaalLightningDamagePercentage1", // (-30-30)% increased Lightning Damage
            "UniqueMutatedVaalIncreasedChaosDamage1", // (-30-30)% increased Chaos Damage
            "UniqueMutatedVaalIncreasedArmourForJewel", // (-30-30)% increased Armour
            "UniqueMutatedVaalIncreasedEvasionForJewel", // (-30-30)% increased Evasion Rating
            "UniqueMutatedVaalIncreasedEnergyShieldForJewel", // +(-30-30) to maximum Energy Shield
            "UniqueMutatedVaalMinionDamage" // Minions deal (-30-30)% increased Damage
        ],
        ["Art/2DItems/Armours/BodyArmours/Uniques/TheCovenant.dds"] = // The Covenant
        [
            "UniqueMutatedVaalLifeCostEfficiency1", // (10-25)% increased Life Cost Efficiency
            "UniqueMutatedVaalMaximumLifeIncreasePercent", // (5-10)% increased maximum Life
            "UniqueMutatedVaalLifeRegenerationRatePercentage1" // Regenerate (1-3)% of maximum Life per second
        ],
        ["Art/2DItems/Offhand/Talismans/Uniques/TheSkinThief.dds"] = // The Flesh Poppet
        [
            "UniqueMutatedVaalLocalBaseCriticalStrikeChance", // +(2-4)% to Critical Hit Chance
            "UniqueMutatedVaalLocalPhysicalDamage", // Adds (41-47) to (53-61) Physical Damage
            "UniqueMutatedVaalDamageAsExtraFire" // Gain (25-40)% of Damage as Extra Fire Damage
        ],
        ["Art/2DItems/Armours/Helmets/Uniques/TheVertex.dds"] = // The Vertex
        [
            "UniqueMutatedVaalPercentageAllAttributes", // (5-10)% increased Attributes
            "UniqueMutatedVaalManaCostEfficiency2", // (13-17)% increased Mana Cost Efficiency
            "UniqueMutatedVaalAilmentChance", // (20-30)% increased chance to inflict Ailments
            "UniqueMutatedVaalCurseGemLevel" // +(3-5) to Level of all Curse Skills
        ],
        ["Art/2DItems/Weapons/OneHandWeapons/Daggers/Uniques/TheRiver.dds"] = // Viper's Pledge
        [
            "UniqueMutatedVaalLifeRegenerationRatePercentage3", // Regenerate (1-3)% of maximum Life per second
            "UniqueMutatedVaalProjectileSpeed1", // (24-36)% increased Projectile Speed
            "UniqueMutatedVaalIncreasedLifePercent2", // (6-12)% increased maximum Life
            "UniqueMutatedVaalBleedMagnitude", // (30-50)% increased Magnitude of Bleeding you inflict
            "UniqueMutatedVaalIncreasedLife2", // +(70-100) to maximum Life
            "UniqueMutatedVaalLifeCostEfficiency3", // (12-24)% increased Life Cost Efficiency
            "UniqueMutatedVaalIncreasedAttackSpeed2", // (20-28)% increased Attack Speed
            "UniqueMutatedVaalLocalPhysicalDamage2", // Adds (29-47) to (59-79) Physical Damage
            "UniqueMutatedVaalGainSoulEaterStackOnHit1" // Eat a Soul when you Hit a Unique Enemy, no more than once every 0.5 seconds
        ],
        ["Art/2DItems/Offhand/Talismans/Uniques/VaalWolfTalisman.dds"] = // Zalatl's Ire
        [
            "UniqueMutatedVaalLightningFreezes", // Lightning Damage from Hits Contributes to Freeze Buildup instead of Shock Chance
            "UniqueMutatedVaalPerfectTimingWindow", // Skills have a (1-100)% longer Perfect Timing window
            "UniqueMutatedVaalDamageAsExtraLightningAgainstFrozenEnemies", // Gain (1-100)% of Damage as Extra Lightning Damage against Frozen targets
            "UniqueMutatedVaalDamageAsExtraLightning", // Gain (1-50)% of Damage as Extra Lightning Damage
            "UniqueMutatedVaalLightningExposureOnHit" // Inflict Exposure on Hit
        ],
        ["Art/2DItems/Belts/Uniques/ZerphisGenesis.dds"] = // Zerphi's Genesis
        [
            "UniqueMutatedVaalBeltIncreasedCharmChargesGained", // (10-30)% increased Charm Charges gained
            "UniqueMutatedVaalBeltFlaskLifeRecovery", // (10-30)% increased Life Recovery from Flasks
            "UniqueMutatedVaalCharmChargeGeneration", // Charms gain 0.5 charges per Second
            "UniqueMutatedVaalRemoveBleedOnLifeFlaskUse" // Remove Bleeding on you when you use a Life Flask
        ],
        ["Art/2DItems/Armours/BodyArmours/Uniques/ZerphisSerape.dds"] = // Zerphi's Serape
        [
            "UniqueMutatedVaalPresenceRadius1", // (15-30)% increased Presence Area of Effect
            "UniqueMutatedVaalLocalEnergyShield", // +(90-120) to maximum Energy Shield
            "UniqueMutatedVaalGainSoulEaterStackOnHit", // Eat a Soul when you Hit a Unique Enemy, no more than once every 0.5 seconds
            "UniqueMutatedVaalSkillCostEfficiency1" // (-30-30)% increased Cost Efficiency
        ],
    };

    /// <summary>For modifiers whose text HUD doesn't have, or that has no words. The range is from poe2db.tw.</summary>
    public static readonly IReadOnlyDictionary<string, string> Texts = new Dictionary<string, string>
    {
        ["UniqueMutatedVaalRandomKeystoneFromTable"] = "A random Keystone Passive Skill",
        ["UniqueMutatedVaalSelfSacrificedGainedAsEnergyShield1"] = "Self Sacrifice Recovers (300-400)% of sacrificed Life as Energy Shield"
    };
}

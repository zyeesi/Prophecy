# Prophecy

Shows what a currency item can do to the item you hover, and how likely it is.

![Two omens and a Perfect Exalted Orb on a ring](Samples/Sample_Omens.png)

## Using it

Pick up a currency item for use (right click) and hover an item.

- **Mouse wheel**: select a modifier. Past either end of the list it goes on to the modifiers that may be removed, and back.
- **Ctrl + mouse wheel**: pick what you want. Your picks and their odds add up in the panel beside the list.
  - On a modifier that can be added, it picks a tier. Better tiers count too.
  - On a modifier that may be removed, it marks the ones you are fine with losing.  
  - With a Divine Orb, it picks a value.

## Reading the odds

![Vaal Cultivation Orb on a Coward's Legacy](Samples/Sample_VaalCultivation.png)

In this example, two modifiers are marked for removal (Strength and Despair) and one new modifier is picked (Evasion Rating).

The lines at the bottom are the chances for **one use** of the currency:

| Line | What it means | Here |
|---|---|---|
| Removes a marked one | At least one marked modifier is removed. If two are removed, the other can be one you didn't mark. | 38.7% |
| - and adds a picked one | The same, and you also get at least one of your picks. | 16.9% |
| Removes only marked ones | Nothing is removed that you didn't mark. | 28.0% |
| - and adds a picked one | The same, and you also get at least one of your picks. | 9.78% |

- If you mark or pick several modifiers, any one of them counts.
- The "only marked ones" lines are there for currency that can remove two modifiers.
- Without marks, you see **Matches >= 1**, **Matches >= 2** and so on: the chance to get at least that many of your picks.
- With a Divine Orb, **Total** is the chance that every value you picked is reached at once.

Once something is marked, the list shows the odds for **when a marked modifier is removed**. That is why Evasion Rating shows 43.7% here, but only 16.9% in the lines at the bottom, which include the chance of the removal itself.

Greyed out modifiers and tiers can't be added right now.

## Features

### Supported currency

| Currency | What you see |
|---|---|
| Orb of Transmutation, Orb of Augmentation, Regal Orb, Exalted Orb | Every modifier it can add, with the odds of each tier |
| Chaos Orb | The same, and which modifier it may remove |
| Essences | The modifier it adds, and what it may remove |
| Verisium alloys | The same as for essences |
| Orb of Annulment | The odds of each modifier being removed |
| Fracturing Orb | The odds of each modifier being fractured |
| Divine Orb | The odds of getting the value you want, for one or more modifiers, high or low |
| Vaal Orb | The possible outcomes and corruption enchantments |
| Architect's Orb | The odds of each enchantment it can add to a corrupted item |
| Vaal Cultivation Orb | Which modifiers of a corrupted Vaal Unique may go, and the Vaal Unique Modifiers that can replace them |
| Abyssal bones | The odds of a prefix or suffix, and what may be removed |

### Supported omens

Active omens in your inventory are included in the odds. A panel lists them and says what they do together.

| Used with | Omens |
|---|---|
| Exalted Orb | Sinistral, Dextral, Greater and Catalysing Exaltation |
| Chaos Orb | Sinistral and Dextral Erasure, Whittling |
| Orb of Annulment | Sinistral and Dextral Annulment, Light |
| Perfect and Corrupted essences, alloys | Sinistral and Dextral Crystallisation |
| Abyssal bones | Sinistral and Dextral Necromancy |
| Divine Orb | The Blessed |

### Supported runes

When one of these is socketed in the item, the modifiers it allows are included in the odds. They are listed below the regular ones, as "Decay Prefix" and "Decay Suffix" for example.

| Rune | Socketed in | Modifiers |
|---|---|---|
| Katla's Gloom | Gloves | Decay |
| Kolr's Hunt | Gloves | Marksman |
| Uhtred's Sidereus | Boots | Chronomancy |
| Vorana's Carnage | Helmet | Berserking |
| Medved's Tending | Body Armour | Soul |
| Thrud's Might | Weapon | Destruction |

These raise what an item can have:

| Rune | Socketed in | Effect |
|---|---|---|
| Serle's Triumph | Any equipment | One more suffix |
| Astrid's Creativity | Any equipment | One more crafted modifier |

### Examples

**Divine Orb**

![Divine Orb on a ring](Samples/Sample_Divine.png)

**Vaal Orb**

![Vaal Orb on Headhunter](Samples/Sample_Vaal.png)  

**Architect's Orb**
![Architect's Orb on Headhunter](Samples/Sample_DoubleCorrupt.png)  

**Perfect Chaos Orb**

![Perfect Chaos Orb on a ring](Samples/Sample_PerfectChaos.png)

**Perfect Exalted Orb**

![Perfect Exalted Orb on the same ring](Samples/Sample_PerfectExalted.png)

**Orb of Annulment**

![Orb of Annulment on the same ring](Samples/Sample_Annul.png)

**Greater Orb of Augmentation**

![Greater Orb of Augmentation on a spear](Samples/Sample_GreaterAug.png)

## Picks Memory

| Rarity | Remembered by |
|---|---|
| Normal | Base type, item level |
| Magic | Base type, item level |
| Rare | Name, base type, item level |
| Unique | Name, base type |

## Settings

| Setting | What it does | Default |
|---|---|---|
| Only in peaceful areas | The plugin only works in hideouts, towns and other areas without monsters | On |
| Items to remember | How many items keep their picks | 10 |
| Currency | Shows or hides the panels for each kind of currency | All on |
| Hold Shift to use currency | A left click with currency on an item is blocked unless you hold Shift, so you can't use it by accident | Off |
| - for each kind of currency | Which currency is blocked. The rest can be used without Shift | All on |
| Show active omens | Shows the panel with your active omens. The odds include them either way | On |
| Text size, fewest rows, background | How the panels look | |
| Weights | Downloads the current affix weights. Do this after a patch | |

## Game data

Read from the game while you play:

- Item: base, level, rarity, quality, and whether it is corrupted or Twice Corrupted
- Item modifiers: tier, level, group, range, text, and whether they are fractured, crafted or desecrated
- Essences and alloys: what they add to which items
- Minimum modifier level and maximum item level of currency
- Desecrating currency: which items it works on
- Active omens
- Socketed runes, and which modifiers they allow
- Corruption enchantments
- Vaal Uniques: which modifiers can be replaced

## External data

The affix weights are downloaded the first time the plugin runs. After that, only when you press the button in the settings.

- Affix weights: [Craft of Exile](https://www.craftofexile.com)
- How much quality affects the weights: [Craft of Exile](https://www.craftofexile.com)
- Which Vaal Unique Modifiers each Vaal Unique can get: [PoE2DB](https://poe2db.tw/us/Vaal_Cultivation_Orb)

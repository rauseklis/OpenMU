// <copyright file="BattleSets.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.BattleSet;

using MUnique.OpenMU.AttributeSystem;
using MUnique.OpenMU.DataModel;
using MUnique.OpenMU.DataModel.Configuration.Items;
using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.Persistence;

/// <summary>
/// The Battle armor sets: seven sets which are bound to their character and share the same full set options.
/// A piece is identified by its item group (7 to 11) and one of the numbers below; all pieces of a set share the number.
/// </summary>
public static class BattleSets
{
    /// <summary>Item number of the Battle Dragon set (Dark Knight).</summary>
    public const short DragonNumber = 90;

    /// <summary>Item number of the Battle Legendary set (Dark Wizard).</summary>
    public const short LegendaryNumber = 91;

    /// <summary>Item number of the Battle Guardian set (Elf).</summary>
    public const short GuardianNumber = 92;

    /// <summary>Item number of the Battle Red Wing set (Summoner).</summary>
    public const short RedWingNumber = 93;

    /// <summary>Item number of the Battle Light Plate set (Dark Lord).</summary>
    public const short LightPlateNumber = 94;

    /// <summary>Item number of the Battle Sacred set (Rage Fighter, no gloves).</summary>
    public const short SacredNumber = 95;

    /// <summary>Item number of the Battle Storm Crow set (Magic Gladiator, no helm).</summary>
    public const short StormCrowNumber = 96;

    /// <summary>The level of every piece. It never changes, because no jewel can be used on a battle piece.</summary>
    public const byte ItemLevel = 0;

    /// <summary>The chance to remove one buff of a player when hitting them.</summary>
    public const float StripBuffChance = 0.10f;

    /// <summary>The share of damage from players which is taken from mana instead.</summary>
    public const float DamageFromManaRate = 0.10f;

    /// <summary>The damage reduction of the adaptive armor.</summary>
    public const float AdaptiveArmorReduction = 0.15f;

    /// <summary>The reduction of critical and excellent damage from players.</summary>
    public const float PvpCriticalReduction = 0.20f;

    /// <summary>The multiplier of the maximum shield (SD) and ability (AG).</summary>
    public const float ShieldAndAbilityMultiplier = 1.15f;

    /// <summary>The factor by which battle pieces wear out, compared to other armor.</summary>
    public const double WearFactor = 0.5;

    private const byte FirstArmorGroup = 7;

    private const byte LastArmorGroup = 11;

    /// <summary>Determines whether the definition is a battle piece.</summary>
    /// <param name="definition">The item definition.</param>
    /// <returns><c>true</c>, if it's a battle piece.</returns>
    public static bool IsBattlePiece(ItemDefinition? definition)
        => definition is { Group: >= FirstArmorGroup and <= LastArmorGroup, Number: >= DragonNumber and <= StormCrowNumber };

    /// <summary>Gets the number of pieces which a complete set consists of.</summary>
    /// <param name="number">The item number of the set.</param>
    /// <returns>The piece count.</returns>
    public static int PieceCount(short number) => number is SacredNumber or StormCrowNumber ? 4 : 5;

    /// <summary>Determines whether the character may wear the item: battle pieces can only be worn by their owner.</summary>
    /// <param name="item">The item.</param>
    /// <param name="character">The character.</param>
    /// <returns><c>true</c>, if the item is not bound to another character.</returns>
    public static bool CanBeWornBy(Item item, Character character)
        => !IsBattlePiece(item.Definition) || item.BoundCharacterId is not { } owner || owner == character.GetId();

    /// <summary>Binds an unbound battle piece to the character. Other items are not changed.</summary>
    /// <param name="item">The item.</param>
    /// <param name="character">The character.</param>
    public static void Bind(Item item, Character character)
    {
        if (IsBattlePiece(item.Definition) && item.BoundCharacterId is null)
        {
            item.BoundCharacterId = character.GetId();
        }
    }

    /// <summary>Determines whether all pieces of one battle set are equipped and usable.</summary>
    /// <param name="equippedItems">The equipped items.</param>
    /// <returns><c>true</c>, if a battle set is complete.</returns>
    public static bool IsCompleteSet(IEnumerable<Item> equippedItems)
    {
        return equippedItems
            .Where(item => IsBattlePiece(item.Definition)
                && item.Durability > 0
                && item.ItemSlot >= InventoryConstants.HelmSlot
                && item.ItemSlot <= InventoryConstants.BootsSlot)
            .GroupBy(item => item.Definition!.Number)
            .Any(set => set.Select(item => item.Definition!.Group).Distinct().Count() >= PieceCount(set.Key));
    }

    /// <summary>Creates the power-ups of the full set options.</summary>
    /// <param name="equippedItems">The equipped items.</param>
    /// <param name="attributeHolder">The attribute holder.</param>
    /// <returns>The power-ups; empty, when no set is complete.</returns>
    public static IEnumerable<PowerUpWrapper> GetPowerUps(IEnumerable<Item> equippedItems, AttributeSystem attributeHolder)
    {
        if (!IsCompleteSet(equippedItems))
        {
            yield break;
        }

        yield return Raw(StripBuffChance, Stats.BattleStripBuffChance);
        yield return Raw(DamageFromManaRate, Stats.BattleDamageFromManaRate);
        yield return Raw(AdaptiveArmorReduction, Stats.BattleAdaptiveArmorReduction);
        yield return Raw(PvpCriticalReduction, Stats.BattlePvpCriticalReduction);
        yield return Multiplier(ShieldAndAbilityMultiplier, Stats.MaximumShield);
        yield return Multiplier(ShieldAndAbilityMultiplier, Stats.MaximumAbility);

        PowerUpWrapper Raw(float value, AttributeDefinition target)
            => new(new SimpleElement(value, AggregateType.AddRaw), target, attributeHolder);

        PowerUpWrapper Multiplier(float value, AttributeDefinition target)
            => new(new SimpleElement(value, AggregateType.Multiplicate), target, attributeHolder);
    }
}

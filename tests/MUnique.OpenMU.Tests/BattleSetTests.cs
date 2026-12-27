// <copyright file="BattleSetTests.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using Moq;
using MUnique.OpenMU.AttributeSystem;
using MUnique.OpenMU.DataModel;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Configuration.Items;
using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.GameLogic.BattleSet;
using MUnique.OpenMU.GameLogic.PlayerActions.Items;

/// <summary>
/// Tests for the Battle armor sets: completeness, binding, the full set options and the move restrictions.
/// </summary>
[TestFixture]
public class BattleSetTests
{
    private static readonly DateTime Start = new(2026, 12, 25, 12, 0, 0, DateTimeKind.Utc);

    /// <summary>A five piece set needs all five pieces, the four piece sets need four.</summary>
    [Test]
    public void CompleteSet()
    {
        var dragon = Pieces(BattleSets.DragonNumber, 7, 8, 9, 10, 11);
        Assert.That(BattleSets.IsCompleteSet(dragon), Is.True);
        Assert.That(BattleSets.IsCompleteSet(dragon.Take(4)), Is.False);
        Assert.That(BattleSets.IsCompleteSet(Pieces(BattleSets.StormCrowNumber, 8, 9, 10, 11)), Is.True);
        Assert.That(BattleSets.IsCompleteSet(Pieces(BattleSets.SacredNumber, 7, 8, 9, 11)), Is.True);

        dragon[0].Durability = 0;
        Assert.That(BattleSets.IsCompleteSet(dragon), Is.False, "a broken piece");
    }

    /// <summary>Only the owner can wear a bound piece.</summary>
    [Test]
    public void Binding()
    {
        var owner = Character(Guid.NewGuid());
        var other = Character(Guid.NewGuid());
        var item = Piece(BattleSets.DragonNumber, 8);

        Assert.That(BattleSets.CanBeWornBy(item, other), Is.True, "unbound");
        BattleSets.Bind(item, owner);
        BattleSets.Bind(item, other);

        Assert.That(BattleSets.CanBeWornBy(item, owner), Is.True);
        Assert.That(BattleSets.CanBeWornBy(item, other), Is.False);
    }

    /// <summary>A bound piece can't be put into the trade window.</summary>
    [Test]
    public async ValueTask CannotBeMovedIntoTradeAsync()
    {
        var player = await PlayerTestHelper.CreatePlayerAsync().ConfigureAwait(false);
        var item = Piece(BattleSets.DragonNumber, 8);
        await player.Inventory!.AddItemAsync(20, item).ConfigureAwait(false);
        await player.PlayerState.TryAdvanceToAsync(PlayerState.TradeRequested).ConfigureAwait(false);
        Assert.That(await player.PlayerState.TryAdvanceToAsync(PlayerState.TradeOpened).ConfigureAwait(false), Is.True);

        await new MoveItemAction().MoveItemAsync(player, 20, Storages.Inventory, 0, Storages.Trade).ConfigureAwait(false);

        Assert.That(player.Inventory.GetItem(20), Is.SameAs(item));
        Assert.That(player.TemporaryStorage!.Items, Is.Empty);
    }

    /// <summary>A complete worn set raises maximum SD and AG by 15% and grants the options.</summary>
    [Test]
    public async ValueTask FullSetOptionsApplyToTheWearerAsync()
    {
        var player = await PlayerTestHelper.CreatePlayerAsync().ConfigureAwait(false);
        var shield = player.Attributes![Stats.MaximumShield];
        var ability = player.Attributes[Stats.MaximumAbility];
        byte slot = InventoryConstants.HelmSlot;
        foreach (var item in Pieces(BattleSets.DragonNumber, 7, 8, 9, 10, 11))
        {
            await player.Inventory!.AddItemAsync(slot++, item).ConfigureAwait(false);
        }

        Assert.That(player.Attributes[Stats.MaximumShield], Is.EqualTo(shield * 1.15f).Within(1));
        Assert.That(player.Attributes[Stats.MaximumAbility], Is.EqualTo(ability * 1.15f).Within(1));
        Assert.That(player.Attributes[Stats.BattleStripBuffChance], Is.EqualTo(0.10f));
        Assert.That(player.Attributes[Stats.BattlePvpCriticalReduction], Is.EqualTo(0.20f));
    }

    /// <summary>Critical hits are reduced by 20%, and 10% of the damage goes to mana.</summary>
    [Test]
    public void CriticalReductionAndDamageFromMana()
    {
        var defender = Defender(mana: 1000);
        var state = new BattleSetCombatState();

        var (damage, mana) = state.ApplyToHit(defender, 1000, DamageAttributes.Excellent, false, 0, Start);

        Assert.That(damage, Is.EqualTo(720));
        Assert.That(mana, Is.EqualTo(80));
    }

    /// <summary>Without mana, the whole damage stays.</summary>
    [Test]
    public void NoManaNoAbsorption()
    {
        var (damage, mana) = new BattleSetCombatState().ApplyToHit(Defender(mana: 0), 1000, DamageAttributes.Undefined, false, 0, Start);

        Assert.That(damage, Is.EqualTo(1000));
        Assert.That(mana, Is.Zero);
    }

    /// <summary>After three hits of one kind, this kind does 15% less for three seconds.</summary>
    [Test]
    public void AdaptiveArmor()
    {
        var defender = Defender(mana: 0);
        var state = new BattleSetCombatState();
        int Hit(bool isMagic, double second) => state.ApplyToHit(defender, 100, DamageAttributes.Undefined, isMagic, 0, Start.AddSeconds(second)).Damage;

        Assert.That(new[] { Hit(false, 0), Hit(false, 0.1), Hit(false, 0.2) }, Is.All.EqualTo(100));
        Assert.That(Hit(false, 1), Is.EqualTo(85));
        Assert.That(Hit(true, 1), Is.EqualTo(100), "the other kind");
        Assert.That(Hit(false, 3.3), Is.EqualTo(100), "expired");
    }

    /// <summary>Skill buffs can be stripped, potions and seals can't.</summary>
    [Test]
    public void StrippableBuffs()
    {
        Assert.That(new short[] { 1, 2, 4, 8, 82 }.All(BuffStripping.IsStrippable), Is.True);
        Assert.That(new short[] { 10, 11, 29, 30, 55, 61 }.Any(BuffStripping.IsStrippable), Is.False);
    }

    /// <summary>A real hit of a player on a player with the set: 10% of it is paid with mana.</summary>
    [Test]
    public async ValueTask HitOnAWearerDrainsManaAsync()
    {
        var (attacker, plain) = await DuelistsAsync().ConfigureAwait(false);
        var (other, wearer) = await DuelistsAsync().ConfigureAwait(false);
        await WearDragonAsync(wearer).ConfigureAwait(false);

        var normal = await HitAsync(attacker, plain).ConfigureAwait(false);
        var reduced = await HitAsync(other, wearer).ConfigureAwait(false);

        // The split into shield and health damage may cut off one point.
        Assert.That(normal.Damage, Is.EqualTo(1000).Within(1));
        Assert.That(normal.Mana, Is.Zero);
        Assert.That(reduced.Damage, Is.EqualTo(900).Within(1));
        Assert.That(reduced.Mana, Is.EqualTo(100));
    }

    /// <summary>A real critical hit on a wearer does 20% less, before the mana share.</summary>
    [Test]
    public async ValueTask CriticalHitOnAWearerIsReducedAsync()
    {
        var (attacker, wearer) = await DuelistsAsync().ConfigureAwait(false);
        attacker.Attributes!.AddElement(new SimpleElement(1, AggregateType.AddRaw), Stats.CriticalDamageChance);
        await WearDragonAsync(wearer).ConfigureAwait(false);

        var (damage, mana) = await HitAsync(attacker, wearer).ConfigureAwait(false);

        // 1000 damage: 800 after the critical reduction, of which 80 go to mana.
        Assert.That(damage, Is.EqualTo(720).Within(1));
        Assert.That(mana, Is.EqualTo(80));
    }

    /// <summary>The fourth real hit of one kind does 15% less.</summary>
    [Test]
    public async ValueTask FourthHitOnAWearerIsReducedAsync()
    {
        var (attacker, wearer) = await DuelistsAsync().ConfigureAwait(false);
        await WearDragonAsync(wearer).ConfigureAwait(false);

        var hits = new List<int>();
        for (var i = 0; i < 4; i++)
        {
            hits.Add((await HitAsync(attacker, wearer).ConfigureAwait(false)).Damage);
        }

        Assert.That(hits, Is.EqualTo(new[] { 900, 900, 900, 765 }).Within(1));
    }

    /// <summary>Hits of a wearer remove a skill buff sooner or later, but never a potion effect.</summary>
    [Test]
    public async ValueTask HitsOfAWearerRemoveASkillBuffAsync()
    {
        var (wearer, target) = await DuelistsAsync().ConfigureAwait(false);
        await WearDragonAsync(wearer).ConfigureAwait(false);
        var soulBarrier = new MagicEffect(TimeSpan.FromMinutes(10), new MagicEffectDefinition { Number = 4 });
        var potion = new MagicEffect(TimeSpan.FromMinutes(10), new MagicEffectDefinition { Number = 10 });
        await target.MagicEffectList.AddEffectAsync(soulBarrier).ConfigureAwait(false);
        await target.MagicEffectList.AddEffectAsync(potion).ConfigureAwait(false);

        var hits = 0;
        while (IsActive(target, 4) && hits < 500)
        {
            await HitAsync(wearer, target).ConfigureAwait(false);
            hits++;
        }

        Assert.That(IsActive(target, 4), Is.False, "the skill buff");
        Assert.That(IsActive(target, 10), Is.True, "the potion effect");
    }

    /// <summary>Taking one piece off removes all options.</summary>
    [Test]
    public async ValueTask TakingAPieceOffRemovesTheOptionsAsync()
    {
        var player = await PlayerTestHelper.CreatePlayerAsync().ConfigureAwait(false);
        var shield = player.Attributes![Stats.MaximumShield];
        await WearDragonAsync(player).ConfigureAwait(false);

        await player.Inventory!.RemoveItemAsync(player.Inventory.GetItem(InventoryConstants.HelmSlot)!).ConfigureAwait(false);

        Assert.That(player.Attributes[Stats.BattleStripBuffChance], Is.Zero);
        Assert.That(player.Attributes[Stats.BattlePvpCriticalReduction], Is.Zero);
        Assert.That(player.Attributes[Stats.MaximumShield], Is.EqualTo(shield).Within(1));
    }

    private static bool IsActive(Player player, short effectNumber)
        => player.MagicEffectList.GetActiveEffectsSnapshot().Any(effect => effect.Id == effectNumber);

    private static async ValueTask<(Player Attacker, Player Defender)> DuelistsAsync()
    {
        var attacker = await PlayerTestHelper.CreatePlayerAsync().ConfigureAwait(false);
        var defender = await PlayerTestHelper.CreatePlayerAsync(attacker.GameContext).ConfigureAwait(false);
        attacker.Attributes!.AddElement(new SimpleElement(1000, AggregateType.AddRaw), Stats.MinimumPhysBaseDmg);
        attacker.Attributes.AddElement(new SimpleElement(1000, AggregateType.AddRaw), Stats.MaximumPhysBaseDmg);
        attacker.Attributes.AddElement(new SimpleElement(1000000, AggregateType.AddRaw), Stats.AttackRatePvp);
        defender.Attributes!.AddElement(new SimpleElement(10000000, AggregateType.AddRaw), Stats.MaximumHealth);
        defender.Attributes.AddElement(new SimpleElement(100000, AggregateType.AddRaw), Stats.MaximumMana);
        return (attacker, defender);
    }

    private static async ValueTask<(int Damage, int Mana)> HitAsync(Player attacker, Player defender)
    {
        defender.Attributes![Stats.CurrentHealth] = defender.Attributes[Stats.MaximumHealth];
        defender.Attributes[Stats.CurrentMana] = 100000;
        var hit = await defender.AttackByAsync(attacker, null, false).ConfigureAwait(false);
        Assert.That(hit, Is.Not.Null, "the hit was not allowed");
        return ((int)(hit!.Value.HealthDamage + hit.Value.ShieldDamage), (int)hit.Value.ManaToll);
    }

    private static async ValueTask WearDragonAsync(Player player)
    {
        byte slot = InventoryConstants.HelmSlot;
        foreach (var item in Pieces(BattleSets.DragonNumber, 7, 8, 9, 10, 11))
        {
            await player.Inventory!.AddItemAsync(slot++, item).ConfigureAwait(false);
        }
    }

    private static AttributeSystem Defender(float mana)
    {
        var attributes = new AttributeSystem([], [], []);
        attributes.AddElement(new SimpleElement(mana, AggregateType.AddRaw), Stats.CurrentMana);
        attributes.AddElement(new SimpleElement(BattleSets.PvpCriticalReduction, AggregateType.AddRaw), Stats.BattlePvpCriticalReduction);
        attributes.AddElement(new SimpleElement(BattleSets.AdaptiveArmorReduction, AggregateType.AddRaw), Stats.BattleAdaptiveArmorReduction);
        attributes.AddElement(new SimpleElement(BattleSets.DamageFromManaRate, AggregateType.AddRaw), Stats.BattleDamageFromManaRate);
        return attributes;
    }

    private static Character Character(Guid id)
    {
        var character = new Mock<Character>();
        character.As<MUnique.OpenMU.Persistence.IIdentifiable>().SetupGet(c => c.Id).Returns(id);
        return character.Object;
    }

    private static List<Item> Pieces(short number, params byte[] groups) => groups.Select(group => Piece(number, group)).ToList();

    private static Item Piece(short number, byte group)
    {
        var definition = new Mock<ItemDefinition>();
        definition.SetupAllProperties();
        definition.Setup(d => d.BasePowerUpAttributes).Returns(new List<ItemBasePowerUpDefinition>());
        definition.Setup(d => d.PossibleItemSetGroups).Returns(new List<ItemSetGroup>());
        definition.Setup(d => d.Requirements).Returns(new List<AttributeRequirement>());
        definition.Object.Group = group;
        definition.Object.Number = number;
        definition.Object.Width = 2;
        definition.Object.Height = 2;
        definition.Object.IsTradable = false;

        var item = new Mock<Item>();
        item.SetupAllProperties();
        item.Setup(i => i.ItemOptions).Returns(new List<ItemOptionLink>());
        item.Setup(i => i.ItemSetGroups).Returns(new List<ItemOfItemSet>());
        item.Object.Definition = definition.Object;
        item.Object.Durability = 255;
        item.Object.ItemSlot = (byte)(group - 7 + InventoryConstants.HelmSlot);
        return item.Object;
    }
}

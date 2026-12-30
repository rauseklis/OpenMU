// <copyright file="PetAndSealBalanceUpdatePlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Runtime.InteropServices;
using MUnique.OpenMU.AttributeSystem;
using MUnique.OpenMU.DataModel.Attributes;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Configuration.Items;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.GameLogic.Premium;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Balances pets, mounts and the experience of the seals. It applies to both servers.
/// All numbers are in the constants below.
/// </summary>
[PlugIn]
[Guid("5B8E1F27-94C3-4A6D-8E0B-2C7D1A9F4E36")]
public sealed class PetAndSealBalanceUpdatePlugIn : UpdatePlugInBase
{
    // Damage multipliers of the pets. Before: Imp 1.3, Demon 1.4, Pet Skeleton 1.2.
    internal const float ImpDamage = 1.15f;
    internal const float DemonDamage = 1.2f;
    internal const float SkeletonDamage = 1.1f;

    // Attack speed. Before: Demon 10, Pet Skeleton 10.
    internal const float DemonAttackSpeed = 5f;
    internal const float SkeletonAttackSpeed = 5f;

    // Received damage multipliers. Before: Guardian Angel 0.8, Spirit of Guardian 0.7.
    internal const float GuardianAngelDamageReceived = 0.9f;
    internal const float SpiritOfGuardianDamageReceived = 0.85f;

    // Mounts. Before: Dinorant 1.15 / 0.9, Fenrir black 1.1, Fenrir blue 0.9.
    internal const float DinorantDamage = 1.1f;
    internal const float DinorantDamageReceived = 0.95f;
    internal const float FenrirBlackDamage = 1.1f;
    internal const float FenrirBlueDamageReceived = 0.9f;

    // Pet Unicorn money rate. Before: 1.5 (Zen +50 %). 1.3 is Zen +30 %.
    internal const float UnicornMoneyRate = 1.3f;

    // Panda Transformation Ring money rate. Before: 1.5 (Zen +50 %). 1.2 is Zen +20 %.
    internal const float PandaRingMoneyRate = 1.2f;

    // Experience bonus of the pets. Before: Panda 0.5, Pet Skeleton 0.3, plus 0.3 with the Skeleton ring.
    internal const float PandaExperience = 0.2f;
    internal const float SkeletonExperience = 0.1f;
    internal const float SkeletonRingExperience = 0.1f;

    // Experience multipliers and drop bonus of the seals. Before: 1.5 / 2 / 0.5.
    internal const float AscensionExperience = 1.2f;
    internal const float WealthExperience = 1.3f;
    internal const float SealDropBonus = 0.25f;

    // Scroll buffs. Before: Quickness +15 attack speed, Health +200 HP, Mana +300 MP.
    internal const int ScrollQuicknessAttackSpeed = 20;
    internal const int ScrollHealthMaxHp = 300;
    internal const int ScrollManaMaxMp = 500;

    // Elixir stat bonus (10 days). Before: +50 to the stat.
    internal const int ElixirStatBonus = 100;

    private const byte PetGroup = 13;

    /// <inheritdoc />
    public override string Name => "Pet, mount and seal balance";

    /// <inheritdoc />
    public override string Description => "Lowers the bonuses of the pets, the mounts and the experience seals, and adjusts the scroll and elixir buffs.";

    /// <inheritdoc />
    public override UpdateVersion Version => UpdateVersion.PetAndSealBalance;

    /// <inheritdoc />
    public override string DataInitializationKey => VersionSeasonSix.DataInitialization.Id;

    /// <inheritdoc />
    public override bool IsMandatory => true;

    /// <inheritdoc />
    public override DateTime CreatedAt => new(2026, 12, 30, 12, 0, 0, DateTimeKind.Utc);

    /// <inheritdoc />
    protected override ValueTask ApplyAsync(IContext context, GameConfiguration gameConfiguration)
    {
        SetBase(gameConfiguration, 1, Stats.AttackDamageIncrease, ImpDamage);
        foreach (var damage in BaseDamageStats())
        {
            SetBase(gameConfiguration, 64, damage, DemonDamage);
            SetBase(gameConfiguration, 123, damage, SkeletonDamage);
        }

        SetBase(gameConfiguration, 64, Stats.AttackSpeedAny, DemonAttackSpeed);
        SetBase(gameConfiguration, 123, Stats.AttackSpeedAny, SkeletonAttackSpeed);
        SetBase(gameConfiguration, 0, Stats.DamageReceiveDecrement, GuardianAngelDamageReceived);
        SetBase(gameConfiguration, 65, Stats.DamageReceiveDecrement, SpiritOfGuardianDamageReceived);
        SetBase(gameConfiguration, 3, Stats.AttackDamageIncrease, DinorantDamage);
        SetBase(gameConfiguration, 3, Stats.DamageReceiveDecrement, DinorantDamageReceived);
        SetOption(gameConfiguration, 37, Stats.AttackDamageIncrease, FenrirBlackDamage);
        SetOption(gameConfiguration, 37, Stats.DamageReceiveDecrement, FenrirBlueDamageReceived);
        SetBase(gameConfiguration, 106, Stats.MoneyAmountRate, UnicornMoneyRate);
        SetBase(gameConfiguration, 76, Stats.MoneyAmountRate, PandaRingMoneyRate);
        SetBase(gameConfiguration, 80, Stats.BonusExperienceRate, PandaExperience);
        SetBase(gameConfiguration, 123, Stats.BonusExperienceRate, SkeletonExperience);
        SetSkeletonRingExperience(gameConfiguration);

        // Magic effect numbers of the seals: Ascension, Wealth, Healing, Divinity, Master Ascension, Master Wealth.
        SetEffect(gameConfiguration, 40, Stats.ExperienceRate, AscensionExperience);
        SetEffect(gameConfiguration, 41, Stats.ExperienceRate, WealthExperience);
        SetEffect(gameConfiguration, 87, Stats.ExperienceRate, AscensionExperience);
        SetEffect(gameConfiguration, 101, Stats.MasterExperienceRate, AscensionExperience);
        SetEffect(gameConfiguration, 102, Stats.MasterExperienceRate, WealthExperience);
        foreach (var effect in new short[] { 41, 88, 102 })
        {
            SetEffect(gameConfiguration, effect, PremiumBuffStats.ItemDropBonus, SealDropBonus);
        }

        // Scroll buffs (magic effect numbers): Quickness 44, Health 48, Mana 49.
        SetEffect(gameConfiguration, 44, Stats.AttackSpeedAny, ScrollQuicknessAttackSpeed);
        SetEffect(gameConfiguration, 48, Stats.MaximumHealth, ScrollHealthMaxHp);
        SetEffect(gameConfiguration, 49, Stats.MaximumMana, ScrollManaMaxMp);

        // Elixirs (magic effect numbers 50-54): strength, agility, vitality, energy, leadership.
        SetEffect(gameConfiguration, 50, Stats.TotalStrength, ElixirStatBonus);
        SetEffect(gameConfiguration, 51, Stats.TotalAgility, ElixirStatBonus);
        SetEffect(gameConfiguration, 52, Stats.TotalVitality, ElixirStatBonus);
        SetEffect(gameConfiguration, 53, Stats.TotalEnergy, ElixirStatBonus);
        SetEffect(gameConfiguration, 54, Stats.TotalLeadership, ElixirStatBonus);

        return ValueTask.CompletedTask;
    }

    private static IEnumerable<AttributeDefinition> BaseDamageStats()
        => [Stats.MinimumPhysBaseDmg, Stats.MaximumPhysBaseDmg, Stats.MinimumWizBaseDmg, Stats.MaximumWizBaseDmg, Stats.MinimumCurseBaseDmg, Stats.MaximumCurseBaseDmg];

    private static ItemDefinition? FindPet(GameConfiguration gameConfiguration, short number)
        => gameConfiguration.Items.FirstOrDefault(i => i.Group == PetGroup && i.Number == number);

    private static void SetBase(GameConfiguration gameConfiguration, short number, AttributeDefinition attribute, float value)
    {
        foreach (var powerUp in FindPet(gameConfiguration, number)?.BasePowerUpAttributes.Where(p => p.TargetAttribute == attribute) ?? [])
        {
            powerUp.BaseValue = value;
        }
    }

    private static void SetOption(GameConfiguration gameConfiguration, short number, AttributeDefinition attribute, float value)
    {
        var powerUps = FindPet(gameConfiguration, number)?.PossibleItemOptions
            .SelectMany(o => o.PossibleOptions)
            .Select(o => o.PowerUpDefinition)
            .Where(p => p?.TargetAttribute == attribute) ?? [];
        foreach (var powerUp in powerUps)
        {
            powerUp!.Boost!.ConstantValue.Value = value;
        }
    }

    private static void SetSkeletonRingExperience(GameConfiguration gameConfiguration)
    {
        var relations = FindPet(gameConfiguration, 122)?.PossibleItemOptions
            .SelectMany(o => o.PossibleOptions)
            .Where(o => o.PowerUpDefinition?.TargetAttribute == Stats.BonusExperienceRate)
            .SelectMany(o => o.PowerUpDefinition!.Boost!.RelatedValues) ?? [];
        foreach (var relation in relations)
        {
            relation.InputOperand = SkeletonRingExperience;
        }
    }

    private static void SetEffect(GameConfiguration gameConfiguration, short number, AttributeDefinition attribute, float value)
    {
        var powerUps = gameConfiguration.MagicEffects.FirstOrDefault(e => e.Number == number)?.PowerUpDefinitions
            .Where(p => p.TargetAttribute == attribute) ?? [];
        foreach (var powerUp in powerUps)
        {
            powerUp.Boost!.ConstantValue.Value = value;
        }
    }
}

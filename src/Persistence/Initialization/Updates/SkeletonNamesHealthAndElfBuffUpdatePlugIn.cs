// <copyright file="SkeletonNamesHealthAndElfBuffUpdatePlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel.Attributes;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.GameLogic.PlugIns;
using MUnique.OpenMU.Persistence.Initialization.Skills;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Renames the monster 1111 to Bone Crusher and 1113 to Dark Skeleton, gives the monsters of the x500 server
/// +40 % health and makes the Elf Soldier buff give the same +50 damage and +50 defense on every level.
/// </summary>
[PlugIn]
[Guid("9C3D7A41-2E58-4B6F-A1C9-5D0E8F2B7A63")]
public sealed class SkeletonNamesHealthAndElfBuffUpdatePlugIn : UpdatePlugInBase
{
    /// <summary>The health increase in percent of the monsters on the x500 server.</summary>
    internal const float MainServerHealthPercent = 40f;

    /// <summary>The damage and the defense which the Elf Soldier buff gives.</summary>
    internal const float ElfSoldierBonus = 50f;

    private const short BoneCrusherNumber = 1111;
    private const short DarkSkeletonNumber = 1113;
    private const string OldBoneCrusherName = "Dark Skeleton";

    /// <inheritdoc />
    public override string Name => "Skeleton names, x500 monster health and Elf Soldier buff";

    /// <inheritdoc />
    public override string Description => "Monster 1111 is called Bone Crusher and 1113 Dark Skeleton, x500 monsters get +40 % health, the Elf Soldier buff gives +50 damage and +50 defense on every level.";

    /// <inheritdoc />
    public override UpdateVersion Version => UpdateVersion.SkeletonNamesHealthAndElfBuff;

    /// <inheritdoc />
    public override string DataInitializationKey => VersionSeasonSix.DataInitialization.Id;

    /// <inheritdoc />
    public override bool IsMandatory => true;

    /// <inheritdoc />
    public override DateTime CreatedAt => new(2026, 12, 29, 16, 0, 0, DateTimeKind.Utc);

    /// <inheritdoc />
    protected override ValueTask ApplyAsync(IContext context, GameConfiguration gameConfiguration)
    {
        Rename(gameConfiguration, BoneCrusherNumber, DarkSkeletonMonsters.BoneCrusherName);
        Rename(gameConfiguration, DarkSkeletonNumber, DarkSkeletonMonsters.DarkSkeletonName);
        RenameQuest(gameConfiguration);
        RaiseMainServerHealth(gameConfiguration);
        FlattenElfSoldierBuff(gameConfiguration);
        return ValueTask.CompletedTask;
    }

    private static void Rename(GameConfiguration gameConfiguration, short number, string name)
    {
        if (gameConfiguration.Monsters.FirstOrDefault(m => m.Number == number) is { } monster)
        {
            monster.Designation = name;
        }
    }

    // The story quest to kill the monster 1111 is named after it.
    private static void RenameQuest(GameConfiguration gameConfiguration)
    {
        var quests = gameConfiguration.Monsters.SelectMany(m => m.Quests)
            .Where(q => q.Name == OldBoneCrusherName && q.RequiredMonsterKills.Any(k => k.Monster?.Number == BoneCrusherNumber));
        foreach (var quest in quests)
        {
            quest.Name = DarkSkeletonMonsters.BoneCrusherName;
        }
    }

    private static void RaiseMainServerHealth(GameConfiguration gameConfiguration)
    {
        var plugIn = gameConfiguration.PlugInConfigurations.FirstOrDefault(c => c.TypeId == typeof(MonsterAttributeScaler).GUID);
        if (plugIn?.GetConfiguration<MonsterAttributeScalerConfiguration>(null) is not { } scaler)
        {
            return;
        }

        scaler.HealthPercentage = MainServerHealthPercent;
        plugIn.SetConfiguration(scaler, null);
    }

    private static void FlattenElfSoldierBuff(GameConfiguration gameConfiguration)
    {
        var effect = gameConfiguration.MagicEffects.FirstOrDefault(e => e.Number == (short)MagicEffectNumber.ElfSoldierBuff);
        foreach (var boost in (effect?.PowerUpDefinitions ?? []).Select(p => p.Boost).OfType<PowerUpDefinitionValue>())
        {
            boost.ConstantValue.Value = ElfSoldierBonus;
            boost.RelatedValues.Clear();
        }
    }
}

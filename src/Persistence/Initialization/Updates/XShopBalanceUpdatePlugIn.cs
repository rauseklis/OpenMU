// <copyright file="XShopBalanceUpdatePlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Runtime.InteropServices;
using MUnique.OpenMU.AttributeSystem;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Configuration.Items;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// The balance changes of the X shop audit: the Pet Skeleton loses its damage, wizardry and curse bonus and gets attack
/// speed 10, the Skeleton Transformation Ring gets excellent damage chance, the Demon and the Imp take less health per
/// hit, and the capes take health per hit like the wings of the same level. It applies to both servers.
/// </summary>
[PlugIn]
[Guid("5DA07C53-3188-4479-B80D-47F2CA304D8B")]
public sealed class XShopBalanceUpdatePlugIn : UpdatePlugInBase
{
    // A multiplier of 1 gives no damage bonus. Before: 1.1.
    internal const float SkeletonDamage = 1f;

    // Before: 5.
    internal const float SkeletonAttackSpeed = 10f;

    internal const float SkeletonRingExcellentChance = 0.05f;

    private const byte PetGroup = 13;

    private const short PetSkeletonNumber = 123;

    private const short SkeletonRingNumber = 122;

    /// <inheritdoc />
    public override string Name => "X shop balance";

    /// <inheritdoc />
    public override string Description => "Changes the Pet Skeleton, the Skeleton Transformation Ring and the health lost per hit.";

    /// <inheritdoc />
    public override UpdateVersion Version => UpdateVersion.XShopBalance;

    /// <inheritdoc />
    public override string DataInitializationKey => VersionSeasonSix.DataInitialization.Id;

    /// <inheritdoc />
    public override bool IsMandatory => true;

    /// <inheritdoc />
    public override DateTime CreatedAt => new(2026, 12, 31, 12, 0, 0, DateTimeKind.Utc);

    /// <inheritdoc />
    protected override ValueTask ApplyAsync(IContext context, GameConfiguration gameConfiguration)
    {
        this.ChangePetSkeleton(gameConfiguration);
        this.ChangeSkeletonRing(context, gameConfiguration);
        new VersionSeasonSix.HealthLossPerHit(context, gameConfiguration).Initialize();
        return ValueTask.CompletedTask;
    }

    private void ChangePetSkeleton(GameConfiguration gameConfiguration)
    {
        var skeleton = gameConfiguration.Items.FirstOrDefault(i => i.Group == PetGroup && i.Number == PetSkeletonNumber);
        foreach (var powerUp in skeleton?.BasePowerUpAttributes ?? [])
        {
            if (powerUp.TargetAttribute == Stats.AttackSpeedAny)
            {
                powerUp.BaseValue = SkeletonAttackSpeed;
            }
            else if (powerUp.TargetAttribute == Stats.MinimumPhysBaseDmg
                     || powerUp.TargetAttribute == Stats.MaximumPhysBaseDmg
                     || powerUp.TargetAttribute == Stats.MinimumWizBaseDmg
                     || powerUp.TargetAttribute == Stats.MaximumWizBaseDmg
                     || powerUp.TargetAttribute == Stats.MinimumCurseBaseDmg
                     || powerUp.TargetAttribute == Stats.MaximumCurseBaseDmg)
            {
                powerUp.BaseValue = SkeletonDamage;
            }
            else
            {
                // Experience and the other bonuses stay as they are.
            }
        }
    }

    private void ChangeSkeletonRing(IContext context, GameConfiguration gameConfiguration)
    {
        var ring = gameConfiguration.Items.FirstOrDefault(i => i.Group == PetGroup && i.Number == SkeletonRingNumber);
        if (ring is null)
        {
            return;
        }

        var powerUp = ring.BasePowerUpAttributes.FirstOrDefault(p => p.TargetAttribute?.Id == Stats.ExcellentDamageChance.Id);
        if (powerUp is null)
        {
            powerUp = context.CreateNew<ItemBasePowerUpDefinition>();
            powerUp.TargetAttribute = Stats.ExcellentDamageChance.GetPersistent(gameConfiguration);
            powerUp.AggregateType = AggregateType.AddRaw;
            ring.BasePowerUpAttributes.Add(powerUp);
        }

        powerUp.BaseValue = SkeletonRingExcellentChance;
    }
}

// <copyright file="DivineClawsSpeedUpdatePlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Sets the attack speed of the Divine Claws of the Archangel to 40.
/// </summary>
[PlugIn]
[Guid("7C0E5B1A-3D4F-4A8E-9B62-1F5A2C9D7E34")]
public sealed class DivineClawsSpeedUpdatePlugIn : UpdatePlugInBase
{
    /// <summary>
    /// The attack speed of the claws.
    /// </summary>
    public const int Speed = 40;

    /// <inheritdoc />
    public override string Name => "Attack speed 40 for the Divine Claws";

    /// <inheritdoc />
    public override string Description => "Sets the attack speed of the Divine Claws of the Archangel to 40, matching the client item data.";

    /// <inheritdoc />
    public override UpdateVersion Version => UpdateVersion.DivineClawsSpeed;

    /// <inheritdoc />
    public override string DataInitializationKey => VersionSeasonSix.DataInitialization.Id;

    /// <inheritdoc />
    public override bool IsMandatory => true;

    /// <inheritdoc />
    public override DateTime CreatedAt => new(2026, 12, 26, 18, 0, 0, DateTimeKind.Utc);

    /// <inheritdoc />
    protected override ValueTask ApplyAsync(IContext context, GameConfiguration gameConfiguration)
    {
        var claws = gameConfiguration.Items.SingleOrDefault(i => i.Group == 0 && i.Number == 56);
        var powerUp = claws?.BasePowerUpAttributes.SingleOrDefault(p => p.TargetAttribute?.Id == Stats.AttackSpeedByWeapon.Id);
        if (powerUp is not null)
        {
            powerUp.BaseValue = Speed;
        }

        return ValueTask.CompletedTask;
    }
}

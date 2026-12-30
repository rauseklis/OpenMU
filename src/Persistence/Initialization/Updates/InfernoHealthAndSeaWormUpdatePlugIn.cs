// <copyright file="InfernoHealthAndSeaWormUpdatePlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Runtime.InteropServices;
using MUnique.OpenMU.AttributeSystem;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.GameLogic.PlugIns;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Raises the monster health of server 1 from 140 % to 150 % of the base value, and gives the Sea Worm
/// double health and 100 more defense on both servers. Values which an administrator changed are kept.
/// </summary>
[PlugIn]
[Guid("B7C1D9A4-5E2F-4C8B-9A31-6D0F2E7B4C15")]
public sealed class InfernoHealthAndSeaWormUpdatePlugIn : UpdatePlugInBase
{
    private const float OldServerHealthPercent = 40f;
    private const float NewServerHealthPercent = 50f;
    private const float OldSeaWormHealth = 19000f;
    private const float NewSeaWormHealth = 38000f;
    private const float OldSeaWormDefense = 200f;
    private const float NewSeaWormDefense = 300f;

    /// <inheritdoc />
    public override string Name => "x500 monster health 150 %, stronger Sea Worm";

    /// <inheritdoc />
    public override string Description => "Server 1 monsters get +50 % health instead of +40 %. The Sea Worm gets 38000 health and 300 defense.";

    /// <inheritdoc />
    public override UpdateVersion Version => UpdateVersion.InfernoHealthAndSeaWorm;

    /// <inheritdoc />
    public override string DataInitializationKey => VersionSeasonSix.DataInitialization.Id;

    /// <inheritdoc />
    public override bool IsMandatory => true;

    /// <inheritdoc />
    public override DateTime CreatedAt => new(2026, 12, 30, 22, 0, 0, DateTimeKind.Utc);

    /// <inheritdoc />
    protected override ValueTask ApplyAsync(IContext context, GameConfiguration gameConfiguration)
    {
        RaiseServerHealth(gameConfiguration);
        StrengthenSeaWorm(gameConfiguration);
        return ValueTask.CompletedTask;
    }

    private static void RaiseServerHealth(GameConfiguration gameConfiguration)
    {
        var plugIn = gameConfiguration.PlugInConfigurations.FirstOrDefault(c => c.TypeId == typeof(MonsterAttributeScaler).GUID);
        if (plugIn?.GetConfiguration<MonsterAttributeScalerConfiguration>(null) is not { HealthPercentage: OldServerHealthPercent } scaler)
        {
            return;
        }

        scaler.HealthPercentage = NewServerHealthPercent;
        plugIn.SetConfiguration(scaler, null);
    }

    private static void StrengthenSeaWorm(GameConfiguration gameConfiguration)
    {
        if (gameConfiguration.Monsters.FirstOrDefault(m => m.Number == SeaWormMonster.Number) is not { } worm)
        {
            return;
        }

        Replace(worm, Stats.MaximumHealth, OldSeaWormHealth, NewSeaWormHealth);
        Replace(worm, Stats.DefenseBase, OldSeaWormDefense, NewSeaWormDefense);
    }

    private static void Replace(MonsterDefinition monster, AttributeDefinition stat, float oldValue, float newValue)
    {
        var attribute = monster.Attributes.FirstOrDefault(a => a.AttributeDefinition == stat);
        if (attribute is not null && attribute.Value == oldValue)
        {
            attribute.Value = newValue;
        }
    }
}

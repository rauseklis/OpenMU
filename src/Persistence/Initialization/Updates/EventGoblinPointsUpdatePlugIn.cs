// <copyright file="EventGoblinPointsUpdatePlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.GameLogic.PlugIns.InvasionEvents;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Sets the Goblin Points which the monsters of the invasions give.
/// </summary>
[PlugIn]
[Display(Name = "Goblin Points of event monsters", Description = "Sets the Goblin Points which the monsters of the invasions give.")]
[Guid("9E3A71C8-52D4-4B6F-9A10-7C25D8F4B3A6")]
public sealed class EventGoblinPointsUpdatePlugIn : UpdatePlugInBase
{
    // Goblin Points per killed monster. A value which is already set stays.
    internal const int Golden = 10;
    internal const int RedDragon = 30;
    internal const int WhiteWizard = 20;
    internal const int DarkSkeleton = 10;
    internal const int DeathKing = 100;
    internal const int WhiteRabbit = 10;
    internal const int FortunePouch = 5;
    internal const int IcarusPhoenix = 1;

    /// <inheritdoc />
    public override string Name => "Goblin Points of event monsters";

    /// <inheritdoc />
    public override string Description => "Sets the Goblin Points which the monsters of the invasions give.";

    /// <inheritdoc />
    public override UpdateVersion Version => UpdateVersion.EventGoblinPoints;

    /// <inheritdoc />
    public override string DataInitializationKey => VersionSeasonSix.DataInitialization.Id;

    /// <inheritdoc />
    public override bool IsMandatory => true;

    /// <inheritdoc />
    public override DateTime CreatedAt => new(2026, 12, 30, 14, 0, 0, DateTimeKind.Utc);

    /// <inheritdoc />
    protected override ValueTask ApplyAsync(IContext context, GameConfiguration gameConfiguration)
    {
        Set<GoldenInvasionPlugIn, PeriodicInvasionConfiguration>(gameConfiguration, Golden);
        Set<RedDragonInvasionPlugIn, PeriodicInvasionConfiguration>(gameConfiguration, RedDragon);
        Set<WhiteWizardInvasionPlugIn, PeriodicInvasionConfiguration>(gameConfiguration, WhiteWizard);
        Set<DarkSkeletonInvasionPlugIn, DarkSkeletonInvasionConfiguration>(gameConfiguration, DarkSkeleton);
        Set<DeathKingInvasionPlugIn, DeathKingInvasionConfiguration>(gameConfiguration, DeathKing);
        Set<WhiteRabbitInvasionPlugIn, WhiteRabbitInvasionConfiguration>(gameConfiguration, WhiteRabbit);
        Set<FortunePouchEventPlugIn, FortunePouchEventConfiguration>(gameConfiguration, FortunePouch);
        Set<IcarusPhoenixInvasionPlugIn, IcarusPhoenixInvasionConfiguration>(gameConfiguration, IcarusPhoenix);
        return ValueTask.CompletedTask;
    }

    private static void Set<TPlugIn, TConfiguration>(GameConfiguration gameConfiguration, int goblinPoints)
        where TConfiguration : PeriodicInvasionConfiguration
    {
        var handler = DarkInvasionBothServersUpdatePlugIn.ServerLikeReferenceHandler.Instance;
        var plugInConfiguration = gameConfiguration.PlugInConfigurations.FirstOrDefault(c => c.TypeId == typeof(TPlugIn).GUID);
        if (plugInConfiguration?.GetConfiguration<TConfiguration>(handler) is not { GoblinPointsPerKill: 0 } configuration)
        {
            return;
        }

        configuration.GoblinPointsPerKill = goblinPoints;
        plugInConfiguration.SetConfiguration(configuration, handler);
    }
}

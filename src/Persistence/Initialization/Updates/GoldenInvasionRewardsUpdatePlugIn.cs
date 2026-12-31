// <copyright file="GoldenInvasionRewardsUpdatePlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.GameLogic.PlugIns.InvasionEvents;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Fewer Golden Invasion monsters, and drops for the Golden Soldier, Vepar and Wheel. A monster count which was changed
/// in the admin panel stays. Safe to run twice.
/// </summary>
[PlugIn]
[Guid("7A3C5E19-4B82-4D6F-9C01-E5F2A8B63D74")]
public sealed class GoldenInvasionRewardsUpdatePlugIn : UpdatePlugInBase
{
    private static readonly Dictionary<ushort, (ushort Old, ushort New)> Counts = new()
    {
        { 43, (20, 2) },
        { 78, (20, 5) },
        { 54, (20, 3) },
        { 53, (10, 3) },
        { 81, (20, 3) },
        { 80, (10, 3) },
        { 83, (20, 3) },
        { 82, (10, 3) },
        { 79, (10, 3) },
    };

    /// <inheritdoc />
    public override string Name => "Golden Invasion monster counts and drops";

    /// <inheritdoc />
    public override string Description => "Fewer Golden Invasion monsters; the Golden Soldier, Vepar and Wheel drop a Box of Kundun or Zen.";

    /// <inheritdoc />
    public override UpdateVersion Version => UpdateVersion.GoldenInvasionRewards;

    /// <inheritdoc />
    public override string DataInitializationKey => VersionSeasonSix.DataInitialization.Id;

    /// <inheritdoc />
    public override bool IsMandatory => true;

    /// <inheritdoc />
    public override DateTime CreatedAt => new(2026, 12, 30, 18, 0, 0, DateTimeKind.Utc);

    /// <inheritdoc />
    protected override ValueTask ApplyAsync(IContext context, GameConfiguration gameConfiguration)
    {
        GoldenInvasionDrops.AddMissing(context, gameConfiguration);

        var handler = DarkInvasionBothServersUpdatePlugIn.ServerLikeReferenceHandler.Instance;
        var typeId = typeof(GoldenInvasionPlugIn).GUID;
        var plugInConfiguration = gameConfiguration.PlugInConfigurations.FirstOrDefault(c => c.TypeId == typeId);

        // Not created yet: the server creates it at start with the new default counts.
        if (plugInConfiguration?.GetConfiguration<PeriodicInvasionConfiguration>(handler) is not { } configuration)
        {
            return ValueTask.CompletedTask;
        }

        var changed = false;
        foreach (var mob in configuration.Mobs)
        {
            if (Counts.TryGetValue(mob.MonsterId, out var count) && mob.Count == count.Old)
            {
                mob.Count = count.New;
                changed = true;
            }
        }

        if (changed)
        {
            plugInConfiguration.SetConfiguration(configuration, handler);
        }

        return ValueTask.CompletedTask;
    }
}

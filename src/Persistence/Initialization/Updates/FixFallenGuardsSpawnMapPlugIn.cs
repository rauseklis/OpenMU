// <copyright file="FixFallenGuardsSpawnMapPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Moves the temporary test spawns of the Fallen Guardian (650) and Fallen Sentinel (651)
/// off the unreachable Duel Arena map onto reachable maps: the Arena map (6) and Devias (2).
/// </summary>
/// <remarks>
/// The first version (<see cref="AddFallenGuardsPlugIn"/>) placed the test spawns on the
/// "Duel Arena" map (number 64), but there is no warp to that map, so the monsters were never
/// reachable. This update removes every existing spawn of the two monsters and recreates them
/// on the Arena map (6) at 90/100 and 91/101, and on Devias (2) at 239/85 and 240/87 - all
/// verified walkable, non-safezone tiles. Respawn delay (10 s) and the normal physical attack
/// come from the monster definition added in update 187. Still only for testing; replace with
/// the real Icarus spawns later.
/// </remarks>
[PlugIn]
[Display(Name = PlugInName, Description = PlugInDescription)]
[Guid("A2B3C4D5-E6F7-4809-8B1C-2D3E4F5A6B70")]
public class FixFallenGuardsSpawnMapPlugIn : UpdatePlugInBase
{
    /// <summary>
    /// The plug-in name.
    /// </summary>
    internal const string PlugInName = "Fix Fallen Guard test spawns (Arena + Devias)";

    /// <summary>
    /// The plug-in description.
    /// </summary>
    internal const string PlugInDescription = "Moves the Fallen Guardian/Sentinel test spawns from the unreachable Duel Arena (64) to the Arena map (6) and Devias (2).";

    private const short FallenGuardianNumber = 650;

    private const short FallenSentinelNumber = 651;

    private const byte ArenaMapNumber = 6;

    private const byte DeviasMapNumber = 2;

    /// <inheritdoc />
    public override string Name => PlugInName;

    /// <inheritdoc />
    public override string Description => PlugInDescription;

    /// <inheritdoc />
    public override UpdateVersion Version => UpdateVersion.FixFallenGuardsSpawnMap;

    /// <inheritdoc />
    public override string DataInitializationKey => VersionSeasonSix.DataInitialization.Id;

    /// <inheritdoc />
    public override bool IsMandatory => true;

    /// <inheritdoc />
    public override DateTime CreatedAt => new(2026, 11, 28, 20, 0, 0, DateTimeKind.Utc);

    /// <inheritdoc />
    protected override async ValueTask ApplyAsync(IContext context, GameConfiguration gameConfiguration)
    {
        var guardian = gameConfiguration.Monsters.FirstOrDefault(m => m.Number == FallenGuardianNumber);
        var sentinel = gameConfiguration.Monsters.FirstOrDefault(m => m.Number == FallenSentinelNumber);
        if (guardian is null || sentinel is null)
        {
            return;
        }

        // Remove every existing spawn of the two monsters (e.g. the old Duel Arena ones).
        foreach (var map in gameConfiguration.Maps)
        {
            var toRemove = map.MonsterSpawns.Where(s => s.MonsterDefinition == guardian || s.MonsterDefinition == sentinel).ToList();
            foreach (var spawn in toRemove)
            {
                map.MonsterSpawns.Remove(spawn);
                await context.DeleteAsync(spawn).ConfigureAwait(false);
            }
        }

        var arena = gameConfiguration.Maps.FirstOrDefault(m => m.Number == ArenaMapNumber);
        var devias = gameConfiguration.Maps.FirstOrDefault(m => m.Number == DeviasMapNumber);

        if (arena is not null)
        {
            this.AddSpawn(context, arena, guardian, 90, 100);
            this.AddSpawn(context, arena, sentinel, 91, 101);
        }

        if (devias is not null)
        {
            this.AddSpawn(context, devias, guardian, 239, 85);
            this.AddSpawn(context, devias, sentinel, 240, 87);
        }
    }

    /// <summary>
    /// Adds a single automatic point spawn of the monster on the given map at the given tile.
    /// </summary>
    private void AddSpawn(IContext context, GameMapDefinition map, MonsterDefinition monster, byte x, byte y)
    {
        var area = context.CreateNew<MonsterSpawnArea>();
        area.GameMap = map;
        area.MonsterDefinition = monster;
        area.Quantity = 1;
        area.Direction = Direction.SouthEast;
        area.SpawnTrigger = SpawnTrigger.Automatic;
        area.X1 = x;
        area.X2 = x;
        area.Y1 = y;
        area.Y2 = y;
        map.MonsterSpawns.Add(area);
    }
}

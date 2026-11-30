// <copyright file="RestoreIcarusDarkPhoenixPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Puts the normal Dark Phoenix (77) back on Icarus at (34, 238). It had been removed while the Icarus Phoenix invasion
/// was meant to be its only appearance; it is a normal monster again (the invasion boss will be another monster).
/// Safe to run on a database which still has the spawn, and safe to run twice.
/// </summary>
[PlugIn]
[Display(Name = PlugInName, Description = PlugInDescription)]
[Guid("5B1E7C94-3A62-4F0D-8E15-C7A2D96B40F3")]
public class RestoreIcarusDarkPhoenixPlugIn : UpdatePlugInBase
{
    /// <summary>
    /// The plug-in name.
    /// </summary>
    internal const string PlugInName = "Restore the normal Dark Phoenix on Icarus";

    /// <summary>
    /// The plug-in description.
    /// </summary>
    internal const string PlugInDescription = "Adds the normal Dark Phoenix spawn on Icarus (34, 238) again, if it is missing.";

    private const short DarkPhoenixNumber = 77;

    private const byte IcarusMapNumber = 10;

    private const byte X = 34;

    private const byte Y = 238;

    /// <inheritdoc />
    public override string Name => PlugInName;

    /// <inheritdoc />
    public override string Description => PlugInDescription;

    /// <inheritdoc />
    public override UpdateVersion Version => UpdateVersion.RestoreIcarusDarkPhoenix;

    /// <inheritdoc />
    public override string DataInitializationKey => VersionSeasonSix.DataInitialization.Id;

    /// <inheritdoc />
    public override bool IsMandatory => true;

    /// <inheritdoc />
    public override DateTime CreatedAt => new(2026, 11, 30, 8, 0, 0, DateTimeKind.Utc);

    /// <inheritdoc />
    protected override ValueTask ApplyAsync(IContext context, GameConfiguration gameConfiguration)
    {
        var map = gameConfiguration.Maps.FirstOrDefault(m => m.Number == IcarusMapNumber);
        var phoenix = gameConfiguration.Monsters.FirstOrDefault(m => m.Number == DarkPhoenixNumber);
        if (map is null || phoenix is null
            || map.MonsterSpawns.Any(s => s.MonsterDefinition == phoenix && s.SpawnTrigger == SpawnTrigger.Automatic))
        {
            return ValueTask.CompletedTask;
        }

        // No SetGuid: a fixed id could clash with an existing spawn of the map; a new random id never does.
        var area = context.CreateNew<MonsterSpawnArea>();
        area.GameMap = map;
        area.MonsterDefinition = phoenix;
        area.Quantity = 1;
        area.Direction = Direction.Undefined;
        area.SpawnTrigger = SpawnTrigger.Automatic;
        area.X1 = X;
        area.X2 = X;
        area.Y1 = Y;
        area.Y2 = Y;
        map.MonsterSpawns.Add(area);
        return ValueTask.CompletedTask;
    }
}

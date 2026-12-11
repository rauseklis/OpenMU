// <copyright file="RolandQuestMasterUpdatePlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.Persistence.Initialization.VersionSeasonSix.Events;
using MUnique.OpenMU.Persistence.Initialization.VersionSeasonSix.Maps;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Turns Mirage into Roland the Quest Master, who only stands in Devias, and makes the Illusion Sorcerer
/// the entrance to the Illusion Temple, next to Roland. Safe to run twice.
/// </summary>
[PlugIn]
[Display(Name = PlugInName, Description = PlugInDescription)]
[Guid("6F0E2B7C-3D41-4C8A-9B5E-1A27D4C9E310")]
public class RolandQuestMasterUpdatePlugIn : UpdatePlugInBase
{
    /// <summary>
    /// The plug-in name.
    /// </summary>
    internal const string PlugInName = "Roland the Quest Master";

    /// <summary>
    /// The plug-in description.
    /// </summary>
    internal const string PlugInDescription = "Turns Mirage (385) into Roland the Quest Master in Devias and moves the Illusion Temple entrance to the Illusion Sorcerer (405) next to him.";

    private const short RolandNumber = 385;

    private const byte DeviasMapNumber = 2;

    /// <inheritdoc />
    public override string Name => PlugInName;

    /// <inheritdoc />
    public override string Description => PlugInDescription;

    /// <inheritdoc />
    public override UpdateVersion Version => UpdateVersion.RolandQuestMaster;

    /// <inheritdoc />
    public override string DataInitializationKey => VersionSeasonSix.DataInitialization.Id;

    /// <inheritdoc />
    public override bool IsMandatory => true;

    /// <inheritdoc />
    public override DateTime CreatedAt => new(2026, 12, 11, 18, 0, 0, DateTimeKind.Utc);

    /// <inheritdoc />
    protected override async ValueTask ApplyAsync(IContext context, GameConfiguration gameConfiguration)
    {
        var roland = gameConfiguration.Monsters.FirstOrDefault(m => m.Number == RolandNumber);
        var sorcerer = gameConfiguration.Monsters.FirstOrDefault(m => m.Number == IllusionTempleData.EntranceNpcNumber);
        var devias = gameConfiguration.Maps.FirstOrDefault(m => m.Number == DeviasMapNumber);
        if (roland is null || sorcerer is null || devias is null)
        {
            return;
        }

        roland.Designation = "Roland the Quest Master";
        roland.NpcWindow = NpcWindow.NpcDialog;
        IllusionTempleData.ConfigureEntranceNpc(gameConfiguration);

        foreach (var map in gameConfiguration.Maps.Where(m => m.Number != DeviasMapNumber))
        {
            var spawns = map.MonsterSpawns.Where(s => s.MonsterDefinition?.Number == RolandNumber).ToList();
            foreach (var spawn in spawns)
            {
                map.MonsterSpawns.Remove(spawn);
                await context.DeleteAsync(spawn).ConfigureAwait(false);
            }
        }

        AddSpawnIfMissing(context, devias, roland, Devias.RolandX, Devias.RolandY);
        AddSpawnIfMissing(context, devias, sorcerer, Devias.IllusionSorcererX, Devias.IllusionSorcererY);
    }

    private static void AddSpawnIfMissing(IContext context, GameMapDefinition map, MonsterDefinition npc, byte x, byte y)
    {
        if (map.MonsterSpawns.Any(s => s.MonsterDefinition?.Number == npc.Number))
        {
            return;
        }

        var spawn = context.CreateNew<MonsterSpawnArea>();
        spawn.GameMap = map;
        spawn.MonsterDefinition = npc;
        spawn.X1 = x;
        spawn.X2 = x;
        spawn.Y1 = y;
        spawn.Y2 = y;
        spawn.Quantity = 1;
        spawn.Direction = Direction.SouthWest;
        spawn.SpawnTrigger = SpawnTrigger.Automatic;
        map.MonsterSpawns.Add(spawn);
    }
}

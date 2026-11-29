// <copyright file="RemoveBloodCastleAngelsPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Removes the Archangel Guardian (1119) and Messenger Guardian (1120) test monsters and all their spawns.
/// They were added by update 191 (since deleted from the code); the design was dropped. Safe to run on a database that
/// never had them and safe to run twice.
/// </summary>
[PlugIn]
[Display(Name = PlugInName, Description = PlugInDescription)]
[Guid("E6F70819-2A3B-4C5D-8E9F-6A7B8C9DAEB2")]
public class RemoveBloodCastleAngelsPlugIn : UpdatePlugInBase
{
    /// <summary>
    /// The plug-in name.
    /// </summary>
    internal const string PlugInName = "Remove the fightable Blood Castle angels";

    /// <summary>
    /// The plug-in description.
    /// </summary>
    internal const string PlugInDescription = "Removes the Archangel Guardian (1119) and Messenger Guardian (1120) test monsters and all their spawns.";

    private static readonly short[] MonsterNumbers = { 1119, 1120 };

    /// <inheritdoc />
    public override string Name => PlugInName;

    /// <inheritdoc />
    public override string Description => PlugInDescription;

    /// <inheritdoc />
    public override UpdateVersion Version => UpdateVersion.RemoveBloodCastleAngels;

    /// <inheritdoc />
    public override string DataInitializationKey => VersionSeasonSix.DataInitialization.Id;

    /// <inheritdoc />
    public override bool IsMandatory => true;

    /// <inheritdoc />
    public override DateTime CreatedAt => new(2026, 11, 29, 18, 0, 0, DateTimeKind.Utc);

    /// <inheritdoc />
    protected override async ValueTask ApplyAsync(IContext context, GameConfiguration gameConfiguration)
    {
        var monsters = gameConfiguration.Monsters.Where(m => MonsterNumbers.Contains(m.Number)).ToList();
        if (monsters.Count == 0)
        {
            return;
        }

        // The spawns don't cascade on delete, so remove them first.
        foreach (var map in gameConfiguration.Maps)
        {
            var spawns = map.MonsterSpawns.Where(s => s.MonsterDefinition is { } m && monsters.Contains(m)).ToList();
            foreach (var spawn in spawns)
            {
                map.MonsterSpawns.Remove(spawn);
                await context.DeleteAsync(spawn).ConfigureAwait(false);
            }
        }

        // The monster attributes cascade on delete.
        foreach (var monster in monsters)
        {
            gameConfiguration.Monsters.Remove(monster);
            await context.DeleteAsync(monster).ConfigureAwait(false);
        }
    }
}

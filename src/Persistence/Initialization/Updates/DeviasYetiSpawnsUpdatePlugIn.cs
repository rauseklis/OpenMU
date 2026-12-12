// <copyright file="DeviasYetiSpawnsUpdatePlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.Persistence.Initialization.VersionSeasonSix.Maps;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Turns a part of the Elite Yeti spawns of Devias into standard Yetis, which the quests of chapter one ask for.
/// Safe to run twice.
/// </summary>
[PlugIn]
[Display(Name = PlugInName, Description = PlugInDescription)]
[Guid("5D1C9B2E-7A44-4E86-9C0F-3B8D2A6E41F7")]
public class DeviasYetiSpawnsUpdatePlugIn : UpdatePlugInBase
{
    /// <summary>
    /// The plug-in name.
    /// </summary>
    internal const string PlugInName = "Yetis in Devias";

    /// <summary>
    /// The plug-in description.
    /// </summary>
    internal const string PlugInDescription = "Turns 100 of the Elite Yeti spawns of Devias into standard Yetis.";

    private const short DeviasNumber = 2;
    private const short YetiNumber = 19;
    private const short EliteYetiNumber = 20;

    /// <inheritdoc />
    public override string Name => PlugInName;

    /// <inheritdoc />
    public override string Description => PlugInDescription;

    /// <inheritdoc />
    public override UpdateVersion Version => UpdateVersion.DeviasYetiSpawns;

    /// <inheritdoc />
    public override string DataInitializationKey => VersionSeasonSix.DataInitialization.Id;

    /// <inheritdoc />
    public override bool IsMandatory => true;

    /// <inheritdoc />
    public override DateTime CreatedAt => new(2026, 12, 12, 20, 0, 0, DateTimeKind.Utc);

    /// <inheritdoc />
    protected override ValueTask ApplyAsync(IContext context, GameConfiguration gameConfiguration)
    {
        var devias = gameConfiguration.Maps.FirstOrDefault(m => m.Number == DeviasNumber && m.Discriminator == 0);
        var yeti = gameConfiguration.Monsters.FirstOrDefault(m => m.Number == YetiNumber);
        if (devias is null || yeti is null || devias.MonsterSpawns.Any(s => s.MonsterDefinition?.Number == YetiNumber))
        {
            return ValueTask.CompletedTask;
        }

        var source = devias.MonsterSpawns
            .Where(s => s.MonsterDefinition?.Number == EliteYetiNumber && s.Quantity > VersionSeasonSix.Maps.Devias.YetiQuantity)
            .MaxBy(s => s.Quantity);
        if (source is null)
        {
            return ValueTask.CompletedTask;
        }

        source.Quantity -= VersionSeasonSix.Maps.Devias.YetiQuantity;

        var area = context.CreateNew<MonsterSpawnArea>();
        area.SetGuid(DeviasNumber, VersionSeasonSix.Maps.Devias.YetiSpawnNumber);
        area.GameMap = devias;
        area.MonsterDefinition = yeti;
        area.Quantity = VersionSeasonSix.Maps.Devias.YetiQuantity;
        area.Direction = source.Direction;
        area.SpawnTrigger = source.SpawnTrigger;
        area.X1 = source.X1;
        area.X2 = source.X2;
        area.Y1 = source.Y1;
        area.Y2 = source.Y2;
        devias.MonsterSpawns.Add(area);
        return ValueTask.CompletedTask;
    }
}

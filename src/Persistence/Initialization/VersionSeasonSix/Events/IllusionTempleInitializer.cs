// <copyright file="IllusionTempleInitializer.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.VersionSeasonSix.Events;

using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.Persistence.Initialization.VersionSeasonSix.Maps;

/// <summary>
/// The initializer for the illusion temple event (ported from MUnique/OpenMU #974).
/// </summary>
/// <remarks>
/// The rewards of this server are not part of the mini game definitions: they are configured at the illusion
/// temple start plug-in (experience by temple, master experience in temple 6, a Jewel of Chaos and extra jewels or fruits).
/// </remarks>
internal class IllusionTempleInitializer : InitializerBase
{
    /// <summary>
    /// The level ranges and entrance fees of the six temples.
    /// </summary>
    private static readonly (byte Level, byte MapNumber, int EntranceFee, int MinimumLevel, int MaximumLevel, bool RequiresMasterClass)[] Temples =
    {
        (1, IllusionTemple1.Number, 3_000_000, 220, 270, false),
        (2, IllusionTemple2.Number, 4_000_000, 271, 320, false),
        (3, IllusionTemple3.Number, 5_000_000, 321, 350, false),
        (4, IllusionTemple4.Number, 6_000_000, 351, 380, false),

        // Up to 400: a character of level 400 without the master class goes to temple 5, as the client expects.
        (5, IllusionTemple5.Number, 7_000_000, 381, 400, false),
        (6, IllusionTemple6.Number, 8_000_000, 0, 400, true),
    };

    /// <summary>
    /// Initializes a new instance of the <see cref="IllusionTempleInitializer" /> class.
    /// </summary>
    /// <param name="context">The context.</param>
    /// <param name="gameConfiguration">The game configuration.</param>
    public IllusionTempleInitializer(IContext context, GameConfiguration gameConfiguration)
        : base(context, gameConfiguration)
    {
    }

    /// <inheritdoc />
    public override void Initialize()
    {
        this.CreateMiniGameDefinitions();
        IllusionTempleData.AddRelicItem(this.Context, this.GameConfiguration);
        IllusionTempleData.AddSpecialSkillEffects(this.Context, this.GameConfiguration);
        IllusionTempleData.SetTicketPartDropChance(this.GameConfiguration);
        IllusionTempleData.ConfigureEntranceNpc(this.GameConfiguration);
    }

    /// <summary>
    /// Creates the mini game definitions of the six temples, if they don't exist yet.
    /// </summary>
    internal void CreateMiniGameDefinitions()
    {
        foreach (var temple in Temples)
        {
            if (this.GameConfiguration.MiniGameDefinitions.Any(definition => definition.Type == MiniGameType.IllusionTemple && definition.GameLevel == temple.Level))
            {
                continue;
            }

            var definition = this.CreateIllusionTempleDefinition(temple.Level, temple.MapNumber, temple.EntranceFee);
            definition.RequiresMasterClass = temple.RequiresMasterClass;
            definition.MinimumCharacterLevel = temple.MinimumLevel;
            definition.MaximumCharacterLevel = temple.MaximumLevel;
            definition.MinimumSpecialCharacterLevel = temple.MinimumLevel;
            definition.MaximumSpecialCharacterLevel = temple.MaximumLevel;
        }
    }

    /// <summary>
    /// Creates a new <see cref="MiniGameDefinition" /> for a illusion temple event.
    /// </summary>
    /// <param name="level">The level of the event.</param>
    /// <param name="mapNumber">The map number.</param>
    /// <param name="entranceFee">The entrance fee.</param>
    /// <returns>The created <see cref="MiniGameDefinition" />.</returns>
    private MiniGameDefinition CreateIllusionTempleDefinition(byte level, short mapNumber, int entranceFee)
    {
        var illusionTemple = this.Context.CreateNew<MiniGameDefinition>();
        illusionTemple.SetGuid((short)MiniGameType.IllusionTemple, level);
        this.GameConfiguration.MiniGameDefinitions.Add(illusionTemple);
        illusionTemple.Name = $"Illusion Temple {level}";
        illusionTemple.Description = $"Event definition for illusion temple event, level {level}.";
        illusionTemple.EnterDuration = TimeSpan.FromMinutes(5);
        illusionTemple.GameDuration = TimeSpan.FromMinutes(15);
        illusionTemple.ExitDuration = TimeSpan.FromMinutes(1);
        illusionTemple.MaximumPlayerCount = 10;
        illusionTemple.Entrance = this.GameConfiguration.Maps
            .First(m => m.Number == mapNumber)
            .ExitGates
            .Where(g => g.IsSpawnGate)
            .OrderBy(g => g.X1).ThenBy(g => g.Y1)
            .First();
        illusionTemple.Type = MiniGameType.IllusionTemple;
        illusionTemple.TicketItem = this.GameConfiguration.Items.Single(item => item is { Group: 13, Number: 51 });
        illusionTemple.TicketItemLevel = level;
        illusionTemple.GameLevel = level;
        illusionTemple.MapCreationPolicy = MiniGameMapCreationPolicy.Shared;
        illusionTemple.SaveRankingStatistics = true;
        illusionTemple.EntranceFee = entranceFee;
        illusionTemple.AllowParty = false;
        return illusionTemple;
    }
}

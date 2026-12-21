// <copyright file="BattlegroundDefinition.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.MiniGames.Battlegrounds;

using MUnique.OpenMU.DataModel.Configuration;

/// <summary>
/// The definition of the battleground event. It's created in code and not stored in the database, so
/// that no configuration update is needed while the event is being tried out.
/// </summary>
public sealed class BattlegroundDefinition : MiniGameDefinition
{
    /// <summary>
    /// The number of the arena map (Stadium with the soccer field).
    /// </summary>
    public const short ArenaMapNumber = 6;

    /// <summary>
    /// The time between "/start" and the creation of the match, in which others can sign up.
    /// For now 1 minute; planned: 5 minutes.
    /// </summary>
    public static readonly TimeSpan SignupWindow = TimeSpan.FromMinutes(1);

    /// <summary>
    /// Initializes a new instance of the <see cref="BattlegroundDefinition"/> class.
    /// </summary>
    /// <param name="arena">The map definition of the arena.</param>
    /// <param name="format">The format of the match.</param>
    public BattlegroundDefinition(GameMapDefinition arena, AltarOfSpiritsFormat format)
    {
        this.Format = format;
        this.Name = "Arena PvP Event";
        this.Description = "Arena PvP Event";
        this.Type = MiniGameType.Undefined;
        this.AllowParty = false; // no parties during the event: party members can't hit each other.
        this.MapCreationPolicy = MiniGameMapCreationPolicy.Shared;
        this.EnterDuration = TimeSpan.FromSeconds(30);

        // A bit longer than the match itself, so that the match clock decides about the end.
        this.GameDuration = AltarOfSpiritsMatch.MatchDuration + TimeSpan.FromSeconds(30);
        this.ExitDuration = TimeSpan.FromSeconds(60);
        this.MaximumPlayerCount = format.TeamSize * 2;
        this.MaximumCharacterLevel = short.MaxValue;
        this.MaximumSpecialCharacterLevel = short.MaxValue;
        this.Entrance = new ExitGate { Map = arena, X1 = 60, Y1 = 158, X2 = 64, Y2 = 162 };
        this.Rewards = new List<MiniGameReward>();
        this.SpawnWaves = new List<MiniGameSpawnWave>();
        this.ChangeEvents = new List<MiniGameChangeEvent>();
    }

    /// <summary>
    /// Gets the format of the match.
    /// </summary>
    public AltarOfSpiritsFormat Format { get; }
}

// <copyright file="AltarOfSpiritsMatch.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.MiniGames.Battlegrounds;

/// <summary>
/// The scoring rules of one "Altar of Spirits" battleground match: two teams fight for altars which
/// give points to their owner, and for kills and bosses.
/// </summary>
/// <remarks>
/// This class knows nothing about players, maps or packets - it only decides about points, time and
/// the winner, so that it can be tested on its own. The game context drives it: it calls
/// <see cref="Advance"/> about once per second with the time since the battle started, and reports
/// altar changes, kills and boss kills.
///
/// Rules (taken from the description of the original event):
///   * An altar gives 10 points every 3 seconds to the team which owns it.
///   * A kill of an enemy character gives 20 points.
///   * Boss kills give 50 points, each next boss 50 more, at most 250 points.
///   * After 7:30 minutes ("Burning Time") altars give 20 and kills give 30 points.
///   * The first team to reach the winning score wins at once. After 15 minutes the team with
///     more points wins; with the same points it is a draw.
/// </remarks>
public sealed class AltarOfSpiritsMatch
{
    /// <summary>
    /// The time limit of a match.
    /// </summary>
    public static readonly TimeSpan MatchDuration = TimeSpan.FromMinutes(15);

    /// <summary>
    /// The time after which the burning time starts.
    /// </summary>
    public static readonly TimeSpan BurningTimeStart = TimeSpan.FromSeconds(450);

    /// <summary>
    /// The interval in which owned altars give points.
    /// </summary>
    public static readonly TimeSpan AltarTickInterval = TimeSpan.FromSeconds(3);

    /// <summary>
    /// The points of an altar tick before the burning time.
    /// </summary>
    public const int AltarBasePoints = 10;

    /// <summary>
    /// The points of an altar tick during the burning time.
    /// </summary>
    public const int AltarBurningPoints = 20;

    /// <summary>
    /// The points of a kill before the burning time.
    /// </summary>
    public const int KillBasePoints = 20;

    /// <summary>
    /// The points of a kill during the burning time.
    /// </summary>
    public const int KillBurningPoints = 30;

    /// <summary>
    /// The points of the first boss kill.
    /// </summary>
    public const int FirstBossPoints = 50;

    /// <summary>
    /// The points which each next boss kill gives more than the previous one.
    /// </summary>
    public const int BossPointsStep = 50;

    /// <summary>
    /// The highest points a boss kill can give.
    /// </summary>
    public const int MaximumBossPoints = 250;

    private readonly object _lock = new();
    private readonly BattlegroundTeam?[] _altarOwners;
    private readonly int[] _scores = new int[2];
    private long _processedTicks;
    private int _bossKills;

    /// <summary>
    /// Initializes a new instance of the <see cref="AltarOfSpiritsMatch"/> class.
    /// </summary>
    /// <param name="format">The format of the match.</param>
    public AltarOfSpiritsMatch(AltarOfSpiritsFormat format)
    {
        this.Format = format;
        this._altarOwners = new BattlegroundTeam?[format.AltarCount];
    }

    /// <summary>
    /// Gets the format of the match.
    /// </summary>
    public AltarOfSpiritsFormat Format { get; }

    /// <summary>
    /// Gets the time since the battle started, as of the last <see cref="Advance"/> call.
    /// </summary>
    public TimeSpan Elapsed { get; private set; }

    /// <summary>
    /// Gets a value indicating whether the match is over.
    /// </summary>
    public bool IsFinished { get; private set; }

    /// <summary>
    /// Gets the winner, or <c>null</c> while the match runs and after a draw.
    /// </summary>
    public BattlegroundTeam? Winner { get; private set; }

    /// <summary>
    /// Gets a value indicating whether the burning time is active.
    /// </summary>
    public bool IsBurningTime => this.Elapsed >= BurningTimeStart;

    /// <summary>
    /// Gets the score of a team.
    /// </summary>
    /// <param name="team">The team.</param>
    /// <returns>The score of the team.</returns>
    public int GetScore(BattlegroundTeam team)
    {
        lock (this._lock)
        {
            return this._scores[(int)team];
        }
    }

    /// <summary>
    /// Gets the owner of an altar.
    /// </summary>
    /// <param name="altarIndex">The index of the altar.</param>
    /// <returns>The owner, or <c>null</c> if nobody owns it.</returns>
    public BattlegroundTeam? GetAltarOwner(int altarIndex)
    {
        lock (this._lock)
        {
            return this._altarOwners[altarIndex];
        }
    }

    /// <summary>
    /// Sets the owner of an altar, for example when a team captured it.
    /// </summary>
    /// <param name="altarIndex">The index of the altar.</param>
    /// <param name="owner">The new owner, or <c>null</c> to make it neutral.</param>
    public void SetAltarOwner(int altarIndex, BattlegroundTeam? owner)
    {
        lock (this._lock)
        {
            if (!this.IsFinished)
            {
                this._altarOwners[altarIndex] = owner;
            }
        }
    }

    /// <summary>
    /// Gets the points which a kill gives at the current time.
    /// </summary>
    /// <returns>The points.</returns>
    public int CurrentKillPoints() => this.IsBurningTime ? KillBurningPoints : KillBasePoints;

    /// <summary>
    /// Gets the points which one altar tick gives at the current time.
    /// </summary>
    /// <returns>The points.</returns>
    public int CurrentAltarPoints() => this.IsBurningTime ? AltarBurningPoints : AltarBasePoints;

    /// <summary>
    /// Registers the kill of an enemy character.
    /// </summary>
    /// <param name="killerTeam">The team of the killer.</param>
    /// <returns>The points which were added, or 0 if the match is over.</returns>
    public int RegisterKill(BattlegroundTeam killerTeam)
    {
        lock (this._lock)
        {
            if (this.IsFinished)
            {
                return 0;
            }

            var points = this.CurrentKillPoints();
            this.AddPoints(killerTeam, points);
            this.CheckWinningScore();
            return points;
        }
    }

    /// <summary>
    /// Registers the kill of an arena boss. Each next boss kill (of any team) gives more points.
    /// </summary>
    /// <param name="killerTeam">The team which killed the boss.</param>
    /// <returns>The points which were added, or 0 if the match is over.</returns>
    public int RegisterBossKill(BattlegroundTeam killerTeam)
    {
        lock (this._lock)
        {
            if (this.IsFinished)
            {
                return 0;
            }

            var points = Math.Min(MaximumBossPoints, FirstBossPoints + (this._bossKills * BossPointsStep));
            this._bossKills++;
            this.AddPoints(killerTeam, points);
            this.CheckWinningScore();
            return points;
        }
    }

    /// <summary>
    /// Moves the match clock forward and gives the points of all altar ticks which happened since the
    /// last call. Call it often (about once per second), because the altar owners at the time of the
    /// call are used for all ticks since the last call.
    /// </summary>
    /// <param name="elapsed">The time since the battle started.</param>
    /// <param name="altarsScore">If <c>false</c>, the altars give no points (while the boss is alive).</param>
    public void Advance(TimeSpan elapsed, bool altarsScore = true)
    {
        lock (this._lock)
        {
            if (this.IsFinished || elapsed <= this.Elapsed)
            {
                return;
            }

            var limited = elapsed > MatchDuration ? MatchDuration : elapsed;
            var lastTick = (long)(limited.Ticks / AltarTickInterval.Ticks);
            while (this._processedTicks < lastTick && !this.IsFinished)
            {
                this._processedTicks++;
                this.Elapsed = TimeSpan.FromTicks(this._processedTicks * AltarTickInterval.Ticks);
                var points = this.CurrentAltarPoints();
                foreach (var owner in this._altarOwners)
                {
                    if (altarsScore && owner is { } team)
                    {
                        this.AddPoints(team, points);
                    }
                }

                this.CheckWinningScore();
            }

            if (this.IsFinished)
            {
                return;
            }

            this.Elapsed = limited;
            if (limited >= MatchDuration)
            {
                this.Finish(this.LeadingTeam());
            }
        }
    }

    /// <summary>
    /// Ends the match now, for example by a game master. The leading team wins.
    /// </summary>
    public void FinishNow()
    {
        lock (this._lock)
        {
            if (!this.IsFinished)
            {
                this.Finish(this.LeadingTeam());
            }
        }
    }

    private void AddPoints(BattlegroundTeam team, int points) => this._scores[(int)team] += points;

    private BattlegroundTeam? LeadingTeam()
    {
        var azure = this._scores[(int)BattlegroundTeam.Blue];
        var violet = this._scores[(int)BattlegroundTeam.Red];
        if (azure == violet)
        {
            return null;
        }

        return azure > violet ? BattlegroundTeam.Blue : BattlegroundTeam.Red;
    }

    private void CheckWinningScore()
    {
        var azure = this._scores[(int)BattlegroundTeam.Blue];
        var violet = this._scores[(int)BattlegroundTeam.Red];
        if (Math.Max(azure, violet) >= this.Format.WinningScore && azure != violet)
        {
            this.Finish(this.LeadingTeam());
        }
    }

    private void Finish(BattlegroundTeam? winner)
    {
        this.IsFinished = true;
        this.Winner = winner;
    }
}

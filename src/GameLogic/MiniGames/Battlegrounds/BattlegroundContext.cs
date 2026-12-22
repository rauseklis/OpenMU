// <copyright file="BattlegroundContext.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.MiniGames.Battlegrounds;

using System.Collections.Concurrent;
using System.Diagnostics;
using System.Threading;
using MUnique.OpenMU.AttributeSystem;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.GameLogic.JewelBank;
using MUnique.OpenMU.GameLogic.Crywolf;
using MUnique.OpenMU.GameLogic.NPC;
using MUnique.OpenMU.GameLogic.PlayerActions;
using MUnique.OpenMU.GameLogic.PlugIns;
using MUnique.OpenMU.GameLogic.Views;
using MUnique.OpenMU.GameLogic.Views.JewelBank;
using MUnique.OpenMU.Persistence.JewelBank;
using MUnique.OpenMU.Interfaces;
using MUnique.OpenMU.Pathfinding;

/// <summary>
/// The "Altar of Spirits" battleground on the arena map: two teams fight for altars. The points are
/// counted by <see cref="AltarOfSpiritsMatch"/>.
/// </summary>
public sealed class BattlegroundContext : MiniGameContext
{
    // The Wolf Altars of Crywolf (205-209), one for each altar, to compare how they look in the client.
    private static readonly short[] StatueNumbers = [205, 206, 207, 208, 209];
    private const short DeviasMapNumber = 2; // where players go when the event is over or they leave it
    private const short BossNumber = 380; // "Stone Statue" (Illusion Temple model): stands still, no attack. The client shows it as attackable only while this event runs.
    private const float BossBaseHealth = 10000; // doubles each next spawn: 10k, 20k, 40k, 80k ...
    private const float BossDefenseFactor = 0.05f;
    private const int AltarRadius = 1; // must stand on the altar (the statue blocks its own tile, so a neighbour tile counts)
    private const int BaseRadius = 5;
    private const int CaptureSeconds = 4; // the spot is yellow for this many seconds, then turns to the team's colour
    private const float BaseHealPortion = 0.35f;

    private const int RespawnSeconds = 10;

    private static readonly TimeSpan BossInterval = TimeSpan.FromMinutes(1);

    // A fixed facing for the altar statues, so they are not turned at a random angle each time.
    private static readonly Direction StatueDirection = Direction.South;

    // The fenced starting areas of the teams, measured by walking them in the game: a band x 55 to 69 and two rows
    // (north y 142-143, south y 178-179). Players are spread over x 56 to 68, so nobody stands on the fence.
    private static readonly Point RedBase = new(62, 142);
    private static readonly Point BlueBase = new(62, 179);
    private static readonly Point BossPosition = new(62, 161); // the middle altar: the boss appears where it stands

    // Five altars: the middle one (the statue appears there) and one on each of the four corners of the field,
    // mirrored left to right and top to bottom. The first three were measured in the game, the other two are the
    // opposite sides of them (all tiles are walkable).
    private static readonly Point[] AltarPositions = [new(68, 153), new(57, 168), new(62, 161), new(57, 153), new(68, 168)];

    private readonly IGameContext _context;
    private readonly ConcurrentDictionary<Player, BattlegroundTeam> _teams = new();
    private readonly (BattlegroundTeam? Team, int Seconds)[] _captures;
    private readonly NonPlayerCharacter?[] _statues;
    private readonly CrywolfEffectDisplay?[] _altarEffects;
    private readonly object _bossLock = new();
    private readonly Dictionary<BattlegroundTeam, long> _bossDamage = new();
    private Monster? _boss;
    private int _bossSpawns;
    private TimeSpan _nextBossAt = BossInterval;

    /// <summary>
    /// Initializes a new instance of the <see cref="BattlegroundContext"/> class.
    /// </summary>
    /// <param name="key">The key of this context.</param>
    /// <param name="definition">The definition of the battleground.</param>
    /// <param name="gameContext">The game context.</param>
    /// <param name="mapInitializer">The map initializer.</param>
    public BattlegroundContext(MiniGameMapKey key, BattlegroundDefinition definition, IGameContext gameContext, IMapInitializer mapInitializer)
        : base(key, definition, gameContext, mapInitializer)
    {
        this._context = gameContext;
        this.Match = new AltarOfSpiritsMatch(definition.Format);
        this._captures = new (BattlegroundTeam?, int)[definition.Format.AltarCount];
        this._statues = new NonPlayerCharacter?[definition.Format.AltarCount];
        this._altarEffects = new CrywolfEffectDisplay?[definition.Format.AltarCount];
    }

    /// <summary>
    /// Gets the scoring of the match.
    /// </summary>
    public AltarOfSpiritsMatch Match { get; }

    /// <inheritdoc />
    public override bool AllowPlayerKilling => true;

    /// <inheritdoc />
    protected override int MinimumPlayerCount => 2;

    /// <summary>
    /// Gets the team of a player.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <returns>The team, or <c>null</c> if the player is in no team.</returns>
    public BattlegroundTeam? GetTeam(Player player) => this._teams.TryGetValue(player, out var team) ? team : null;

    /// <inheritdoc />
    public override bool IsPlayerAttackAllowed(Player attacker, Player target)
        => this.IsEventRunning
           && this.GetTeam(attacker) is { } attackerTeam
           && this.GetTeam(target) is { } targetTeam
           && attackerTeam != targetTeam;

    /// <inheritdoc />
    public override ExitGate? GetSpawnGate(Player player)
    {
        if (!player.IsConnected)
        {
            // Logging out during the event: the character is saved in Devias, not on the event field.
            return this.GetDeviasGate();
        }

        if (this.GetTeam(player) is not { } team)
        {
            return null;
        }

        // A random free place of the team, so that a respawn does not always land on the same tile.
        var places = StartPlaces(team);
        var place = places[Rand.NextInt(0, places.Count)];
        return new ExitGate
        {
            Map = this.Map.Definition,
            X1 = place.X,
            X2 = place.X,
            Y1 = place.Y,
            Y2 = place.Y,
        };
    }

    /// <inheritdoc />
    public override bool AllowsMuHelper => false; // no auto play against other players during the PvP event

    /// <inheritdoc />
    public override TimeSpan RespawnDelay => TimeSpan.FromSeconds(RespawnSeconds);

    /// <summary>
    /// Gets the strength of a player for the fair split into teams: resets first, then the level plus master level.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <returns>The strength.</returns>
    private static long GetStrength(Player player)
    {
        var attributes = player.Attributes;
        return (long)((attributes?[Stats.Resets] ?? 0) * 10000) + (long)(attributes?[Stats.TotalLevel] ?? 0);
    }

    /// <summary>
    /// Gets the free places of a team's starting area, measured in the game: the band row next to the middle
    /// notch (x 55 to 69) and the three rows of the notch (x 61 to 63) - 15 + 9 = 24 places per side.
    /// </summary>
    /// <param name="team">The team.</param>
    /// <returns>The places.</returns>
    private static IReadOnlyList<Point> StartPlaces(BattlegroundTeam team)
    {
        var places = new List<Point>();
        var rowY = team == BattlegroundTeam.Red ? 142 : 179;
        for (var x = 55; x <= 69; x++)
        {
            places.Add(new Point((byte)x, (byte)rowY));
        }

        var notchStart = team == BattlegroundTeam.Red ? 139 : 180;
        for (var y = notchStart; y < notchStart + 3; y++)
        {
            for (var x = 61; x <= 63; x++)
            {
                places.Add(new Point((byte)x, (byte)y));
            }
        }

        return places;
    }

    /// <summary>
    /// Ends the match now, for example by a game master.
    /// </summary>
    public void Stop() => this.FinishEvent();

    /// <inheritdoc />
    protected override async ValueTask OnGameStartAsync(ICollection<Player> players)
    {
        if (players.Count < this.MinimumPlayerCount)
        {
            this.FinishEvent();
            return;
        }

        // Fair teams: by resets first, then by level (with master level).
        var (red, blue) = BattlegroundTeamSplitter.Split(players, GetStrength, Random.Shared);
        foreach (var (team, members) in new[] { (BattlegroundTeam.Red, red), (BattlegroundTeam.Blue, blue) })
        {
            // Everybody gets an own place of the starting area (24 places per side).
            var places = StartPlaces(team).OrderBy(_ => Rand.NextInt(0, int.MaxValue)).ToList();
            for (var i = 0; i < members.Count; i++)
            {
                var player = members[i];
                this._teams[player] = team;
                if (player.Party is { } party)
                {
                    // No parties during the event: party members can't hit each other.
                    await party.KickMySelfAsync(player).ConfigureAwait(false);
                }

                if (player.Attributes?[Stats.IsMuHelperActive] > 0)
                {
                    // No auto play against other players: turn the MU Helper off for anyone who had it running.
                    await player.MuHelper.StopAsync().ConfigureAwait(false);
                    await player.ShowBlueMessageAsync("The MU Helper is off during the Arena PvP event.").ConfigureAwait(false);
                }

                await player.MoveAsync(places[i % places.Count]).ConfigureAwait(false);
                await player.ShowBlueMessageAsync($"Your team: {team}").ConfigureAwait(false);
            }
        }

        // Tell the clients the arena PvP event is on, so they can attack without holding Ctrl.
        await this.SetArenaPvpClientStateAsync(true).ConfigureAwait(false);

        for (var i = 0; i < this.Match.Format.AltarCount; i++)
        {
            await this.SpawnStatueAsync(i, AltarPositions[i], StatueNumbers[i]).ConfigureAwait(false);
        }

        await base.OnGameStartAsync(players).ConfigureAwait(false);
        await this.AnnounceAsync($"Arena PvP event started! First to {this.Match.Format.WinningScore} points wins.").ConfigureAwait(false);
        await this._context.SendGlobalNotificationAsync($"[Arena] PvP event has begun with {this._teams.Count} players. First team to {this.Match.Format.WinningScore} points wins!").ConfigureAwait(false);
        _ = Task.Run(() => this.RunMatchAsync(this.GameEndedToken), this.GameEndedToken);
    }

    /// <inheritdoc />
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Usage", "VSTHRD100:Avoid async void methods", Justification = "Catching all Exceptions.")]
    protected override async void OnPlayerDied(object? sender, DeathInformation e)
    {
        base.OnPlayerDied(sender, e);
        try
        {
            if (sender is Player respawning && this.GetTeam(respawning) is not null)
            {
                await respawning.ShowBlueMessageAsync($"You respawn at your base in {RespawnSeconds} seconds.").ConfigureAwait(false);
            }

            if (sender is Player dead
                && this.GetTeam(dead) is { } deadTeam
                && dead.CurrentMap?.GetObject(e.KillerId) is Player killer
                && this.GetTeam(killer) is { } killerTeam
                && killerTeam != deadTeam
                && this.Match.RegisterKill(killerTeam) is var points and > 0)
            {
                await this.AnnounceAsync($"{killerTeam} +{points}: {killer.Name} killed {dead.Name}. {this.ScoreText()}").ConfigureAwait(false);
            }
        }
        catch (Exception ex)
        {
            this.Logger.LogError(ex, "Unexpected error while counting a battleground kill.");
        }
    }

    /// <inheritdoc />
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Usage", "VSTHRD100:Avoid async void methods", Justification = "Catching all Exceptions.")]
    protected override async void OnMonsterDied(object? sender, DeathInformation e)
    {
        base.OnMonsterDied(sender, e);
        try
        {
            if (sender is not Monster monster || !ReferenceEquals(monster, this._boss))
            {
                return;
            }

            this._boss = null;
            this._nextBossAt = this.Match.Elapsed + BossInterval;

            // The points go to the team which did more damage to the boss; on a tie to the team of the killer.
            BattlegroundTeam? team = null;
            lock (this._bossLock)
            {
                this._bossDamage.TryGetValue(BattlegroundTeam.Blue, out var blueDamage);
                this._bossDamage.TryGetValue(BattlegroundTeam.Red, out var redDamage);
                if (blueDamage != redDamage)
                {
                    team = blueDamage > redDamage ? BattlegroundTeam.Blue : BattlegroundTeam.Red;
                }
            }

            if (team is null && monster.CurrentMap?.GetObject(e.KillerId) is Player killer)
            {
                team = this.GetTeam(killer);
            }

            if (team is { } winner && this.Match.RegisterBossKill(winner) is var points and > 0)
            {
                await this.AnnounceAsync($"{winner} did the most damage to the statue: +{points}. {this.ScoreText()}").ConfigureAwait(false);
            }
        }
        catch (Exception ex)
        {
            this.Logger.LogError(ex, "Unexpected error while counting a battleground boss kill.");
        }
    }

    /// <inheritdoc />
    protected override async ValueTask OnObjectRemovedFromMapAsync((GameMap Map, ILocateable Object) args)
    {
        if (args.Object is Player player)
        {
            this._teams.TryRemove(player, out _);
        }

        await base.OnObjectRemovedFromMapAsync(args).ConfigureAwait(false);

        // Without opponents there is no match anymore.
        if (args.Object is Player && this.IsEventRunning && this._teams.Values.Distinct().Count() < 2)
        {
            this.FinishEvent();
        }
    }

    /// <inheritdoc />
    protected override async ValueTask GameEndedAsync(ICollection<Player> finishers)
    {
        this.Match.FinishNow();
        await this.SetArenaPvpClientStateAsync(false).ConfigureAwait(false);
        var winner = this.Match.Winner;
        var result = winner is { } w ? $"{w} team wins!" : "It's a draw.";
        await this.AnnounceAsync($"{result} {this.ScoreText()}").ConfigureAwait(false);
        await this._context.SendGlobalNotificationAsync($"[Arena] PvP event is over. {result} {this.ScoreText()}").ConfigureAwait(false);

        if (winner is { } winningTeam)
        {
            await this.GiveWinnerRewardAsync(winningTeam).ConfigureAwait(false);
        }

        await base.GameEndedAsync(finishers).ConfigureAwait(false);
    }

    /// <summary>
    /// Gives every player of the winning team who is still here one of each jewel, straight into the Jewel Bank.
    /// </summary>
    /// <param name="winningTeam">The winning team.</param>
    private async ValueTask GiveWinnerRewardAsync(BattlegroundTeam winningTeam)
    {
        // The ten jewels and refining stones (kind codes 1 to JewelCount).
        var jewels = JewelBankKinds.All.Where(kind => kind.Code >= 1 && kind.Code <= JewelBankKinds.JewelCount).ToList();
        foreach (var (player, team) in this._teams)
        {
            if (team != winningTeam)
            {
                continue;
            }

            try
            {
                if (JewelBankService.GetIdentity(player) is not { } who
                    || JewelBankService.Create(player) is not { } service)
                {
                    await player.ShowBlueMessageAsync("You won, but the reward could not be given.").ConfigureAwait(false);
                    continue;
                }

                var given = 0;
                foreach (var kind in jewels)
                {
                    if (await service.CreditPickupAsync(who.AccountId, who.CharacterId, kind.Code, 1).ConfigureAwait(false) is { } newCount)
                    {
                        given++;
                        try
                        {
                            await player.InvokeViewPlugInAsync<IJewelBankPickupPlugIn>(p => p.JewelBankPickupAsync(kind.Code, 1, (ulong)newCount)).ConfigureAwait(false);
                        }
                        catch (Exception ex)
                        {
                            this.Logger.LogWarning(ex, "Arena PvP reward of {Player} is in the Jewel Bank, but the client could not be notified.", player);
                        }
                    }
                }

                await player.ShowBlueMessageAsync($"You won! {given} jewels went into your Jewel Bank.").ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                this.Logger.LogError(ex, "The Arena PvP reward of {Player} could not be put into the Jewel Bank.", player);
            }
        }
    }

    private static bool IsNear(Player player, Point position, int radius)
        => Math.Abs(player.Position.X - position.X) <= radius && Math.Abs(player.Position.Y - position.Y) <= radius;

    private static void Heal(Player player)
    {
        if (player.Attributes is not { } attributes)
        {
            return;
        }

        attributes[Stats.CurrentHealth] = Math.Min(attributes[Stats.MaximumHealth], attributes[Stats.CurrentHealth] + (attributes[Stats.MaximumHealth] * BaseHealPortion));
        attributes[Stats.CurrentShield] = Math.Min(attributes[Stats.MaximumShield], attributes[Stats.CurrentShield] + (attributes[Stats.MaximumShield] * BaseHealPortion));
        attributes[Stats.CurrentMana] = Math.Min(attributes[Stats.MaximumMana], attributes[Stats.CurrentMana] + (attributes[Stats.MaximumMana] * BaseHealPortion));
    }

    private string ScoreText()
        => $"Red {this.Match.GetScore(BattlegroundTeam.Red)} : {this.Match.GetScore(BattlegroundTeam.Blue)} Blue";

    private ValueTask AnnounceAsync(string message)
        => this.ForEachPlayerAsync(player => player.InvokeViewPlugInAsync<IShowMessagePlugIn>(p => p.ShowMessageAsync(message, MessageType.GoldenCenter)).AsTask());

    private async Task RunMatchAsync(CancellationToken cancellationToken)
    {
        try
        {
            var clock = Stopwatch.StartNew();
            var seconds = 0;
            using var timer = new PeriodicTimer(TimeSpan.FromSeconds(1));
            while (await timer.WaitForNextTickAsync(cancellationToken).ConfigureAwait(false))
            {
                seconds++;
                await this.UpdateAltarsAsync().ConfigureAwait(false);
                this.Match.Advance(clock.Elapsed, this._boss is null);

                if (seconds % 3 == 0)
                {
                    foreach (var (player, team) in this._teams)
                    {
                        if (player.IsAlive && IsNear(player, team == BattlegroundTeam.Red ? RedBase : BlueBase, BaseRadius))
                        {
                            Heal(player);
                        }
                    }
                }

                if (this._boss is null && this.Match.Elapsed >= this._nextBossAt)
                {
                    await this.SpawnBossAsync().ConfigureAwait(false);
                }

                if (seconds % 15 == 0)
                {
                    await this.AnnounceAsync(this.ScoreText()).ConfigureAwait(false);
                }

                if (this.Match.IsFinished)
                {
                    this.FinishEvent();
                    return;
                }
            }
        }
        catch (OperationCanceledException)
        {
            // The match ended.
        }
        catch (Exception ex)
        {
            this.Logger.LogError(ex, "Unexpected error in the battleground match loop.");
        }
    }

    private async ValueTask UpdateAltarsAsync()
    {
        for (var i = 0; i < this._captures.Length; i++)
        {
            if (this._boss is not null)
            {
                // The altars can't be taken while the statue stands.
                this._captures[i] = default;
                continue;
            }

            var present = this._teams
                .Where(entry => entry.Key.IsAlive && IsNear(entry.Key, AltarPositions[i], AltarRadius))
                .Select(entry => entry.Value)
                .Distinct()
                .ToList();

            var owner = this.Match.GetAltarOwner(i);
            BattlegroundTeam? capturing = null;

            // Contested or empty altars keep their owner.
            if (present.Count != 1 || owner == present[0])
            {
                this._captures[i] = default;
            }
            else
            {
                capturing = present[0];
                var seconds = this._captures[i].Team == present[0] ? this._captures[i].Seconds + 1 : 1;
                this._captures[i] = (present[0], seconds);
                if (seconds >= CaptureSeconds)
                {
                    this.Match.SetAltarOwner(i, present[0]);
                    owner = present[0];
                    capturing = null;
                    this._captures[i] = default;
                    await this.AnnounceAsync($"{present[0]} captured altar {i + 1}!").ConfigureAwait(false);
                }
            }

            await this.UpdateAltarEffectAsync(i, owner, capturing).ConfigureAwait(false);
        }
    }

    /// <summary>
    /// Colours the spot on the ground at the altar: red while the red team owns it, blue while the blue team owns it,
    /// yellow while a team is standing on it and capturing it, and nothing while it is free. It reuses the
    /// Crywolf altar effects (the client draws the spot on the arena map while the event runs).
    /// </summary>
    private async ValueTask UpdateAltarEffectAsync(int altarIndex, BattlegroundTeam? owner, BattlegroundTeam? capturing)
    {
        if (this._altarEffects[altarIndex] is not { } display)
        {
            return;
        }

        display.Effect = capturing is not null
            ? CrywolfEffect.AltarAttempt
            : owner switch
            {
                BattlegroundTeam.Red => CrywolfEffect.AltarDisabled,
                BattlegroundTeam.Blue => CrywolfEffect.AltarEnabled,
                _ => null,
            };
        await display.UpdateAsync().ConfigureAwait(false);
    }

    /// <inheritdoc />
    protected override async ValueTask MovePlayerOutAsync(Player player)
    {
        if (this.GetDeviasGate() is { } gate)
        {
            await player.WarpToAsync(gate).ConfigureAwait(false);
            return;
        }

        await base.MovePlayerOutAsync(player).ConfigureAwait(false);
    }

    private ExitGate? GetDeviasGate()
        => this._context.Configuration.Maps.FirstOrDefault(m => m.Number == DeviasMapNumber)?.GetSafezoneGate();

    /// <summary>
    /// Tells every player in the event that the arena PvP event is on or off, so their client lets
    /// them attack other players on the arena map without holding Ctrl while it runs.
    /// </summary>
    private async ValueTask SetArenaPvpClientStateAsync(bool enabled)
    {
        foreach (var player in this._teams.Keys)
        {
            try
            {
                await player.InvokeViewPlugInAsync<IMapEventStateUpdatePlugIn>(p => p.UpdateStateAsync(enabled, MapEventType.ArenaPvp)).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                this.Logger.LogWarning(ex, "Could not tell {Player} about the arena PvP event state.", player);
            }
        }
    }

    private async ValueTask SpawnStatueAsync(int altarIndex, Point position, short statueNumber)
    {
        if (this._context.Configuration.Monsters.FirstOrDefault(m => m.Number == statueNumber) is not { } definition)
        {
            return;
        }

        var statue = new NonPlayerCharacter(CreateArea(definition, position, StatueDirection), definition, this.Map);
        statue.Initialize();
        await this.Map.AddAsync(statue).ConfigureAwait(false);
        statue.OnSpawn();
        this._statues[altarIndex] = statue;
        this._altarEffects[altarIndex] = new CrywolfEffectDisplay(statue);
    }

    /// <summary>
    /// Adds the damage a player did to the boss to the damage of his team.
    /// </summary>
    /// <param name="target">The attacked object.</param>
    /// <param name="attacker">The attacking player.</param>
    /// <param name="damage">The damage.</param>
    public void RecordBossDamage(IAttackable target, Player attacker, uint damage)
    {
        if (!ReferenceEquals(target, this._boss) || this.GetTeam(attacker) is not { } team)
        {
            return;
        }

        lock (this._bossLock)
        {
            this._bossDamage[team] = this._bossDamage.GetValueOrDefault(team) + damage;
        }
    }

    private async ValueTask SpawnBossAsync()
    {
        if (this._context.Configuration.Monsters.FirstOrDefault(m => m.Number == BossNumber) is not { } definition)
        {
            return;
        }

        var intelligence = new StationaryBossIntelligence();

        // Each time the boss comes back, it has twice the health of the time before.
        var area = CreateArea(definition, BossPosition, StatueDirection);
        this._bossSpawns++;
        area.MaximumHealthOverride = (int)Math.Min(int.MaxValue / 2f, BossBaseHealth * (1 << Math.Min(this._bossSpawns - 1, 10)));
        lock (this._bossLock)
        {
            this._bossDamage.Clear();
        }

        var boss = new Monster(area, definition, this.Map, this._context.DropGenerator, intelligence, this._context.PlugInManager, this._context.PathFinderPool);
        intelligence.Npc = boss;
        boss.Initialize();

        // The statue of the definition has a very high defense, which would make the fight impossible.
        boss.Attributes.AddElement(new ConstantElement(BossDefenseFactor, AggregateType.Multiplicate), Stats.DefenseBase);
        this._boss = boss;
        await this.Map.AddAsync(boss).ConfigureAwait(false);
        boss.OnSpawn();

        // While the statue stands, all altars are off: they belong to nobody and can't be taken.
        // When it is destroyed, the teams have to take the altars again.
        for (var i = 0; i < this._captures.Length; i++)
        {
            this.Match.SetAltarOwner(i, null);
            this._captures[i] = default;
            await this.UpdateAltarEffectAsync(i, null, null).ConfigureAwait(false);
        }

        await this.AnnounceAsync($"A statue appeared! Health: {area.MaximumHealthOverride}. The altars are off until it is destroyed.").ConfigureAwait(false);
    }

    /// <summary>
    /// The boss stands still and neither walks nor attacks; it only has to be killed.
    /// </summary>
    private sealed class StationaryBossIntelligence : PassiveMonsterIntelligence
    {
        /// <inheritdoc />
        protected override ValueTask TickWithoutTargetAsync() => ValueTask.CompletedTask;
    }

    private static MonsterSpawnArea CreateArea(MonsterDefinition definition, Point position, Direction direction = Direction.Undefined) => new()
    {
        MonsterDefinition = definition,
        SpawnTrigger = SpawnTrigger.ManuallyForEvent,
        Quantity = 1,
        Direction = direction,
        X1 = position.X,
        X2 = position.X,
        Y1 = position.Y,
        Y2 = position.Y,
    };
}

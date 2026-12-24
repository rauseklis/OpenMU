// <copyright file="KillAllInvasionPlugInBase.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.InvasionEvents;

using System.Runtime.CompilerServices;
using System.Threading;
using Microsoft.Extensions.Logging;
using MUnique.OpenMU.AttributeSystem;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.GameLogic.NPC;
using MUnique.OpenMU.GameLogic.PlugIns.PeriodicTasks;
using MUnique.OpenMU.Interfaces;
using MUnique.OpenMU.Pathfinding;
using MUnique.OpenMU.Persistence.CashShop;

/// <summary>
/// Base of an invasion whose monsters spawn at random places of their maps which can be reached on foot from the town
/// or from an arrival gate, but not inside the configured forbidden zones. Killed monsters don't come back. The event ends
/// after its duration or as soon as all its monsters are killed. The killer of a monster can get Goblin Points.
/// A game master can start and stop it on the game server where the command is typed.
/// </summary>
/// <typeparam name="TConfiguration">The type of the configuration.</typeparam>
public abstract class KillAllInvasionPlugInBase<TConfiguration> : BaseInvasionPlugIn<TConfiguration>
    where TConfiguration : KillAllInvasionConfiguration
{
    private readonly ConditionalWeakTable<GameMap, Point[]> _spawnPoints = new();

    /// <summary>
    /// Gets the name of the event for the log, e.g. "Sea Worm invasion".
    /// </summary>
    protected abstract string EventName { get; }

    /// <summary>
    /// Gets the configuration which is used when none is set.
    /// </summary>
    protected abstract TConfiguration DefaultConfiguration { get; }

    /// <inheritdoc />
    /// <remarks>The announcement names all maps of the first configured monster, i.e. all maps of the event.</remarks>
    protected override ushort? AnnouncedMonsterId => (this.Configuration ?? this.DefaultConfiguration).Mobs.FirstOrDefault()?.MonsterId;

    /// <summary>
    /// Determines whether the event may run on the specified game context (game server).
    /// </summary>
    /// <param name="gameContext">The game context.</param>
    /// <returns><c>true</c> if the event is enabled on this game server.</returns>
    public bool IsEnabledOn(IGameContext gameContext)
    {
        var serverIds = (this.Configuration ?? this.DefaultConfiguration).GameServerIds;
        return serverIds.Count == 0
               || gameContext is not IGameServerContext serverContext
               || serverIds.Contains(serverContext.Id);
    }

    /// <summary>
    /// Determines whether the event is currently announced or running on the specified game context.
    /// </summary>
    /// <param name="gameContext">The game context.</param>
    /// <returns><c>true</c> if the event is active.</returns>
    public bool IsRunning(IGameContext gameContext)
        => this.GetStateByGameContext(gameContext).State != PeriodicTaskState.NotStarted;

    /// <summary>
    /// Starts the event on the specified game context (game server) on the next periodic check (about one second),
    /// as requested by a game master. Other game servers are not affected.
    /// </summary>
    /// <param name="gameContext">The game context of the game server on which the event should start.</param>
    public void StartByGameMaster(IGameContext gameContext)
    {
        var state = (KillAllInvasionState)this.GetStateByGameContext(gameContext);
        state.IsStartRequested = true;
        state.NextRunUtc = DateTime.UtcNow;
    }

    /// <summary>
    /// Ends the event on the specified game context (game server) on the next periodic check (about one second),
    /// as requested by a game master. The remaining monsters disappear.
    /// </summary>
    /// <param name="gameContext">The game context of the game server on which the event should end.</param>
    /// <returns><c>true</c> if the event was announced or running and is now ending.</returns>
    public bool StopByGameMaster(IGameContext gameContext)
    {
        var state = (KillAllInvasionState)this.GetStateByGameContext(gameContext);
        if (state.State == PeriodicTaskState.NotStarted)
        {
            return false;
        }

        state.IsStopRequested = true;
        state.NextRunUtc = DateTime.UtcNow;
        return true;
    }

    /// <summary>
    /// Finds the tiles on which the event monsters may spawn: walkable, outside the safezone, reachable on foot
    /// from the town (safezone) or from an arrival gate, and not inside one of the forbidden zones of the map.
    /// </summary>
    /// <param name="terrain">The terrain of the map.</param>
    /// <param name="mapId">The map id.</param>
    /// <param name="zones">The forbidden zones (of all maps).</param>
    /// <param name="arrivalTiles">Additional start tiles, e.g. the tiles of the gates at which players arrive on the map.</param>
    /// <returns>The spawn tiles.</returns>
    internal static Point[] FindSpawnPoints(GameMapTerrain terrain, ushort mapId, IEnumerable<SpawnForbiddenZone> zones, IEnumerable<Point>? arrivalTiles = null)
    {
        var startTiles = DarkInvasionSpawnPoints.GetSafezoneTiles(terrain);
        if (arrivalTiles is not null)
        {
            startTiles.AddRange(arrivalTiles);
        }

        return DarkInvasionSpawnPoints.Find(terrain, startTiles, 0, BuildForbiddenMask(mapId, zones));
    }

    /// <summary>
    /// Gets the tiles on which the event monsters may spawn on the specified map, see <see cref="FindSpawnPoints"/>.
    /// </summary>
    /// <param name="gameMap">The game map.</param>
    /// <returns>The spawn tiles.</returns>
    internal Point[] GetSpawnPoints(GameMap gameMap)
    {
        if (this._spawnPoints.TryGetValue(gameMap, out var cached))
        {
            return cached;
        }

        var points = FindSpawnPoints(
            gameMap.Terrain,
            gameMap.MapId,
            this.Configuration?.ForbiddenSpawnZones ?? [],
            DarkInvasionSpawnPoints.GetEntranceTiles(gameMap.Definition));
        this._spawnPoints.AddOrUpdate(gameMap, points);
        return points;
    }

    /// <inheritdoc />
    protected override Point? GetRandomSpawnCoordinate(GameMap gameMap)
    {
        var points = this.GetSpawnPoints(gameMap);
        return points.Length > 0
            ? points[Random.Shared.Next(points.Length)]
            : gameMap.Terrain.RandomCoordinateReachableFromSafezone;
    }

    /// <inheritdoc />
    protected override bool IsItTimeToStart(IGameContext gameContext)
        => this.IsEnabledOn(gameContext)
           && (((KillAllInvasionState)this.GetStateByGameContext(gameContext)).IsStartRequested || (this.Configuration ?? this.DefaultConfiguration).IsScheduledStart(gameContext));

    /// <inheritdoc />
    protected override bool IsPreviousEventStillRunning(InvasionGameServerState state)
        => !((KillAllInvasionState)state).IsStartRequested && base.IsPreviousEventStillRunning(state);

    /// <inheritdoc />
    protected override InvasionGameServerState CreateState(IGameContext gameContext) => new KillAllInvasionState(gameContext);

    /// <inheritdoc />
    protected override ValueTask OnPrepareEventAsync(InvasionGameServerState state)
    {
        var killAllState = (KillAllInvasionState)state;
        killAllState.IsStartRequested = false;
        killAllState.IsStopRequested = false;
        killAllState.AreAllKilled = false;
        return base.OnPrepareEventAsync(state);
    }

    /// <inheritdoc />
    protected override async ValueTask OnStartedAsync(InvasionGameServerState state)
    {
        var killAllState = (KillAllInvasionState)state;
        killAllState.ResetLiving();
        if (killAllState.IsStopRequested)
        {
            // A game master stopped it during the announcement: end it on the next check without monsters.
            state.NextRunUtc = DateTime.UtcNow;
            return;
        }

        await base.OnStartedAsync(state).ConfigureAwait(false);
    }

    /// <inheritdoc />
    protected override async ValueTask OnFinishedAsync(InvasionGameServerState state)
    {
        await base.OnFinishedAsync(state).ConfigureAwait(false);
        var killAllState = (KillAllInvasionState)state;
        killAllState.IsStopRequested = false;
        killAllState.AreAllKilled = false;
    }

    /// <inheritdoc />
    protected override LocalizedString GetEndMessage(InvasionGameServerState state, TConfiguration configuration)
        => ((KillAllInvasionState)state).AreAllKilled
            ? configuration.AllKilledMessage
            : base.GetEndMessage(state, configuration);

    /// <inheritdoc />
    protected override void OnMonsterInitializing(Monster monster, GameMap gameMap)
    {
        if (this.Configuration is not { } config
            || gameMap.ServerId is not { } serverId
            || !config.WeakerGameServerIds.Contains(serverId))
        {
            return;
        }

        var percentage = config.WeakerStrengthPercentage;
        if (percentage <= 0 || Math.Abs(percentage - 100) < 0.01f)
        {
            return;
        }

        // One element per monster; it lives as long as this event monster.
        var factor = new ConstantElement(percentage / 100f, AggregateType.Multiplicate);
        monster.Attributes.AddElement(factor, Stats.MaximumHealth);
        monster.Attributes.AddElement(factor, Stats.MinimumPhysBaseDmg);
        monster.Attributes.AddElement(factor, Stats.MaximumPhysBaseDmg);
        monster.Attributes.AddElement(factor, Stats.DefenseBase);
        monster.Attributes.AddElement(factor, Stats.AttackRatePvm);
        monster.Attributes.AddElement(factor, Stats.DefenseRatePvm);
    }

    /// <inheritdoc />
    protected override void OnMonsterCreated(Monster monster, InvasionGameServerState state)
    {
        var killAllState = (KillAllInvasionState)state;
        killAllState.AddLiving();
        var goblinPoints = this.Configuration?.GoblinPointsPerKill ?? 0;
        var gameMap = monster.CurrentMap;
        var eventName = this.EventName;

        void OnDied(object? sender, DeathInformation e)
        {
            monster.Died -= OnDied;
            var logger = killAllState.Context.LoggerFactory.CreateLogger(this.GetType());
            if (goblinPoints > 0 && FindKillingPlayer(gameMap, e) is { } killer)
            {
                _ = Task.Run(() => GiveGoblinPointsAsync(killer, goblinPoints, (string)monster.Definition.Designation, logger));
            }

            if (killAllState.RemoveLiving() == 0 && killAllState.State == PeriodicTaskState.Started)
            {
                // The periodic task finishes the event on its next check (within about a second).
                killAllState.AreAllKilled = true;
                killAllState.NextRunUtc = DateTime.UtcNow;
                logger.LogInformation("{EventName}: all monsters killed, the last one by {Killer}; ending the event.", eventName, e.KillerName);
            }
        }

        monster.Died += OnDied;
    }

    /// <summary>
    /// Finds the player who killed the monster: the attacker itself, or the owner of a summoned monster.
    /// </summary>
    /// <param name="gameMap">The map of the killed monster.</param>
    /// <param name="death">The death information.</param>
    /// <returns>The killing player, or <c>null</c>.</returns>
    private static Player? FindKillingPlayer(GameMap gameMap, DeathInformation death)
        => gameMap.GetObject(death.KillerId) switch
        {
            Player player => player,
            Monster { SummonedBy: { } owner } => owner,
            _ => null,
        };

    private static async Task GiveGoblinPointsAsync(Player killer, int goblinPoints, string monsterName, ILogger logger)
    {
        try
        {
            var repository = killer.GameContext.PersistenceContextProvider.CreateCashShopRepository();
            if (repository is null || killer.Account is not Persistence.IIdentifiable account)
            {
                return;
            }

            var credit = new CashShopBalance(GoblinPoints: goblinPoints);
            await repository.CreditAsync(account.Id, killer.GetGameServerId(), Guid.NewGuid(), credit, $"{monsterName} kill by {killer.Name}").ConfigureAwait(false);
            await killer.ShowBlueMessageAsync($"You got {goblinPoints} Goblin Points for the {monsterName}.").ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Could not give {GoblinPoints} Goblin Points to {Killer} for a {Monster}.", goblinPoints, killer.Name, monsterName);
        }
    }

    private static bool[,]? BuildForbiddenMask(ushort mapId, IEnumerable<SpawnForbiddenZone> zones)
    {
        var mapZones = zones.Where(z => z.MapId == mapId).ToList();
        if (mapZones.Count == 0)
        {
            return null;
        }

        const int mapSize = 256;
        var mask = new bool[mapSize, mapSize];
        foreach (var zone in mapZones)
        {
            for (int x = Math.Min(zone.X1, zone.X2); x <= Math.Max(zone.X1, zone.X2); x++)
            {
                for (int y = Math.Min(zone.Y1, zone.Y2); y <= Math.Max(zone.Y1, zone.Y2); y++)
                {
                    mask[x, y] = true;
                }
            }
        }

        return mask;
    }

    /// <summary>
    /// The state of the invasion, which counts its living monsters.
    /// </summary>
    private sealed class KillAllInvasionState : InvasionGameServerState
    {
        private int _living;

        private volatile bool _isStopRequested;

        private volatile bool _isStartRequested;

        private volatile bool _areAllKilled;

        public KillAllInvasionState(IGameContext context)
            : base(context)
        {
        }

        /// <summary>
        /// Gets or sets a value indicating whether a game master requested to end the event.
        /// </summary>
        public bool IsStopRequested
        {
            get => this._isStopRequested;
            set => this._isStopRequested = value;
        }

        /// <summary>
        /// Gets or sets a value indicating whether a game master requested to start the event on this game server.
        /// </summary>
        public bool IsStartRequested
        {
            get => this._isStartRequested;
            set => this._isStartRequested = value;
        }

        /// <summary>
        /// Gets or sets a value indicating whether the event ends because all its monsters were killed.
        /// </summary>
        public bool AreAllKilled
        {
            get => this._areAllKilled;
            set => this._areAllKilled = value;
        }

        public void ResetLiving() => Interlocked.Exchange(ref this._living, 0);

        public void AddLiving() => Interlocked.Increment(ref this._living);

        public int RemoveLiving() => Interlocked.Decrement(ref this._living);
    }
}

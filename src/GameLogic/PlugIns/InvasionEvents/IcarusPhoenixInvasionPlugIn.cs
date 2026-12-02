// <copyright file="IcarusPhoenixInvasionPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.InvasionEvents;

using System.Collections.Concurrent;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Runtime.InteropServices;
using System.Threading;
using Microsoft.Extensions.Logging;
using MUnique.OpenMU.AttributeSystem;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Configuration.Items;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.GameLogic.NPC;
using MUnique.OpenMU.GameLogic.PlugIns.PeriodicTasks;
using MUnique.OpenMU.GameLogic.Views;
using MUnique.OpenMU.GameLogic.Views.Inventory;
using MUnique.OpenMU.Interfaces;
using MUnique.OpenMU.Pathfinding;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// The daily Icarus invasion: an army of motionless fallen angels fills the end of the Icarus corridor.
/// When every angel is dead, a Dark Phoenix appears. Killing it hands out the Loch's Feathers
/// (the only source of this item): the top damage dealer gets one, the others are drawn by lot.
/// </summary>
[PlugIn]
[Display(Name = "Icarus Phoenix Invasion", Description = "Daily event on Icarus: fight through the fallen angels and kill the Phoenix to win Loch's Feather. GM commands: /startphoenix, /stopphoenix.")]
[Guid("7D3F9A12-5C48-4E6B-A1D7-92B4C0E83F56")]
public sealed class IcarusPhoenixInvasionPlugIn : BaseInvasionPlugIn<IcarusPhoenixInvasionConfiguration>, ISupportDefaultCustomConfiguration, IAttackableGotHitPlugIn, IMonsterItemDropPlugIn
{
    private const short DefaultBossNumber = 1121;

    private const short FirstAngelNumber = 1114;

    private const short LastAngelNumber = 1118;

    private const byte LochsFeatherGroup = 13;

    private const byte LochsFeatherNumber = 14;

    /// <inheritdoc />
    public object CreateDefaultConfig() => IcarusPhoenixInvasionConfiguration.Default;

    /// <summary>
    /// Determines whether the event may run on the specified game context (game server).
    /// </summary>
    /// <param name="gameContext">The game context.</param>
    /// <returns><c>true</c> if the event is enabled on this game server.</returns>
    public bool IsEnabledOn(IGameContext gameContext)
    {
        var serverIds = (this.Configuration ?? IcarusPhoenixInvasionConfiguration.Default).GameServerIds;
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
    /// Starts the event on the specified game server on the next periodic check (about one second),
    /// as requested by a game master. The battle begins a few seconds later, without the long announcement.
    /// </summary>
    /// <param name="gameContext">The game context of the game server.</param>
    public void StartByGameMaster(IGameContext gameContext)
    {
        var state = (IcarusPhoenixState)this.GetStateByGameContext(gameContext);
        state.IsStartRequested = true;
        state.NextRunUtc = DateTime.UtcNow;
    }

    /// <summary>
    /// Ends the event on the specified game server on the next periodic check (about one second),
    /// as requested by a game master. Nobody gets a feather.
    /// </summary>
    /// <param name="gameContext">The game context of the game server.</param>
    /// <returns><c>true</c> if the event was announced or running and is now ending.</returns>
    public bool StopByGameMaster(IGameContext gameContext)
    {
        var state = (IcarusPhoenixState)this.GetStateByGameContext(gameContext);
        if (state.State == PeriodicTaskState.NotStarted)
        {
            return false;
        }

        state.IsStopRequested = true;
        state.NextRunUtc = DateTime.UtcNow;
        return true;
    }

    /// <inheritdoc />
    public override async ValueTask ExecuteTaskAsync(GameContext gameContext)
    {
        if (this.IsEnabledOn(gameContext)
            && this.Configuration is { } config
            && this.GetStateByGameContext(gameContext) is IcarusPhoenixState state
            && state.State == PeriodicTaskState.Prepared
            && !state.IsOneMinuteWarningSent
            && state.NextRunUtc - DateTime.UtcNow <= TimeSpan.FromMinutes(1))
        {
            state.IsOneMinuteWarningSent = true;
            await this.BroadcastAsync(state, config.OneMinuteMessage).ConfigureAwait(false);
        }

        await base.ExecuteTaskAsync(gameContext).ConfigureAwait(false);
    }

    private short BossNumber => this.Configuration?.BossMonsterNumber ?? DefaultBossNumber;

    /// <inheritdoc />
    public void AttackableGotHit(IAttackable attackable, IAttacker attacker, HitInfo hitInfo)
    {
        if (attackable is not Monster monster || monster.Definition.Number != this.BossNumber)
        {
            return;
        }

        var player = attacker as Player ?? (attacker as Monster)?.SummonedBy;
        if (player is null || this.GetStateByGameContext(player.GameContext) is not IcarusPhoenixState state || state.Phoenix != monster)
        {
            return;
        }

        state.AddDamage(player, hitInfo.HealthDamage);
    }

    /// <inheritdoc />
    /// <remarks>The event Phoenix drops nothing by itself: the feathers are handed out by the event.</remarks>
    public void ItemDropping(AttackableNpcBase monster, Player killer, Item item, CancelEventArgs eventArgs)
    {
        if (monster is Monster phoenix
            && phoenix.Definition.Number == this.BossNumber
            && this.GetStateByGameContext(killer.GameContext) is IcarusPhoenixState state
            && state.Phoenix == phoenix)
        {
            eventArgs.Cancel = true;
        }
    }

    /// <summary>
    /// Gets Latvia's time zone with the European rules (UTC+2, UTC+3 from the last Sunday of March, 01:00 UTC,
    /// to the last Sunday of October, 01:00 UTC), for systems which have no time zone data.
    /// </summary>
    internal static TimeZoneInfo BuiltInRigaTimeZone { get; } = CreateRigaTimeZone();

    /// <summary>
    /// Determines whether the battle announcement is due at the given time.
    /// </summary>
    /// <param name="configuration">The configuration.</param>
    /// <param name="utcNow">The current time.</param>
    /// <param name="fallbackTimeZone">The time zone which is used when the configured one is unknown.</param>
    /// <returns><c>true</c> if the announcement (the battle time minus the pre-start delay) is within the last five seconds.</returns>
    internal static bool IsTimeToStart(IcarusPhoenixInvasionConfiguration configuration, DateTime utcNow, TimeZoneInfo fallbackTimeZone)
    {
        var nowLocal = TimeOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(utcNow, ResolveTimeZone(configuration.TimeZoneId, fallbackTimeZone)));
        var earlier = nowLocal.Add(TimeSpan.FromSeconds(-5));
        return configuration.Timetable.Any(time => time.Add(-configuration.PreStartMessageDelay).IsBetween(earlier, nowLocal));
    }

    /// <inheritdoc />
    protected override bool IsItTimeToStart(IGameContext gameContext)
    {
        if (!this.IsEnabledOn(gameContext))
        {
            return false;
        }

        var state = (IcarusPhoenixState)this.GetStateByGameContext(gameContext);
        return state.IsStartRequested
               || (this.Configuration is { } config && IsTimeToStart(config, DateTime.UtcNow, gameContext.ServerTimeZone));
    }

    /// <inheritdoc />
    protected override bool IsPreviousEventStillRunning(InvasionGameServerState state)
        => !((IcarusPhoenixState)state).IsStartRequested && base.IsPreviousEventStillRunning(state);

    /// <inheritdoc />
    protected override InvasionGameServerState CreateState(IGameContext gameContext) => new IcarusPhoenixState(gameContext);

    /// <inheritdoc />
    protected override ValueTask OnPrepareEventAsync(InvasionGameServerState state)
    {
        var phoenixState = (IcarusPhoenixState)state;
        var config = this.Configuration;
        phoenixState.ResetRun();
        if (config is null)
        {
            return ValueTask.CompletedTask;
        }

        state.RegisterMap(config.MapId);
        state.SetAnnouncedMaps([config.MapId]);
        if (phoenixState.IsStartRequested)
        {
            // A game master started it: no long announcement.
            phoenixState.IsStartRequested = false;
            phoenixState.IsOneMinuteWarningSent = true;
            state.NextRunUtc = DateTime.UtcNow.AddSeconds(3);
        }

        return ValueTask.CompletedTask;
    }

    /// <inheritdoc />
    protected override async ValueTask OnStartedAsync(InvasionGameServerState state)
    {
        var phoenixState = (IcarusPhoenixState)state;
        var config = this.Configuration;
        if (config is null)
        {
            return;
        }

        if (phoenixState.IsStopRequested)
        {
            state.NextRunUtc = DateTime.UtcNow;
            return;
        }

        var map = await state.Context.GetMapAsync(config.MapId).ConfigureAwait(false);
        if (map is null)
        {
            state.Context.LoggerFactory.CreateLogger<IcarusPhoenixInvasionPlugIn>().LogWarning("Icarus Phoenix invasion: map {Map} isn't available on this server; ending the event.", config.MapId);
            state.NextRunUtc = DateTime.UtcNow;
            return;
        }

        await this.BroadcastAsync(state, config.BattleMessage).ConfigureAwait(false);
        await ClearNormalMonstersAsync((IcarusPhoenixState)state, map, config).ConfigureAwait(false);
        await this.SpawnArmyAsync(state, map, config).ConfigureAwait(false);
    }

    /// <inheritdoc />
    protected override async ValueTask OnFinishedAsync(InvasionGameServerState state)
    {
        var phoenixState = (IcarusPhoenixState)state;
        var config = this.Configuration;
        if (config is not null && phoenixState.IsPhoenixKilled && !phoenixState.IsStopRequested && phoenixState.TryStartPayout())
        {
            try
            {
                await this.PayOutAsync(phoenixState, config).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                state.Context.LoggerFactory.CreateLogger<IcarusPhoenixInvasionPlugIn>().LogError(ex, "Icarus Phoenix invasion: paying out the feathers failed.");
            }
        }

        await base.OnFinishedAsync(state).ConfigureAwait(false);
        await RestoreNormalMonstersAsync(phoenixState).ConfigureAwait(false);
        phoenixState.ResetRun();
    }

    /// <inheritdoc />
    protected override LocalizedString GetEndMessage(InvasionGameServerState state, IcarusPhoenixInvasionConfiguration configuration)
        => ((IcarusPhoenixState)state).IsPhoenixKilled ? string.Empty : base.GetEndMessage(state, configuration);

    /// <inheritdoc />
    protected override void OnMonsterInitializing(Monster monster, GameMap gameMap)
    {
        if (this.Configuration is not { } config)
        {
            return;
        }

        // The monsters never walk (frozen monsters still attack what is in range), and they have the event stats.
        monster.Attributes.AddElement(new ConstantElement(1, AggregateType.AddRaw), Stats.IsFrozen);
        if (monster.Definition.Number == config.BossMonsterNumber)
        {
            SetStat(monster, Stats.MaximumHealth, config.PhoenixHealth);
            SetStat(monster, Stats.MinimumPhysBaseDmg, config.PhoenixMinimumDamage);
            SetStat(monster, Stats.MaximumPhysBaseDmg, config.PhoenixMaximumDamage);
            SetStat(monster, Stats.DefenseBase, config.PhoenixDefense);
        }
        else
        {
            SetStat(monster, Stats.MaximumHealth, config.AngelHealth);
            SetStat(monster, Stats.MinimumPhysBaseDmg, config.AngelMinimumDamage);
            SetStat(monster, Stats.MaximumPhysBaseDmg, config.AngelMaximumDamage);
            SetStat(monster, Stats.DefenseBase, config.AngelDefense);
        }
    }

    /// <summary>
    /// Takes the normal monsters (the normal Dark Phoenix and the ordinary Icarus monsters) out of the army area,
    /// so that they don't stand in between the angels. They are put back when the event ends.
    /// </summary>
    private static async ValueTask ClearNormalMonstersAsync(IcarusPhoenixState state, GameMap map, IcarusPhoenixInvasionConfiguration config)
    {
        var candidates = map.GetAttackablesInRange(new Point(128, 128), 255).OfType<Monster>().ToList();
        foreach (var monster in candidates)
        {
            var position = monster.Position;
            if (monster.SpawnArea.SpawnTrigger != SpawnTrigger.Automatic
                || !monster.IsAlive
                || position.X < config.AreaX1 || position.X > config.AreaX2
                || position.Y < config.AreaY1 || position.Y > config.AreaY2)
            {
                continue;
            }

            await map.RemoveAsync(monster).ConfigureAwait(false);
            state.RemovedNormalMonsters.Add(monster);
        }
    }

    private static async ValueTask RestoreNormalMonstersAsync(IcarusPhoenixState state)
    {
        var logger = state.Context.LoggerFactory.CreateLogger<IcarusPhoenixInvasionPlugIn>();
        foreach (var monster in state.RemovedNormalMonsters.ToList())
        {
            try
            {
                if (!monster.IsDisposed)
                {
                    monster.Initialize();
                    await monster.CurrentMap.AddAsync(monster).ConfigureAwait(false);
                    monster.OnSpawn();
                }
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Icarus Phoenix invasion: putting back {Monster} failed.", monster);
            }
        }

        state.RemovedNormalMonsters.Clear();
    }

    private static TimeZoneInfo CreateRigaTimeZone()
    {
        var rule = TimeZoneInfo.AdjustmentRule.CreateAdjustmentRule(
            DateTime.MinValue.Date,
            DateTime.MaxValue.Date,
            TimeSpan.FromHours(1),
            TimeZoneInfo.TransitionTime.CreateFloatingDateRule(new DateTime(1, 1, 1, 3, 0, 0), 3, 5, DayOfWeek.Sunday),
            TimeZoneInfo.TransitionTime.CreateFloatingDateRule(new DateTime(1, 1, 1, 4, 0, 0), 10, 5, DayOfWeek.Sunday));
        return TimeZoneInfo.CreateCustomTimeZone("Europe/Riga", TimeSpan.FromHours(2), "Riga", "Riga standard time", "Riga summer time", [rule]);
    }

    private static TimeZoneInfo ResolveTimeZone(string? timeZoneId, TimeZoneInfo fallback)
    {
        if (string.IsNullOrWhiteSpace(timeZoneId))
        {
            return fallback;
        }

        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
        }
        catch (Exception ex) when (ex is TimeZoneNotFoundException or InvalidTimeZoneException)
        {
            // The live server runs in a container without time zone data: Latvia's rules are built in.
            return string.Equals(timeZoneId, "Europe/Riga", StringComparison.OrdinalIgnoreCase) ? BuiltInRigaTimeZone : fallback;
        }
    }

    private static void SetStat(Monster monster, AttributeDefinition stat, float target)
    {
        // The element is added to the value which the definition gives, so that the result is the target.
        var delta = target - monster.Attributes[stat];
        monster.Attributes.AddElement(new ConstantElement(delta, AggregateType.AddRaw), stat);
    }

    private async ValueTask SpawnArmyAsync(InvasionGameServerState state, GameMap map, IcarusPhoenixInvasionConfiguration config)
    {
        var phoenixState = (IcarusPhoenixState)state;
        var logger = state.Context.LoggerFactory.CreateLogger<IcarusPhoenixInvasionPlugIn>();
        var terrain = map.Terrain;
        var positions = IcarusArmyLayout.Limit(IcarusArmyLayout.Build(
            (x, y) => terrain.WalkMap[x, y] && !terrain.SafezoneMap[x, y],
            config.AreaX1,
            config.AreaY1,
            config.AreaX2,
            config.AreaY2,
            config.Spacing,
            config.AngelsFrontToBack.ToList()),
            config.MaximumAngels);

        foreach (var position in positions)
        {
            // The Phoenix gets its own place at the dead end.
            if (Math.Abs(position.X - config.PhoenixX) <= 1 && Math.Abs(position.Y - config.PhoenixY) <= 1)
            {
                continue;
            }

            if (state.Context.Configuration.Monsters.FirstOrDefault(m => m.Number == position.MonsterNumber) is not { } definition)
            {
                logger.LogWarning("Icarus Phoenix invasion: monster {Monster} isn't defined; skipping its angels.", position.MonsterNumber);
                continue;
            }

            await this.CreateMonstersAsync(state.Context, logger, map, definition, 1, false, position.X, position.Y, config.FacingDirection).ConfigureAwait(false);
        }

        logger.LogInformation("Icarus Phoenix invasion: {Count} fallen angels are standing on map {Map}.", phoenixState.LivingAngels, config.MapId);
        if (phoenixState.LivingAngels == 0)
        {
            // Nothing to fight through: don't leave the players waiting for a Phoenix which never comes.
            state.NextRunUtc = DateTime.UtcNow;
        }
    }

    /// <inheritdoc />
    protected override void OnMonsterCreated(Monster monster, InvasionGameServerState state)
    {
        var phoenixState = (IcarusPhoenixState)state;
        if (monster.Definition.Number == this.BossNumber)
        {
            phoenixState.Phoenix = monster;
            monster.Died += (_, _) => this.OnPhoenixDied(phoenixState);
            return;
        }

        if (monster.Definition.Number is < FirstAngelNumber or > LastAngelNumber)
        {
            return;
        }

        phoenixState.AddAngel();
        monster.Died += (_, e) =>
        {
            _ = Task.Run(() => this.DropAngelLootAsync(phoenixState, monster, e));
            this.OnAngelDied(phoenixState);
        };
    }

    private void OnAngelDied(IcarusPhoenixState state)
    {
        if (state.RemoveAngel() > 0 || state.State != PeriodicTaskState.Started)
        {
            return;
        }

        _ = Task.Run(async () =>
        {
            try
            {
                await this.SpawnPhoenixAsync(state).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                state.Context.LoggerFactory.CreateLogger<IcarusPhoenixInvasionPlugIn>().LogError(ex, "Icarus Phoenix invasion: spawning the Phoenix failed.");
            }
        });
    }

    private async Task DropAngelLootAsync(IcarusPhoenixState state, Monster angel, DeathInformation death)
    {
        try
        {
            var config = this.Configuration;
            var map = angel.CurrentMap;
            var killer = map?.GetObject(death.KillerId) is { } killerObject
                ? killerObject as Player ?? (killerObject as Monster)?.SummonedBy
                : null;
            if (config is null || map is null || killer is null)
            {
                return;
            }

            var position = angel.Position;
            if (config.AngelZen > 0)
            {
                if (killer.GameContext.Configuration.ShouldDropMoney && killer.CurrentMiniGame is null)
                {
                    var players = killer.Party?.PartyList.OfType<Player>().ToList() ?? [killer];
                    await map.AddAsync(new DroppedMoney(config.AngelZen, position, map, MoneyDistribution.CreateEqualShares(config.AngelZen, players))).ConfigureAwait(false);
                }
                else
                {
                    _ = MoneyDistribution.TryPay(killer, config.AngelZen);
                }
            }

            var owners = killer.Party?.PartyList.AsEnumerable() ?? killer.GetAsEnumerable();
            await this.TryDropAsync(state, map, position, owners, config.DarkHorseSpiritChance, 13, 31, 0).ConfigureAwait(false);
            await this.TryDropAsync(state, map, position, owners, config.DarkRavenSpiritChance, 13, 31, 1).ConfigureAwait(false);
            await this.TryDropAsync(state, map, position, owners, config.CrestOfMonarchChance, 13, 14, 1).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            state.Context.LoggerFactory.CreateLogger<IcarusPhoenixInvasionPlugIn>().LogDebug(ex, "Icarus Phoenix invasion: dropping the loot of an angel failed.");
        }
    }

    private async ValueTask TryDropAsync(InvasionGameServerState state, GameMap map, Point position, IEnumerable<IPartyMember> owners, double chance, byte group, byte number, byte level)
    {
        if (chance <= 0 || Random.Shared.NextDouble() >= chance)
        {
            return;
        }

        var definition = state.Context.Configuration.Items.FirstOrDefault(i => i.Group == group && i.Number == number);
        if (definition is null)
        {
            return;
        }

        var item = new TemporaryItem { Definition = definition, Level = level };
        item.Durability = item.IsStackable() ? 1 : definition.Durability;
        await map.AddAsync(new DroppedItem(item, position, map, null, owners)).ConfigureAwait(false);
    }

    private async ValueTask SpawnPhoenixAsync(IcarusPhoenixState state)
    {
        var config = this.Configuration;
        if (config is null || !state.TryStartPhoenixSpawn())
        {
            return;
        }

        var context = state.Context;
        var map = await context.GetMapAsync(config.MapId).ConfigureAwait(false);
        var definition = context.Configuration.Monsters.FirstOrDefault(m => m.Number == config.BossMonsterNumber);
        if (map is null || definition is null)
        {
            return;
        }

        await this.CreateMonstersAsync(context, context.LoggerFactory.CreateLogger<IcarusPhoenixInvasionPlugIn>(), map, definition, 1, false, config.PhoenixX, config.PhoenixY, config.FacingDirection).ConfigureAwait(false);
        await this.BroadcastAsync(state, config.PhoenixAppearedMessage).ConfigureAwait(false);
    }

    private void OnPhoenixDied(IcarusPhoenixState state)
    {
        state.IsPhoenixKilled = true;

        // The periodic task finishes the event on its next check (within about a second) and pays out there.
        state.NextRunUtc = DateTime.UtcNow;
    }

    private async ValueTask PayOutAsync(IcarusPhoenixState state, IcarusPhoenixInvasionConfiguration config)
    {
        var context = state.Context;
        var definition = context.Configuration.Items.FirstOrDefault(i => i.Group == LochsFeatherGroup && i.Number == LochsFeatherNumber);
        var maxHealth = state.Phoenix?.Attributes[Stats.MaximumHealth] ?? config.PhoenixHealth;

        // Only players who are still in the game can receive it.
        var online = state.GetDamage()
            .Where(pair => pair.Key.CurrentMap is not null && !pair.Key.PlayerState.CurrentState.IsDisconnectedOrFinished())
            .ToDictionary(pair => pair.Key, pair => pair.Value);

        var reward = PhoenixRewardDraw.Decide(online, (long)maxHealth, config.MinimumDamageShare, config.ParticipationShare, config.FeatherCount);
        var logger = context.LoggerFactory.CreateLogger<IcarusPhoenixInvasionPlugIn>();
        if (reward.Winner is not { } winner)
        {
            await this.BroadcastTextAsync(state, (string)config.PhoenixKilledNoWinnerMessage).ConfigureAwait(false);
            return;
        }

        logger.LogInformation("Icarus Phoenix invasion: Loch's Feather goes to {Winner} ({Damage} damage); {Ground} more fall on the ground.", winner.Name, online[winner], reward.GroundFeathers);
        if (definition is not null)
        {
            await GiveFeatherAsync(winner, definition).ConfigureAwait(false);
        }

        await this.BroadcastTextAsync(state, ((string)config.PhoenixKilledMessage).Replace("{winners}", winner.Name, StringComparison.Ordinal)).ConfigureAwait(false);
        if (reward.GroundFeathers > 0 && definition is not null && state.Phoenix is { CurrentMap: { } map } phoenix)
        {
            await DropFeathersOnGroundAsync(map, phoenix.Position, definition, reward.GroundFeathers).ConfigureAwait(false);
            await this.BroadcastTextAsync(state, ((string)config.FeathersOnGroundMessage).Replace("{count}", reward.GroundFeathers.ToString(System.Globalization.CultureInfo.InvariantCulture), StringComparison.Ordinal)).ConfigureAwait(false);
        }
    }

    private static async ValueTask DropFeathersOnGroundAsync(GameMap map, Point center, ItemDefinition definition, int count)
    {
        for (var i = 0; i < count; i++)
        {
            // Without owners: everybody can pick them up at once.
            var position = map.Terrain.GetRandomCoordinate(center, 2);
            var item = new TemporaryItem { Definition = definition, Durability = definition.Durability };
            await map.AddAsync(new DroppedItem(item, position, map, null, null)).ConfigureAwait(false);
        }
    }

    private static async ValueTask GiveFeatherAsync(Player player, ItemDefinition definition)
    {
        if (player.Inventory is not null)
        {
            var item = player.PersistenceContext.CreateNew<Item>();
            item.Definition = definition;
            item.Durability = item.IsStackable() ? 1 : definition.Durability;
            if (await player.Inventory.AddItemAsync(item).ConfigureAwait(false))
            {
                await player.InvokeViewPlugInAsync<IItemAppearPlugIn>(plugIn => plugIn.ItemAppearAsync(item)).ConfigureAwait(false);
                return;
            }

            await player.PersistenceContext.DeleteAsync(item).ConfigureAwait(false);
        }

        // The inventory is full: it lies at the winner's feet, only the winner can pick it up.
        if (player.CurrentMap is { } map)
        {
            var dropped = new TemporaryItem { Definition = definition, Durability = definition.Durability };
            await map.AddAsync(new DroppedItem(dropped, player.Position, map, null, player.GetAsEnumerable())).ConfigureAwait(false);
        }
    }

    private ValueTask BroadcastAsync(InvasionGameServerState state, LocalizedString message)
        => state.Context.ForEachPlayerAsync(player => this.SendMessageAsync(player, state, message));

    private ValueTask BroadcastTextAsync(InvasionGameServerState state, string message)
        => state.Context.ForEachPlayerAsync(player => this.SendTextAsync(player, message.Replace("{mapName}", GetMapName(state, player), StringComparison.Ordinal)));

    private static string GetMapName(InvasionGameServerState state, Player player)
    {
        var mapId = state.AnnouncedMapIds.Count > 0 ? state.AnnouncedMapIds[0] : (ushort?)null;
        return state.Context.Configuration.Maps.FirstOrDefault(m => m.Number == mapId)?.Name.GetTranslation(player.Culture) ?? string.Empty;
    }

    private Task SendMessageAsync(Player player, InvasionGameServerState state, LocalizedString message)
        => this.SendTextAsync(player, (message.GetTranslation(player.Culture) ?? string.Empty).Replace("{mapName}", GetMapName(state, player), StringComparison.Ordinal));

    private async Task SendTextAsync(Player player, string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return;
        }

        try
        {
            await player.InvokeViewPlugInAsync<IShowMessagePlugIn>(p => p.ShowMessageAsync(text, MessageType.GoldenCenter)).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            player.Logger.LogDebug(ex, "Unexpected error sending an Icarus Phoenix invasion message.");
        }
    }

    /// <summary>
    /// The state of the Icarus Phoenix invasion: the living angels, the Phoenix and the damage which the players dealt to it.
    /// </summary>
    private sealed class IcarusPhoenixState : InvasionGameServerState
    {
        private readonly ConcurrentDictionary<Player, long> _damage = new();

        private int _livingAngels;

        private int _phoenixSpawnStarted;

        private int _payoutStarted;

        public IcarusPhoenixState(IGameContext context)
            : base(context)
        {
        }

        public volatile bool IsStartRequested;

        public volatile bool IsStopRequested;

        public volatile bool IsOneMinuteWarningSent;

        public volatile bool IsPhoenixKilled;

        public Monster? Phoenix { get; set; }

        public List<Monster> RemovedNormalMonsters { get; } = [];

        public int LivingAngels => Volatile.Read(ref this._livingAngels);

        public void AddAngel() => Interlocked.Increment(ref this._livingAngels);

        public int RemoveAngel() => Interlocked.Decrement(ref this._livingAngels);

        public bool TryStartPhoenixSpawn() => Interlocked.Exchange(ref this._phoenixSpawnStarted, 1) == 0;

        public bool TryStartPayout() => Interlocked.Exchange(ref this._payoutStarted, 1) == 0;

        public void AddDamage(Player player, uint damage) => this._damage.AddOrUpdate(player, damage, (_, current) => current + damage);

        public IReadOnlyDictionary<Player, long> GetDamage() => this._damage;

        public void ResetRun()
        {
            this._damage.Clear();
            this._livingAngels = 0;
            this._phoenixSpawnStarted = 0;
            this._payoutStarted = 0;
            this.Phoenix = null;
            this.IsStopRequested = false;
            this.IsPhoenixKilled = false;
            this.IsOneMinuteWarningSent = false;
        }
    }
}

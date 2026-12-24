// <copyright file="IcarusPhoenixInvasionTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using System.ComponentModel;
using Moq;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Configuration.Items;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.GameLogic.Combat;
using MUnique.OpenMU.GameLogic.NPC;
using MUnique.OpenMU.GameLogic.PlugIns.InvasionEvents;
using MUnique.OpenMU.GameLogic.PlugIns.PeriodicTasks;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Tests the <see cref="IcarusPhoenixInvasionPlugIn"/>.
/// </summary>
[TestFixture]
public class IcarusPhoenixInvasionTest
{
    private const ushort TestMap = 0;

    private const byte PhoenixX = 105;

    private const byte PhoenixY = 105;

    /// <summary>
    /// The default configuration matches the design.
    /// </summary>
    [Test]
    public void DefaultConfiguration()
    {
        var config = IcarusPhoenixInvasionConfiguration.Default;

        Assert.That(config.TaskDuration, Is.EqualTo(TimeSpan.FromMinutes(30)));
        Assert.That(config.PreStartMessageDelay, Is.EqualTo(TimeSpan.FromMinutes(10)));
        Assert.That(config.Timetable, Is.EqualTo(new[] { new TimeOnly(20, 0) }));
        Assert.That(config.TimeZoneId, Is.EqualTo("Europe/Riga"));
        Assert.That(config.GameServerIds, Is.Empty);
        Assert.That(config.MapId, Is.EqualTo(10));
        Assert.That((config.AreaX1, config.AreaY1, config.AreaX2, config.AreaY2), Is.EqualTo(((byte)24, (byte)200, (byte)54, (byte)240)));
        Assert.That((config.PhoenixX, config.PhoenixY), Is.EqualTo(((byte)34, (byte)238)));
        Assert.That(config.Spacing, Is.EqualTo(2));
        Assert.That(config.MaximumAngels, Is.EqualTo(150));
        Assert.That(config.BossMonsterNumber, Is.EqualTo(1121));
        Assert.That(config.AngelsFrontToBack, Is.EqualTo(new short[] { 1116, 1117, 1118, 1115, 1114 }));
        Assert.That(config.FacingDirection, Is.EqualTo(Direction.SouthWest), "Towards the corridor entrance.");
        Assert.That(config.FeatherCount, Is.EqualTo(3));
        Assert.That(config.MinimumDamageShare, Is.EqualTo(0.25));
        Assert.That(config.ParticipationShare, Is.EqualTo(0.05));
        Assert.That(config.DarkHorseSpiritChance, Is.EqualTo(0.001));
        Assert.That(config.DarkRavenSpiritChance, Is.EqualTo(0.001));
        Assert.That(config.CrestOfMonarchChance, Is.EqualTo(0.001));
    }

    /// <summary>
    /// The announcement is ten minutes before 20:00 Latvian time, in winter and in summer time.
    /// </summary>
    [Test]
    public void TimeToStart_IsTenMinutesBeforeEightInRiga()
    {
        var config = IcarusPhoenixInvasionConfiguration.Default;

        // Winter: Riga is UTC+2, summer: UTC+3.
        Assert.That(IcarusPhoenixInvasionPlugIn.IsTimeToStart(config, new DateTime(2026, 12, 1, 17, 50, 2, DateTimeKind.Utc), TimeZoneInfo.Utc), Is.True);
        Assert.That(IcarusPhoenixInvasionPlugIn.IsTimeToStart(config, new DateTime(2026, 12, 1, 18, 50, 2, DateTimeKind.Utc), TimeZoneInfo.Utc), Is.False);
        Assert.That(IcarusPhoenixInvasionPlugIn.IsTimeToStart(config, new DateTime(2026, 7, 1, 16, 50, 2, DateTimeKind.Utc), TimeZoneInfo.Utc), Is.True);
        Assert.That(IcarusPhoenixInvasionPlugIn.IsTimeToStart(config, new DateTime(2026, 7, 1, 17, 50, 2, DateTimeKind.Utc), TimeZoneInfo.Utc), Is.False);
    }

    /// <summary>
    /// Without time zone data (the live container) Latvia's own rules are used: 20:00 in winter is 18:00 UTC, in summer 17:00 UTC.
    /// </summary>
    [Test]
    public void BuiltInRigaTimeZone_FollowsTheEuropeanRules()
    {
        var zone = IcarusPhoenixInvasionPlugIn.BuiltInRigaTimeZone;

        Assert.That(zone.GetUtcOffset(new DateTime(2026, 12, 1, 18, 0, 0, DateTimeKind.Utc)), Is.EqualTo(TimeSpan.FromHours(2)));
        Assert.That(zone.GetUtcOffset(new DateTime(2026, 7, 1, 17, 0, 0, DateTimeKind.Utc)), Is.EqualTo(TimeSpan.FromHours(3)));
        Assert.That(zone.GetUtcOffset(new DateTime(2026, 3, 29, 0, 59, 0, DateTimeKind.Utc)), Is.EqualTo(TimeSpan.FromHours(2)), "before the change");
        Assert.That(zone.GetUtcOffset(new DateTime(2026, 3, 29, 1, 1, 0, DateTimeKind.Utc)), Is.EqualTo(TimeSpan.FromHours(3)), "after the change");
        Assert.That(zone.GetUtcOffset(new DateTime(2026, 10, 25, 0, 59, 0, DateTimeKind.Utc)), Is.EqualTo(TimeSpan.FromHours(3)));
        Assert.That(zone.GetUtcOffset(new DateTime(2026, 10, 25, 1, 1, 0, DateTimeKind.Utc)), Is.EqualTo(TimeSpan.FromHours(2)));
    }

    /// <summary>
    /// An unknown time zone id falls back to the server time zone.
    /// </summary>
    [Test]
    public void TimeToStart_UnknownTimeZone_UsesFallback()
    {
        var config = IcarusPhoenixInvasionConfiguration.Default;
        config.TimeZoneId = "Nowhere/Nothing";

        Assert.That(IcarusPhoenixInvasionPlugIn.IsTimeToStart(config, new DateTime(2026, 12, 1, 19, 50, 2, DateTimeKind.Utc), TimeZoneInfo.Utc), Is.True);
    }

    /// <summary>
    /// The event runs only on the configured game servers (by default all).
    /// </summary>
    [Test]
    public void RunsOnlyOnConfiguredServers()
    {
        var plugIn = new IcarusPhoenixInvasionPlugIn { Configuration = IcarusPhoenixInvasionConfiguration.Default };

        Assert.That(plugIn.IsEnabledOn(CreateServerContext(1)), Is.True);

        plugIn.Configuration.GameServerIds.Add(0);
        Assert.That(plugIn.IsEnabledOn(CreateServerContext(0)), Is.True);
        Assert.That(plugIn.IsEnabledOn(CreateServerContext(1)), Is.False);

        plugIn.Configuration.GameServerIds.Clear();
        Assert.That(plugIn.IsEnabledOn(CreateServerContext(1)), Is.True, "An empty list means all servers.");
    }

    /// <summary>
    /// The battle starts with the army only; the Phoenix appears when the last angel is dead,
    /// and the angels never walk and have the event stats.
    /// </summary>
    [Test]
    public async ValueTask ArmyFirst_ThenPhoenix_WhenLastAngelDiesAsync()
    {
        var (gameContext, plugIn) = CreateContextAndPlugIn();
        try
        {
            var map = (await gameContext.GetMapAsync(TestMap).ConfigureAwait(false))!;
            await StartBattleAsync(gameContext, plugIn).ConfigureAwait(false);

            var angels = GetLiving(map, 1114, 1115, 1116, 1117, 1118);
            Assert.That(angels, Is.Not.Empty);
            Assert.That(GetLiving(map, 1121), Is.Empty, "The Phoenix appears only after the army.");
            Assert.That(angels.All(a => a.Attributes[Stats.IsFrozen] > 0), Is.True, "Angels never walk.");
            Assert.That(angels.Select(a => a.Rotation).Distinct().ToList(), Is.EqualTo(new[] { Direction.SouthWest }), "All angels face the same direction.");
            Assert.That(angels.All(a => a.Attributes[Stats.MaximumHealth] == 5000), Is.True, "Angels have the event health.");

            var killer = await PlayerTestHelper.CreatePlayerAsync(gameContext).ConfigureAwait(false);
            foreach (var angel in angels.Take(angels.Count - 1))
            {
                await KillAsync(angel, killer).ConfigureAwait(false);
            }

            await Task.Delay(100).ConfigureAwait(false);
            Assert.That(GetLiving(map, 1121), Is.Empty, "One angel is still alive.");

            await KillAsync(angels.Last(), killer).ConfigureAwait(false);
            var phoenix = await WaitForPhoenixAsync(map).ConfigureAwait(false);
            Assert.That(phoenix.Position, Is.EqualTo(new Pathfinding.Point(PhoenixX, PhoenixY)));
            Assert.That(phoenix.Rotation, Is.EqualTo(Direction.SouthWest), "The Phoenix faces the same way.");
            Assert.That(phoenix.Attributes[Stats.MaximumHealth], Is.EqualTo(1000), "The Phoenix has the event health.");
            Assert.That(phoenix.Definition.Attributes.First(a => a.AttributeDefinition == Stats.MaximumHealth).Value, Is.EqualTo(777), "The definition (the Azure Phoenix) is untouched.");
        }
        finally
        {
            await gameContext.DisposeAsync().ConfigureAwait(false);
        }
    }

    /// <summary>
    /// The top damage dealer gets a feather into the inventory, each other participant adds one on the ground;
    /// players below the thresholds add nothing, and the event ends.
    /// </summary>
    [Test]
    public async ValueTask PhoenixKill_TopPlayerGetsFeather_OthersFightForGroundFeathersAsync()
    {
        var (gameContext, plugIn) = CreateContextAndPlugIn();
        try
        {
            var map = (await gameContext.GetMapAsync(TestMap).ConfigureAwait(false))!;
            await StartBattleAsync(gameContext, plugIn).ConfigureAwait(false);
            var phoenix = await KillArmyAndGetPhoenixAsync(gameContext, plugIn, map).ConfigureAwait(false);

            var top = await PlayerTestHelper.CreatePlayerAsync(gameContext).ConfigureAwait(false);
            var second = await PlayerTestHelper.CreatePlayerAsync(gameContext).ConfigureAwait(false);
            var low = await PlayerTestHelper.CreatePlayerAsync(gameContext).ConfigureAwait(false);
            var hit = (uint damage) => new HitInfo(damage, 0, DamageAttributes.Undefined);
            plugIn.AttackableGotHit(phoenix, top, hit(400));
            plugIn.AttackableGotHit(phoenix, second, hit(300));
            plugIn.AttackableGotHit(phoenix, low, hit(40));

            await KillAsync(phoenix, top).ConfigureAwait(false);
            await plugIn.ExecuteTaskAsync(gameContext).ConfigureAwait(false);

            Assert.That(plugIn.IsRunning(gameContext), Is.False, "Killing the Phoenix ends the event.");
            Assert.That(CountFeathers(top), Is.EqualTo(1), "The top damage dealer gets it directly.");
            Assert.That(CountFeathers(second), Is.Zero, "The others have to fight for the ground feathers.");
            Assert.That(CountFeathers(low), Is.Zero);
            var ground = map.GetDropsInRange(phoenix.Position, 5).OfType<DroppedItem>().Where(d => d.Item.Definition!.Group == 13 && d.Item.Definition.Number == 14).ToList();
            Assert.That(ground, Has.Count.EqualTo(1), "One more participant (second) adds one feather on the ground; low dealt less than 5 %.");
            Assert.That(GetLiving(map, 1121, 1114, 1115, 1116, 1117, 1118), Is.Empty, "Everything is cleaned up.");
        }
        finally
        {
            await gameContext.DisposeAsync().ConfigureAwait(false);
        }
    }

    /// <summary>
    /// If the time runs out, nobody gets a feather and everything disappears.
    /// </summary>
    [Test]
    public async ValueTask Timeout_NoFeathers_EverythingRemovedAsync()
    {
        var (gameContext, plugIn) = CreateContextAndPlugIn();
        try
        {
            plugIn.Configuration!.TaskDuration = TimeSpan.FromMilliseconds(1);
            var map = (await gameContext.GetMapAsync(TestMap).ConfigureAwait(false))!;
            await StartBattleAsync(gameContext, plugIn).ConfigureAwait(false);
            Assert.That(GetLiving(map, 1114, 1115, 1116, 1117, 1118), Is.Not.Empty);

            await Task.Delay(50).ConfigureAwait(false);
            await plugIn.ExecuteTaskAsync(gameContext).ConfigureAwait(false);

            Assert.That(plugIn.IsRunning(gameContext), Is.False);
            Assert.That(GetLiving(map, 1114, 1115, 1116, 1117, 1118), Is.Empty);
        }
        finally
        {
            await gameContext.DisposeAsync().ConfigureAwait(false);
        }
    }

    /// <summary>
    /// A game master can stop the event, and nobody gets a feather.
    /// </summary>
    [Test]
    public async ValueTask StopByGameMaster_EndsEventAsync()
    {
        var (gameContext, plugIn) = CreateContextAndPlugIn();
        try
        {
            var map = (await gameContext.GetMapAsync(TestMap).ConfigureAwait(false))!;
            await StartBattleAsync(gameContext, plugIn).ConfigureAwait(false);

            Assert.That(plugIn.StopByGameMaster(gameContext), Is.True);
            await plugIn.ExecuteTaskAsync(gameContext).ConfigureAwait(false);

            Assert.That(plugIn.IsRunning(gameContext), Is.False);
            Assert.That(GetLiving(map, 1114, 1115, 1116, 1117, 1118), Is.Empty);
            Assert.That(plugIn.StopByGameMaster(gameContext), Is.False, "Nothing to stop anymore.");
        }
        finally
        {
            await gameContext.DisposeAsync().ConfigureAwait(false);
        }
    }

    /// <summary>
    /// Normal monsters inside the army area are taken off the map during the event and are back, alive, afterwards.
    /// Monsters outside of the area are not touched.
    /// </summary>
    [Test]
    public async ValueTask NormalMonstersInArea_AreRemovedAndRestoredAsync()
    {
        var (gameContext, plugIn) = CreateContextAndPlugIn();
        try
        {
            var map = (await gameContext.GetMapAsync(TestMap).ConfigureAwait(false))!;
            var inside = await AddNormalMonsterAsync(gameContext, map, 104, 104).ConfigureAwait(false);
            var outside = await AddNormalMonsterAsync(gameContext, map, 50, 50).ConfigureAwait(false);

            await StartBattleAsync(gameContext, plugIn).ConfigureAwait(false);
            Assert.That(map.GetAttackablesInRange(new Pathfinding.Point(128, 128), 255), Does.Not.Contain(inside));
            Assert.That(map.GetAttackablesInRange(new Pathfinding.Point(128, 128), 255), Does.Contain(outside));

            plugIn.StopByGameMaster(gameContext);
            await plugIn.ExecuteTaskAsync(gameContext).ConfigureAwait(false);
            Assert.That(map.GetAttackablesInRange(new Pathfinding.Point(128, 128), 255), Does.Contain(inside));
            Assert.That(inside.IsAlive, Is.True);
        }
        finally
        {
            await gameContext.DisposeAsync().ConfigureAwait(false);
        }
    }

    /// <summary>
    /// The event Phoenix drops no items of its own.
    /// </summary>
    [Test]
    public async ValueTask EventPhoenix_DropsNothingByItselfAsync()
    {
        var (gameContext, plugIn) = CreateContextAndPlugIn();
        try
        {
            var map = (await gameContext.GetMapAsync(TestMap).ConfigureAwait(false))!;
            await StartBattleAsync(gameContext, plugIn).ConfigureAwait(false);
            var phoenix = await KillArmyAndGetPhoenixAsync(gameContext, plugIn, map).ConfigureAwait(false);
            var killer = await PlayerTestHelper.CreatePlayerAsync(gameContext).ConfigureAwait(false);

            var args = new CancelEventArgs();
            plugIn.ItemDropping(phoenix, killer, new TemporaryItem(), args);
            Assert.That(args.Cancel, Is.True);
        }
        finally
        {
            await gameContext.DisposeAsync().ConfigureAwait(false);
        }
    }

    /// <summary>
    /// A killed angel drops Zen and, with the configured chances, Spirits and the Crest - but never a level 0 Loch's Feather.
    /// </summary>
    [Test]
    public async ValueTask AngelKill_DropsSpiritsAndCrest_NeverFeatherAsync()
    {
        var (gameContext, plugIn) = CreateContextAndPlugIn();
        try
        {
            plugIn.Configuration!.DarkHorseSpiritChance = 1;
            plugIn.Configuration.DarkRavenSpiritChance = 1;
            plugIn.Configuration.CrestOfMonarchChance = 1;
            var map = (await gameContext.GetMapAsync(TestMap).ConfigureAwait(false))!;
            await StartBattleAsync(gameContext, plugIn).ConfigureAwait(false);
            var angel = GetLiving(map, 1114, 1115, 1116, 1117, 1118).First();
            var position = angel.Position;
            var killer = await PlayerTestHelper.CreatePlayerAsync(gameContext).ConfigureAwait(false);
            await map.AddAsync(killer).ConfigureAwait(false);

            await KillAsync(angel, killer).ConfigureAwait(false);
            await Task.Delay(300).ConfigureAwait(false);

            var items = map.GetDropsInRange(position, 3).OfType<DroppedItem>().Select(d => d.Item).ToList();
            Assert.That(items.Count(i => i.Definition!.Number == 31 && i.Level == 0), Is.EqualTo(1), "Spirit of the Dark Horse");
            Assert.That(items.Count(i => i.Definition!.Number == 31 && i.Level == 1), Is.EqualTo(1), "Spirit of the Dark Raven");
            Assert.That(items.Count(i => i.Definition!.Number == 14 && i.Level == 1), Is.EqualTo(1), "Crest of Monarch");
            Assert.That(items.Any(i => i.Definition!.Number == 14 && i.Level == 0), Is.False, "A level 0 Loch's Feather only comes from the Phoenix.");
        }
        finally
        {
            await gameContext.DisposeAsync().ConfigureAwait(false);
        }
    }

    private static async ValueTask<Monster> AddNormalMonsterAsync(GameContext gameContext, GameMap map, byte x, byte y)
    {
        var definition = gameContext.Configuration.Monsters.First(m => m.Number == 1114);
        var area = new MUnique.OpenMU.Persistence.BasicModel.MonsterSpawnArea
        {
            Id = Guid.NewGuid(),
            GameMap = map.Definition,
            MonsterDefinition = definition,
            SpawnTrigger = SpawnTrigger.Automatic,
            Quantity = 1,
            X1 = x,
            X2 = x,
            Y1 = y,
            Y2 = y,
        };
        var monster = new Monster(area, definition, map, gameContext.DropGenerator, new BasicMonsterIntelligence(), gameContext.PlugInManager, gameContext.PathFinderPool);
        monster.Initialize();
        await map.AddAsync(monster).ConfigureAwait(false);
        monster.OnSpawn();
        return monster;
    }

    private static async ValueTask StartBattleAsync(GameContext gameContext, IcarusPhoenixInvasionPlugIn plugIn)
    {
        plugIn.StartByGameMaster(gameContext);
        await plugIn.ExecuteTaskAsync(gameContext).ConfigureAwait(false); // prepare
        Assert.That(plugIn.IsRunning(gameContext), Is.True);
        await Task.Delay(3200).ConfigureAwait(false); // a GM start announces 3 seconds before the battle
        await plugIn.ExecuteTaskAsync(gameContext).ConfigureAwait(false); // start + spawn army
    }

    private static async ValueTask<Monster> KillArmyAndGetPhoenixAsync(GameContext gameContext, IcarusPhoenixInvasionPlugIn plugIn, GameMap map)
    {
        var killer = await PlayerTestHelper.CreatePlayerAsync(gameContext).ConfigureAwait(false);
        foreach (var angel in GetLiving(map, 1114, 1115, 1116, 1117, 1118))
        {
            await KillAsync(angel, killer).ConfigureAwait(false);
        }

        return await WaitForPhoenixAsync(map).ConfigureAwait(false);
    }

    private static async ValueTask<Monster> WaitForPhoenixAsync(GameMap map)
    {
        for (var i = 0; i < 50; i++)
        {
            if (GetLiving(map, 1121).FirstOrDefault() is { } phoenix)
            {
                return phoenix;
            }

            await Task.Delay(100).ConfigureAwait(false);
        }

        Assert.Fail("The Phoenix did not appear.");
        return null!;
    }

    private static int CountFeathers(Player player)
        => player.Inventory!.Items.Count(i => i.Definition!.Group == 13 && i.Definition.Number == 14 && i.Level == 0);

    private static IList<Monster> GetLiving(GameMap map, params short[] numbers)
        => map.GetAttackablesInRange(new Pathfinding.Point(128, 128), 255).OfType<Monster>()
            .Where(m => numbers.Contains(m.Definition.Number) && m.IsAlive)
            .ToList();

    private static async ValueTask KillAsync(Monster monster, Player killer)
    {
        var hit = new HitInfo(10_000_000, 0, DamageAttributes.Undefined);
        await monster.ApplyResolvedHitAsync(killer, hit, new AttackKey(CombatIds.NextActionId(), 0)).ConfigureAwait(false);
        Assert.That(monster.IsAlive, Is.False, "The test hit must kill the monster.");
    }

    private static IGameContext CreateServerContext(byte id)
    {
        var context = new Mock<IGameServerContext>();
        context.Setup(c => c.Id).Returns(id);
        return context.Object;
    }

    private static (GameContext GameContext, IcarusPhoenixInvasionPlugIn PlugIn) CreateContextAndPlugIn()
    {
        // The automatically discovered instance is deactivated, because it shares the event
        // state with the instance under test and would advance it by its own timer.
        var gameContext = (GameContext)GameContextTestHelper.CreateGameContext(
        [
            new PlugInConfiguration
            {
                TypeId = typeof(IcarusPhoenixInvasionPlugIn).GUID,
                IsActive = false,
            },
        ]);

        foreach (short number in new short[] { 1114, 1115, 1116, 1117, 1118, 1121 })
        {
            gameContext.Configuration.Monsters.Add(CreateMonster(number, "Test " + number));
        }

        gameContext.Configuration.Items.Add(CreateItem(14, "Loch's Feather"));
        gameContext.Configuration.Items.Add(CreateItem(31, "Spirit"));

        var config = IcarusPhoenixInvasionConfiguration.Default;
        config.GameServerIds = [];
        config.MapId = TestMap;
        (config.AreaX1, config.AreaY1, config.AreaX2, config.AreaY2) = (100, 100, 110, 110);
        (config.PhoenixX, config.PhoenixY) = (PhoenixX, PhoenixY);
        config.AngelHealth = 5000;
        config.PhoenixHealth = 1000;
        config.AngelZen = 100;
        config.DarkHorseSpiritChance = 0;
        config.DarkRavenSpiritChance = 0;
        config.CrestOfMonarchChance = 0;

        var plugIn = new IcarusPhoenixInvasionPlugIn { Configuration = config };
        return (gameContext, plugIn);
    }

    private static ItemDefinition CreateItem(byte number, string name)
        => new MUnique.OpenMU.Persistence.BasicModel.ItemDefinition
        {
            Id = Guid.NewGuid(),
            Group = 13,
            Number = number,
            Name = name,
            Width = 1,
            Height = 1,
            Durability = 1,
            MaximumItemLevel = 1,
        };

    private static MonsterDefinition CreateMonster(short number, string name)
    {
        var definition = new MUnique.OpenMU.Persistence.BasicModel.MonsterDefinition
        {
            // An own id, because the monster attributes are cached per definition id (shared with other tests).
            Id = Guid.NewGuid(),
            Number = number,
            Designation = name,
            ObjectKind = NpcObjectKind.Monster,
        };
        AddAttribute(definition, Stats.MaximumHealth, 777);
        AddAttribute(definition, Stats.MinimumPhysBaseDmg, 100);
        AddAttribute(definition, Stats.MaximumPhysBaseDmg, 200);
        AddAttribute(definition, Stats.DefenseBase, 100);
        AddAttribute(definition, Stats.AttackRatePvm, 400);
        AddAttribute(definition, Stats.DefenseRatePvm, 300);
        return definition;
    }

    private static void AddAttribute(MonsterDefinition definition, AttributeSystem.AttributeDefinition attribute, float value)
    {
        definition.Attributes.Add(new MUnique.OpenMU.Persistence.BasicModel.MonsterAttribute
        {
            AttributeDefinition = attribute,
            Value = value,
        });
    }
}

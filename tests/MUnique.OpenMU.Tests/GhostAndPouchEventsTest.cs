// <copyright file="GhostAndPouchEventsTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using System.ComponentModel;
using System.Threading;
using Moq;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.Combat;
using MUnique.OpenMU.GameLogic.NPC;
using MUnique.OpenMU.GameLogic.PlugIns.InvasionEvents;
using MUnique.OpenMU.Persistence;
using MUnique.OpenMU.Persistence.CashShop;
using MUnique.OpenMU.Persistence.InMemory;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Tests the <see cref="FireFlameGhostInvasionPlugIn"/>, the <see cref="FortunePouchEventPlugIn"/>,
/// the <see cref="PassiveMonsterIntelligence"/> and the <see cref="FireFlameGhostTicketUsesPlugIn"/>.
/// </summary>
[TestFixture]
public class GhostAndPouchEventsTest
{
    private const ushort FirstMap = 0;

    private const ushort SecondMap = 5;

    /// <summary>
    /// The ghost invasion defaults: 10 ghosts on Kanturu Ruins and 10 on Aida, both servers, 10 minutes,
    /// no daily time (GM command only), 10 Goblin Points per kill.
    /// </summary>
    [Test]
    public void GhostDefaultConfiguration()
    {
        var config = FireFlameGhostInvasionConfiguration.Default;

        Assert.That(config.TaskDuration, Is.EqualTo(TimeSpan.FromMinutes(10)));
        Assert.That(config.Timetable, Is.Empty);
        Assert.That(config.GameServerIds, Is.EqualTo(new byte[] { 0, 1 }));
        Assert.That(config.WeakerGameServerIds, Is.Empty);
        Assert.That(config.GoblinPointsPerKill, Is.EqualTo(10));
        var ghosts = config.Mobs.Single();
        Assert.That((ghosts.MonsterId, ghosts.Count, ghosts.IsSpawnOnAllMaps), Is.EqualTo(((ushort)463, (ushort)10, true)));
        Assert.That(ghosts.MapIds, Is.EqualTo(new ushort[] { InvasionMaps.KanturuRuins, InvasionMaps.Aida }));
        Assert.That(config.ForbiddenSpawnZones, Is.Empty);
    }

    /// <summary>
    /// The pouch event defaults: 10 pouches on Lost Tower and 10 on Dungeon, both servers, 10 minutes,
    /// no daily time (GM command only), no Goblin Points.
    /// </summary>
    [Test]
    public void PouchDefaultConfiguration()
    {
        var config = FortunePouchEventConfiguration.Default;

        Assert.That(config.TaskDuration, Is.EqualTo(TimeSpan.FromMinutes(10)));
        Assert.That(config.Timetable, Is.Empty);
        Assert.That(config.GameServerIds, Is.EqualTo(new byte[] { 0, 1 }));
        Assert.That(config.GoblinPointsPerKill, Is.Zero);
        Assert.That(config.Mobs, Has.Count.EqualTo(2));
        var dungeons = config.Mobs[0];
        Assert.That((dungeons.MonsterId, dungeons.Count, dungeons.IsSpawnOnAllMaps), Is.EqualTo(((ushort)365, (ushort)10, true)));
        Assert.That(dungeons.MapIds, Is.EqualTo(new ushort[] { InvasionMaps.LostTower, InvasionMaps.Dungeon }));
        var others = config.Mobs[1];
        Assert.That((others.MonsterId, others.Count, others.IsSpawnOnAllMaps), Is.EqualTo(((ushort)365, (ushort)5, true)));
        Assert.That(others.MapIds, Is.EquivalentTo(new ushort[] { 0, 3, 2, 51, 7, 8, 10, 33, 37, 56, 57, 63, 80, 81, 30 }));
        Assert.That((string)config.StartMessage, Is.EqualTo("Fortune Pouch invasion!"));
        Assert.That((string)config.EndMessage, Is.EqualTo("Fortune Pouch invasion has ended."));
        Assert.That(config.Mobs.Sum(m => m.Count * m.MapIds.Count), Is.EqualTo(95));
    }

    /// <summary>
    /// The ghosts spawn 10 per map on both maps at the same time; each kill gives the killer 10 Goblin Points;
    /// the event ends when the last of the 20 ghosts is killed.
    /// </summary>
    [Test]
    public async ValueTask GhostsSpawnOnBothMapsAndGiveGoblinPointsAsync()
    {
        var repository = CreateRepository();
        var plugIn = new FireFlameGhostInvasionPlugIn { Configuration = FireFlameGhostInvasionConfiguration.Default };
        var gameContext = CreateContext(typeof(FireFlameGhostInvasionPlugIn), plugIn.Configuration, 463, new CashShopProvider(repository.Object));
        try
        {
            plugIn.StartByGameMaster(gameContext);
            await plugIn.ExecuteTaskAsync(gameContext).ConfigureAwait(false);
            await plugIn.ExecuteTaskAsync(gameContext).ConfigureAwait(false);

            var first = GetLiving(await gameContext.GetMapAsync(FirstMap).ConfigureAwait(false), 463);
            var second = GetLiving(await gameContext.GetMapAsync(SecondMap).ConfigureAwait(false), 463);
            Assert.That((first.Count, second.Count), Is.EqualTo((10, 10)));

            var accountId = Guid.NewGuid();
            var firstKiller = await CreateKillerAsync(gameContext, accountId, FirstMap).ConfigureAwait(false);
            var secondKiller = await CreateKillerAsync(gameContext, accountId, SecondMap).ConfigureAwait(false);
            foreach (var ghost in first)
            {
                await KillAsync(ghost, firstKiller).ConfigureAwait(false);
            }

            foreach (var ghost in second.Take(9))
            {
                await KillAsync(ghost, secondKiller).ConfigureAwait(false);
            }

            await plugIn.ExecuteTaskAsync(gameContext).ConfigureAwait(false);
            Assert.That(plugIn.IsRunning(gameContext), Is.True, "One ghost is still alive.");

            await KillAsync(second[^1], secondKiller).ConfigureAwait(false);
            await plugIn.ExecuteTaskAsync(gameContext).ConfigureAwait(false);
            Assert.That(plugIn.IsRunning(gameContext), Is.False);

            await WaitUntilAsync(() => repository.Invocations.Count >= 20).ConfigureAwait(false);
            repository.Verify(
                r => r.CreditAsync(accountId, It.IsAny<byte>(), It.IsAny<Guid>(), new CashShopBalance(0, 0, 10), It.IsAny<string>(), It.IsAny<CancellationToken>()),
                Times.Exactly(20));
        }
        finally
        {
            await gameContext.DisposeAsync().ConfigureAwait(false);
        }
    }

    /// <summary>
    /// The pouches spawn 10 per map on both maps, give no Goblin Points, and the event ends when all are broken.
    /// </summary>
    [Test]
    public async ValueTask PouchesSpawnOnBothMapsWithoutGoblinPointsAsync()
    {
        var repository = CreateRepository();
        var plugIn = new FortunePouchEventPlugIn { Configuration = FortunePouchEventConfiguration.Default };
        var gameContext = CreateContext(typeof(FortunePouchEventPlugIn), plugIn.Configuration, 365, new CashShopProvider(repository.Object));
        try
        {
            plugIn.StartByGameMaster(gameContext);
            await plugIn.ExecuteTaskAsync(gameContext).ConfigureAwait(false);
            await plugIn.ExecuteTaskAsync(gameContext).ConfigureAwait(false);

            var pouches = GetLiving(await gameContext.GetMapAsync(FirstMap).ConfigureAwait(false), 365)
                .Concat(GetLiving(await gameContext.GetMapAsync(SecondMap).ConfigureAwait(false), 365))
                .ToList();
            Assert.That(pouches, Has.Count.EqualTo(20));

            var killer = await CreateKillerAsync(gameContext, Guid.NewGuid(), FirstMap).ConfigureAwait(false);
            foreach (var pouch in pouches)
            {
                await KillAsync(pouch, killer).ConfigureAwait(false);
            }

            await plugIn.ExecuteTaskAsync(gameContext).ConfigureAwait(false);
            Assert.That(plugIn.IsRunning(gameContext), Is.False);
            await Task.Delay(100).ConfigureAwait(false);
            Assert.That(repository.Invocations, Is.Empty, "Pouches give no Goblin Points.");
        }
        finally
        {
            await gameContext.DisposeAsync().ConfigureAwait(false);
        }
    }

    /// <summary>
    /// Two spawn entries of the same pouch (10 on one map, 5 on another) both spawn, and the event ends only
    /// when the pouches of both entries are broken.
    /// </summary>
    [Test]
    public async ValueTask PouchesSpawnPerEntryWithTheirOwnCountAsync()
    {
        var plugIn = new FortunePouchEventPlugIn { Configuration = FortunePouchEventConfiguration.Default };
        var gameContext = CreateContext(typeof(FortunePouchEventPlugIn), plugIn.Configuration, 365);
        try
        {
            plugIn.Configuration.Mobs =
            [
                new(365, 10, [FirstMap], SpawnMapStrategy.AllMaps),
                new(365, 5, [SecondMap], SpawnMapStrategy.AllMaps),
            ];
            plugIn.StartByGameMaster(gameContext);
            await plugIn.ExecuteTaskAsync(gameContext).ConfigureAwait(false);
            await plugIn.ExecuteTaskAsync(gameContext).ConfigureAwait(false);

            var first = GetLiving(await gameContext.GetMapAsync(FirstMap).ConfigureAwait(false), 365);
            var second = GetLiving(await gameContext.GetMapAsync(SecondMap).ConfigureAwait(false), 365);
            Assert.That((first.Count, second.Count), Is.EqualTo((10, 5)));

            var killer = await CreateKillerAsync(gameContext, Guid.NewGuid(), FirstMap).ConfigureAwait(false);
            foreach (var pouch in first)
            {
                await KillAsync(pouch, killer).ConfigureAwait(false);
            }

            await plugIn.ExecuteTaskAsync(gameContext).ConfigureAwait(false);
            Assert.That(plugIn.IsRunning(gameContext), Is.True, "The pouches of the second map are still there.");

            foreach (var pouch in second)
            {
                await KillAsync(pouch, killer).ConfigureAwait(false);
            }

            await plugIn.ExecuteTaskAsync(gameContext).ConfigureAwait(false);
            Assert.That(plugIn.IsRunning(gameContext), Is.False);
        }
        finally
        {
            await gameContext.DisposeAsync().ConfigureAwait(false);
        }
    }

    /// <summary>
    /// A passive monster (the Fortune Pouch) doesn't choose its attacker as target, a normal monster does.
    /// </summary>
    [Test]
    public async ValueTask PassiveMonsterDoesNotFightBackAsync()
    {
        var gameContext = GameContextTestHelper.CreateGameContext();
        var player = await PlayerTestHelper.CreatePlayerAsync(gameContext).ConfigureAwait(false);

        var passive = new PassiveMonsterIntelligence();
        passive.RegisterHit(player);
        Assert.That(passive.IsTargetingPlayer(player), Is.False);

        var normal = new BasicMonsterIntelligence();
        normal.RegisterHit(player);
        Assert.That(normal.IsTargetingPlayer(player), Is.True);
    }

    /// <summary>
    /// A ticket which a Fire Flame Ghost drops has one use; the same ticket from another monster keeps its uses.
    /// </summary>
    [Test]
    public async ValueTask GhostTicketHasOneUseAsync()
    {
        var plugIn = new FireFlameGhostInvasionPlugIn { Configuration = FireFlameGhostInvasionConfiguration.Default };
        var gameContext = CreateContext(typeof(FireFlameGhostInvasionPlugIn), plugIn.Configuration, 463);
        try
        {
            plugIn.StartByGameMaster(gameContext);
            await plugIn.ExecuteTaskAsync(gameContext).ConfigureAwait(false);
            await plugIn.ExecuteTaskAsync(gameContext).ConfigureAwait(false);
            var ghost = GetLiving(await gameContext.GetMapAsync(FirstMap).ConfigureAwait(false), 463)[0];
            var killer = await PlayerTestHelper.CreatePlayerAsync(gameContext).ConfigureAwait(false);
            var ticketUses = new FireFlameGhostTicketUsesPlugIn();

            var ticket = new TemporaryItem { Definition = new Persistence.BasicModel.ItemDefinition { Group = 13, Number = 47, Durability = 10 }, Durability = 10 };
            ticketUses.ItemDropping(ghost, killer, ticket, new CancelEventArgs());
            Assert.That(ticket.Durability, Is.EqualTo(1));

            var jewel = new TemporaryItem { Definition = new Persistence.BasicModel.ItemDefinition { Group = 14, Number = 13, Durability = 1 }, Durability = 1 };
            ticketUses.ItemDropping(ghost, killer, jewel, new CancelEventArgs());
            Assert.That(jewel.Durability, Is.EqualTo(1));

            ghost.Definition.Number = 50;
            var otherTicket = new TemporaryItem { Definition = ticket.Definition, Durability = 10 };
            ticketUses.ItemDropping(ghost, killer, otherTicket, new CancelEventArgs());
            Assert.That(otherTicket.Durability, Is.EqualTo(10), "Only the ghost's tickets have one use.");
        }
        finally
        {
            await gameContext.DisposeAsync().ConfigureAwait(false);
        }
    }

    private static Mock<ICashShopRepository> CreateRepository()
    {
        var repository = new Mock<ICashShopRepository>();
        repository
            .Setup(r => r.CreditAsync(It.IsAny<Guid>(), It.IsAny<byte>(), It.IsAny<Guid>(), It.IsAny<CashShopBalance>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CashShopBalance());
        return repository;
    }

    private static async ValueTask<Player> CreateKillerAsync(GameContext gameContext, Guid accountId, ushort mapId)
    {
        var killer = await PlayerTestHelper.CreatePlayerAsync(gameContext).ConfigureAwait(false);
        var account = new Mock<Account>();
        account.As<Persistence.IIdentifiable>().Setup(a => a.Id).Returns(accountId);
        killer.Account = account.Object;
        await (await gameContext.GetMapAsync(mapId).ConfigureAwait(false))!.AddAsync(killer).ConfigureAwait(false);
        return killer;
    }

    private static List<Monster> GetLiving(GameMap? map, short number)
        => map!.GetAttackablesInRange(new Pathfinding.Point(128, 128), 255).OfType<Monster>()
            .Where(m => m.Definition.Number == number && m.IsAlive)
            .ToList();

    private static async ValueTask WaitUntilAsync(Func<bool> condition)
    {
        for (var i = 0; i < 100 && !condition(); i++)
        {
            await Task.Delay(20).ConfigureAwait(false);
        }
    }

    private static async ValueTask KillAsync(Monster monster, Player killer)
    {
        var hit = new HitInfo(1_000_000, 0, DamageAttributes.Undefined);
        await monster.ApplyResolvedHitAsync(killer, hit, new AttackKey(CombatIds.NextActionId(), 0)).ConfigureAwait(false);
        Assert.That(monster.IsAlive, Is.False, "The test hit must kill the monster.");
    }

    private static GameContext CreateContext(Type plugInType, KillAllInvasionConfiguration config, short monsterNumber, InMemoryPersistenceContextProvider? provider = null)
    {
        // The automatically discovered instance is deactivated, because it shares the event
        // state with the instance under test and would advance it by its own timer.
        var gameContext = (GameContext)GameContextTestHelper.CreateGameContext(
            [new PlugInConfiguration { TypeId = plugInType.GUID, IsActive = false }],
            provider);

        gameContext.Configuration.Maps.Add(new Persistence.BasicModel.GameMapDefinition
        {
            Number = (short)SecondMap,
            Name = $"Test map {SecondMap}",
            TerrainData = new byte[ushort.MaxValue + 3],
        });

        var definition = new Persistence.BasicModel.MonsterDefinition
        {
            // An own id, because the monster attributes are cached per definition id (shared with other tests).
            Id = Guid.NewGuid(),
            Number = monsterNumber,
            Designation = $"Monster {monsterNumber}",
            ObjectKind = NpcObjectKind.Monster,
        };
        definition.Attributes.Add(new Persistence.BasicModel.MonsterAttribute
        {
            AttributeDefinition = GameLogic.Attributes.Stats.MaximumHealth,
            Value = 1000,
        });
        gameContext.Configuration.Monsters.Add(definition);

        config.PreStartMessageDelay = TimeSpan.Zero;
        config.Mobs = [new(config.Mobs[0].MonsterId, 10, [FirstMap, SecondMap], SpawnMapStrategy.AllMaps)];
        return gameContext;
    }

    /// <summary>
    /// An in-memory persistence provider with a Cash Shop repository.
    /// </summary>
    private sealed class CashShopProvider : InMemoryPersistenceContextProvider, IPersistenceContextProvider
    {
        private readonly ICashShopRepository _repository;

        public CashShopProvider(ICashShopRepository repository)
        {
            this._repository = repository;
        }

        /// <inheritdoc />
        public ICashShopRepository CreateCashShopRepository() => this._repository;
    }
}

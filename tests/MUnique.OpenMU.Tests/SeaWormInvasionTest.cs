// <copyright file="SeaWormInvasionTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using System.IO;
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
/// Tests the <see cref="SeaWormInvasionPlugIn"/>.
/// </summary>
[TestFixture]
public class SeaWormInvasionTest
{
    private const ushort TestMap = 0;

    private const ushort ZoneTestMap = 5;

    private const short SeaWorm = 50;

    /// <summary>
    /// The default configuration matches the owner's request: 10 Sea Worms on Atlans, on servers 0 and 1,
    /// 15 minutes or until all are killed, no daily time (GM command only), 10 Goblin Points per kill,
    /// and the forbidden zones on Atlans.
    /// </summary>
    [Test]
    public void DefaultConfiguration()
    {
        var config = SeaWormInvasionConfiguration.Default;

        Assert.That(config.TaskDuration, Is.EqualTo(TimeSpan.FromMinutes(15)));
        Assert.That(config.Timetable, Is.Empty);
        Assert.That(config.GameServerIds, Is.EqualTo(new byte[] { 0, 1 }));
        Assert.That(config.WeakerGameServerIds, Is.Empty, "The strength per world isn't decided yet: same on both.");
        Assert.That(config.GoblinPointsPerKill, Is.EqualTo(10));

        var worms = config.Mobs.Single();
        Assert.That(worms.MonsterId, Is.EqualTo(InvasionMonsters.SeaWorm));
        Assert.That(worms.Count, Is.EqualTo(10));
        Assert.That(worms.MapIds, Is.EqualTo(new ushort[] { InvasionMaps.Atlans }));
        Assert.That(worms.IsSpawnOnAllMaps, Is.True);

        Assert.That((string)config.StartMessage, Is.EqualTo("[{mapName}] Sea Worm invasion! The deep waters stir..."));
        Assert.That((string)config.EndMessage, Is.EqualTo("[{mapName}] Sea Worm invasion has ended."));
        Assert.That((string)config.AllKilledMessage, Is.EqualTo("[{mapName}] All Sea Worms have been defeated! The waters are calm again."));

        Assert.That(config.ForbiddenSpawnZones, Has.Count.EqualTo(25));
        Assert.That(config.ForbiddenSpawnZones.All(z => z.MapId == InvasionMaps.Atlans), Is.True);
    }

    /// <summary>
    /// On the real Atlans terrain the Sea Worms spawn only outside the three areas the owner drew:
    /// around the town (top left), in the middle of the left side and in the bottom left corner.
    /// </summary>
    [Test]
    public void AtlansSpawnPointsAreOutsideTheDrawnAreas()
    {
        var terrain = new GameMapTerrain(ReadAtlansTerrain());
        var zones = SeaWormInvasionConfiguration.Default.ForbiddenSpawnZones;

        var points = SeaWormInvasionPlugIn.FindSpawnPoints(terrain, InvasionMaps.Atlans, zones);
        var withoutZones = SeaWormInvasionPlugIn.FindSpawnPoints(terrain, InvasionMaps.Atlans, []);

        Assert.That(points, Has.Length.EqualTo(14329), "The same number of tiles as on the checked map image.");
        Assert.That(withoutZones.Length - points.Length, Is.EqualTo(8629), "The drawn areas take away this many tiles.");
        Assert.That(points.Any(p => zones.Any(z => z.Contains(p.X, p.Y))), Is.False);
        Assert.That(points.All(p => terrain.WalkMap[p.X, p.Y] && !terrain.SafezoneMap[p.X, p.Y]), Is.True);

        // Samples: the three drawn areas have no spawn point, the right half of the map has them.
        Assert.That(points.Any(p => p.X < 70 && p.Y < 70), Is.False, "town area");
        Assert.That(points.Any(p => p.X is >= 40 and < 80 && p.Y is >= 140 and < 180), Is.False, "middle left area");
        Assert.That(points.Any(p => p.X < 60 && p.Y >= 200), Is.False, "bottom left area");
        Assert.That(points.Count(p => p.X >= 128), Is.GreaterThan(5000));
    }

    /// <summary>
    /// A game master start spawns 10 Sea Worms. Killing them gives the killer 10 Goblin Points each; the event keeps
    /// running while one lives and ends when the last one is killed.
    /// </summary>
    [Test]
    public async ValueTask EndsWhenAllAreKilledAndGivesGoblinPointsAsync()
    {
        var repository = new Mock<ICashShopRepository>();
        repository
            .Setup(r => r.CreditAsync(It.IsAny<Guid>(), It.IsAny<byte>(), It.IsAny<Guid>(), It.IsAny<CashShopBalance>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CashShopBalance());
        var (gameContext, plugIn) = CreateContextAndPlugIn(new CashShopProvider(repository.Object));
        try
        {
            var map = (await gameContext.GetMapAsync(TestMap).ConfigureAwait(false))!;
            plugIn.StartByGameMaster(gameContext);
            await plugIn.ExecuteTaskAsync(gameContext).ConfigureAwait(false); // prepare
            Assert.That(plugIn.IsRunning(gameContext), Is.True);
            await plugIn.ExecuteTaskAsync(gameContext).ConfigureAwait(false); // start + spawn

            var worms = GetLiving(map).ToList();
            Assert.That(worms, Has.Count.EqualTo(10));

            var accountId = Guid.NewGuid();
            var killer = await PlayerTestHelper.CreatePlayerAsync(gameContext).ConfigureAwait(false);
            var account = new Mock<Account>();
            account.As<Persistence.IIdentifiable>().Setup(a => a.Id).Returns(accountId);
            killer.Account = account.Object;
            await map.AddAsync(killer).ConfigureAwait(false);

            foreach (var worm in worms.Take(9))
            {
                await KillAsync(worm, killer).ConfigureAwait(false);
            }

            await plugIn.ExecuteTaskAsync(gameContext).ConfigureAwait(false);
            Assert.That(plugIn.IsRunning(gameContext), Is.True, "One Sea Worm is still alive.");

            await KillAsync(worms[9], killer).ConfigureAwait(false);
            await plugIn.ExecuteTaskAsync(gameContext).ConfigureAwait(false);
            Assert.That(plugIn.IsRunning(gameContext), Is.False, "All Sea Worms are dead, so the event ends.");

            var expectedCredit = new CashShopBalance(GoblinPoints: 10);
            await WaitUntilAsync(() => repository.Invocations.Count(i => i.Method.Name == nameof(ICashShopRepository.CreditAsync)) >= 10).ConfigureAwait(false);
            repository.Verify(
                r => r.CreditAsync(accountId, It.IsAny<byte>(), It.IsAny<Guid>(), expectedCredit, It.IsAny<string>(), It.IsAny<CancellationToken>()),
                Times.Exactly(10));
        }
        finally
        {
            await gameContext.DisposeAsync().ConfigureAwait(false);
        }
    }

    /// <summary>
    /// Without killing all Sea Worms the event keeps running; a game master stop ends it and removes them.
    /// </summary>
    [Test]
    public async ValueTask GameMasterStopEndsRunningEventAsync()
    {
        var (gameContext, plugIn) = CreateContextAndPlugIn();
        try
        {
            var map = (await gameContext.GetMapAsync(TestMap).ConfigureAwait(false))!;
            Assert.That(plugIn.StopByGameMaster(gameContext), Is.False, "Nothing runs yet.");

            plugIn.StartByGameMaster(gameContext);
            await plugIn.ExecuteTaskAsync(gameContext).ConfigureAwait(false);
            await plugIn.ExecuteTaskAsync(gameContext).ConfigureAwait(false);
            await plugIn.ExecuteTaskAsync(gameContext).ConfigureAwait(false);
            Assert.That(plugIn.IsRunning(gameContext), Is.True);
            Assert.That(GetLiving(map).Count(), Is.EqualTo(10));

            Assert.That(plugIn.StopByGameMaster(gameContext), Is.True);
            await plugIn.ExecuteTaskAsync(gameContext).ConfigureAwait(false);

            Assert.That(plugIn.IsRunning(gameContext), Is.False);
            Assert.That(GetLiving(map).Count(), Is.Zero);
        }
        finally
        {
            await gameContext.DisposeAsync().ConfigureAwait(false);
        }
    }

    /// <summary>
    /// The Sea Worms don't spawn inside a forbidden zone of their map, but still all spawn elsewhere.
    /// </summary>
    [Test]
    public async ValueTask SeaWormsDoNotSpawnInForbiddenZonesAsync()
    {
        var (gameContext, plugIn) = CreateContextAndPlugIn();
        try
        {
            AddMapWithTown(gameContext, ZoneTestMap);
            plugIn.Configuration!.ForbiddenSpawnZones = [new(ZoneTestMap, 0, 0, 80, 80)];
            plugIn.Configuration.Mobs.Single().MapIds = [ZoneTestMap];

            plugIn.StartByGameMaster(gameContext);
            await plugIn.ExecuteTaskAsync(gameContext).ConfigureAwait(false);
            await plugIn.ExecuteTaskAsync(gameContext).ConfigureAwait(false);

            var map = (await gameContext.GetMapAsync(ZoneTestMap).ConfigureAwait(false))!;
            var worms = GetLiving(map).ToList();
            Assert.That(worms, Has.Count.EqualTo(10));
            Assert.That(worms.Any(w => w.Position.X <= 80 && w.Position.Y <= 80), Is.False);
        }
        finally
        {
            await gameContext.DisposeAsync().ConfigureAwait(false);
        }
    }

    private static byte[] ReadAtlansTerrain()
    {
        var assembly = typeof(Persistence.Initialization.VersionSeasonSix.DataInitialization).Assembly;
        using var stream = assembly.GetManifestResourceStream("MUnique.OpenMU.Persistence.Initialization.Resources.Terrain8.att")
                           ?? throw new InvalidOperationException("The Atlans terrain resource is missing.");
        using var memory = new MemoryStream();
        stream.CopyTo(memory);
        return memory.ToArray();
    }

    private static IEnumerable<Monster> GetLiving(GameMap map)
        => map.GetAttackablesInRange(new Pathfinding.Point(128, 128), 255).OfType<Monster>()
            .Where(m => m.Definition.Number == SeaWorm && m.IsAlive)
            .ToList();

    private static async ValueTask WaitUntilAsync(Func<bool> condition)
    {
        for (var i = 0; i < 100 && !condition(); i++)
        {
            await Task.Delay(20).ConfigureAwait(false);
        }
    }

    private static void AddMapWithTown(GameContext gameContext, ushort number)
    {
        var terrain = new byte[ushort.MaxValue + 3];
        for (var x = 100; x <= 110; x++)
        {
            for (var y = 100; y <= 110; y++)
            {
                terrain[3 + x + (y * 256)] = 1;
            }
        }

        gameContext.Configuration.Maps.Add(new MUnique.OpenMU.Persistence.BasicModel.GameMapDefinition
        {
            Number = (short)number,
            Name = $"Test map {number}",
            TerrainData = terrain,
        });
    }

    private static async ValueTask KillAsync(Monster monster, Player killer)
    {
        var hit = new HitInfo(1_000_000, 0, DamageAttributes.Undefined);
        await monster.ApplyResolvedHitAsync(killer, hit, new AttackKey(CombatIds.NextActionId(), 0)).ConfigureAwait(false);
        Assert.That(monster.IsAlive, Is.False, "The test hit must kill the monster.");
    }

    private static (GameContext GameContext, SeaWormInvasionPlugIn PlugIn) CreateContextAndPlugIn(InMemoryPersistenceContextProvider? provider = null)
    {
        // The automatically discovered instance is deactivated, because it shares the event
        // state with the instance under test and would advance it by its own timer.
        var gameContext = (GameContext)GameContextTestHelper.CreateGameContext(
            [
                new PlugInConfiguration
                {
                    TypeId = typeof(SeaWormInvasionPlugIn).GUID,
                    IsActive = false,
                },
            ],
            provider);

        var definition = new MUnique.OpenMU.Persistence.BasicModel.MonsterDefinition
        {
            // An own id, because the monster attributes are cached per definition id (shared with other tests).
            Id = Guid.NewGuid(),
            Number = SeaWorm,
            Designation = "Sea Worm",
            ObjectKind = NpcObjectKind.Monster,
        };
        definition.Attributes.Add(new MUnique.OpenMU.Persistence.BasicModel.MonsterAttribute
        {
            AttributeDefinition = GameLogic.Attributes.Stats.MaximumHealth,
            Value = 1000,
        });
        gameContext.Configuration.Monsters.Add(definition);

        var config = SeaWormInvasionConfiguration.Default;
        config.PreStartMessageDelay = TimeSpan.Zero;
        config.Mobs.Single().MapIds = [TestMap];
        config.ForbiddenSpawnZones = [];
        return (gameContext, new SeaWormInvasionPlugIn { Configuration = config });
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

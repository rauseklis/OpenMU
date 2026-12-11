// <copyright file="DevilSquareRankingTests.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using System.Reflection;
using Moq;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.MiniGames;

/// <summary>
/// Tests the ranking at the end of a devil square.
/// </summary>
[TestFixture]
public class DevilSquareRankingTests
{
    private const int FirstPlaceMoney = 1000;
    private const int SecondPlaceMoney = 10;

    /// <summary>
    /// The player with the highest score gets the reward of the first rank.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task HighestScoreGetsFirstPlaceAsync()
    {
        var gameContext = GameContextTestHelper.CreateGameContext();
        var best = await PlayerTestHelper.CreatePlayerAsync(gameContext).ConfigureAwait(false);
        var idle = await PlayerTestHelper.CreatePlayerAsync(gameContext).ConfigureAwait(false);
        best.SelectedCharacter!.Name = "best";
        idle.SelectedCharacter!.Name = "idle";
        gameContext.Configuration.MaximumInventoryMoney = int.MaxValue;
        best.Money = 0;
        idle.Money = 0;

        var definition = CreateDefinition();
        var mapInitializer = new Mock<IMapInitializer>();
        mapInitializer.Setup(m => m.CreateGameMap(It.IsAny<GameMapDefinition>()))
            .Returns<GameMapDefinition>(map => new GameMap(map, TimeSpan.FromMinutes(1), 16));
        await using var game = new DevilSquareContext(new MiniGameMapKey(0, 1, string.Empty), definition, gameContext, mapInitializer.Object);

        var players = new List<Player> { idle, best };
        await InvokeAsync(game, "OnGameStartAsync", players).ConfigureAwait(false);

        // One monster killed by the best player.
        var onMonsterDied = typeof(DevilSquareContext).GetMethod("OnMonsterDied", BindingFlags.Instance | BindingFlags.NonPublic)!;
        onMonsterDied.Invoke(game, [null, new DeathInformation(best.Id, best.Name, default, 0)]);

        await InvokeAsync(game, "GameEndedAsync", players).ConfigureAwait(false);

        Assert.That(best.Money, Is.EqualTo(FirstPlaceMoney));
        Assert.That(idle.Money, Is.EqualTo(SecondPlaceMoney));
    }

    private static ValueTask InvokeAsync(DevilSquareContext game, string method, ICollection<Player> players)
        => (ValueTask)typeof(DevilSquareContext).GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(game, [players])!;

    private static MiniGameDefinition CreateDefinition()
    {
        MiniGameReward Reward(int rank, int money)
        {
            var reward = new Mock<MiniGameReward>();
            reward.SetupAllProperties();
            reward.Object.Rank = rank;
            reward.Object.RewardType = MiniGameRewardType.Money;
            reward.Object.RewardAmount = money;
            return reward.Object;
        }

        var definition = new Mock<MiniGameDefinition>();
        definition.SetupAllProperties();
        definition.SetupGet(d => d.Rewards).Returns(new List<MiniGameReward> { Reward(1, FirstPlaceMoney), Reward(2, SecondPlaceMoney) });
        definition.SetupGet(d => d.SpawnWaves).Returns(new List<MiniGameSpawnWave>());
        definition.SetupGet(d => d.ChangeEvents).Returns(new List<MiniGameChangeEvent>());
        definition.SetupGet(d => d.Entrance).Returns(new ExitGate { Map = new GameMapDefinition { Number = 0 } });
        definition.Object.Type = MiniGameType.DevilSquare;
        definition.Object.GameLevel = 1;
        definition.Object.MapCreationPolicy = MiniGameMapCreationPolicy.Shared;
        definition.Object.EnterDuration = TimeSpan.FromMinutes(2);
        definition.Object.GameDuration = TimeSpan.FromMinutes(5);
        definition.Object.ExitDuration = TimeSpan.FromMinutes(1);
        definition.Object.MaximumPlayerCount = 10;
        return definition.Object;
    }
}

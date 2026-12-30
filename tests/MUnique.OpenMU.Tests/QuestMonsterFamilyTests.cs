// <copyright file="QuestMonsterFamilyTests.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using Moq;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Configuration.Items;
using MUnique.OpenMU.DataModel.Configuration.Quests;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.GameLogic.PlayerActions.Quests;

/// <summary>
/// Tests that the story quests count the same monster of any Kalima.
/// </summary>
[TestFixture]
public class QuestMonsterFamilyTests
{
    /// <summary>
    /// A story quest for a Kalima monster counts its kills in every Kalima, other quests count only the exact monster.
    /// </summary>
    /// <param name="group">The quest group.</param>
    /// <param name="required">The number of the asked monster.</param>
    /// <param name="killed">The number of the killed monster.</param>
    /// <param name="counts">Whether the kill counts.</param>
    [TestCase(102, 147, 147, true)]
    [TestCase(102, 147, 331, true)]
    [TestCase(103, 161, 275, true)]
    [TestCase(102, 147, 178, false)]
    [TestCase(102, 62, 60, false)]
    [TestCase(101, 147, 331, false)]
    public void CountsTheFamilyForStoryQuestsOnly(short group, short required, short killed, bool counts)
    {
        var requiredMonster = new MUnique.OpenMU.Persistence.BasicModel.MonsterDefinition { Id = Guid.NewGuid(), Number = required };
        var killedMonster = required == killed
            ? requiredMonster
            : new MUnique.OpenMU.Persistence.BasicModel.MonsterDefinition { Id = Guid.NewGuid(), Number = killed };
        var quest = new MUnique.OpenMU.Persistence.BasicModel.QuestDefinition { Group = group };

        Assert.That(QuestMonsterFamily.Counts(quest, requiredMonster, killedMonster), Is.EqualTo(counts));
    }

    /// <summary>
    /// A story quest item of a monster of Kalima 1 also drops from the same monster in a higher Kalima.
    /// </summary>
    [Test]
    public async ValueTask StoryItemsDropInEveryKalimaAsync()
    {
        MonsterDefinition Monster(short number)
        {
            var mock = new Mock<MonsterDefinition>();
            mock.SetupAllProperties();
            mock.Setup(m => m.DropItemGroups).Returns(new List<DropItemGroup>());
            mock.Setup(m => m.Attributes).Returns(new List<MonsterAttribute>());
            mock.Object.Number = number;
            mock.Object.NumberOfMaximumItemDrops = 1;
            mock.Object.ObjectKind = NpcObjectKind.Monster;
            mock.Object.Attributes.Add(new MonsterAttribute { AttributeDefinition = Stats.Level, Value = 100 });
            return mock.Object;
        }

        var shard = new Mock<ItemDefinition>();
        shard.SetupAllProperties();
        shard.Object.Group = 14;
        shard.Object.Number = 222;
        shard.Object.Durability = 50;
        shard.Object.IsQuestItem = true;
        shard.Setup(d => d.PossibleItemOptions).Returns(new List<ItemOptionDefinition>());

        var group = new Mock<DropItemGroup>();
        group.SetupAllProperties();
        group.Object.Chance = 1.0;
        group.Object.ItemType = SpecialItemType.None;
        group.Object.Monster = Monster(147);
        group.Object.ItemLevel = 0;
        group.Setup(g => g.PossibleItems).Returns(new List<ItemDefinition> { shard.Object });

        var configuration = new Mock<GameConfiguration>();
        configuration.Setup(c => c.Items).Returns(new List<ItemDefinition>());
        var randomizer = new Mock<IRandomizer>();
        randomizer.Setup(r => r.NextInt(It.IsAny<int>(), It.IsAny<int>())).Returns(0);
        randomizer.Setup(r => r.NextDouble()).Returns(0.5);

        var player = await PlayerTestHelper.CreatePlayerAsync().ConfigureAwait(false);
        player.CurrentMap!.Definition.DropItemGroups.Add(group.Object);
        var generator = new DefaultDropGenerator(configuration.Object, randomizer.Object);

        var (inKalima6, _) = await generator.GenerateItemDropsAsync(Monster(271), 1, player).ConfigureAwait(false);
        var (otherMonster, _) = await generator.GenerateItemDropsAsync(Monster(272), 1, player).ConfigureAwait(false);

        Assert.That(inKalima6.Select(i => i.Definition), Is.EqualTo(new[] { shard.Object }));
        Assert.That(otherMonster, Is.Empty);
    }
}

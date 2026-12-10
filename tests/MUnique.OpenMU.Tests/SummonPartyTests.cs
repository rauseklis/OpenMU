// <copyright file="SummonPartyTests.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.PlayerActions.Skills;
using MUnique.OpenMU.Pathfinding;

/// <summary>
/// The party summon is only completed when the caster stayed where it was started.
/// </summary>
[TestFixture]
public class SummonPartyTests
{
    private const ushort SummonSkillNumber = 63;

    /// <summary>
    /// Casts the summon and checks whether the party member got moved after the countdown.
    /// </summary>
    /// <param name="casterLeaves">If set to <c>true</c>, the caster changes the map during the countdown.</param>
    /// <returns>The task.</returns>
    [TestCase(false)]
    [TestCase(true)]
    public async Task SummonNeedsTheCasterToStayOnTheMapAsync(bool casterLeaves)
    {
        var caster = await PlayerTestHelper.CreatePlayerAsync().ConfigureAwait(false);
        var member = await PlayerTestHelper.CreatePlayerAsync(caster.GameContext).ConfigureAwait(false);
        Mock.Get(caster.GameContext.Configuration).Setup(c => c.WarpList).Returns(new List<WarpInfo>());
        foreach (var player in new[] { caster, member })
        {
            await player.ClientReadyAfterMapChangeAsync().ConfigureAwait(false);
            await player.PlayerState.TryAdvanceToAsync(PlayerState.EnteredWorld).ConfigureAwait(false);
            player.IsAlive = true;
            Assert.That(player.CurrentMap, Is.Not.Null);
        }

        var party = new Party(new PartyManager(5, new NullLogger<Party>()), 5, new NullLogger<Party>());
        await party.AddAsync(caster).ConfigureAwait(false);
        await party.AddAsync(member).ConfigureAwait(false);
        var skill = caster.PersistenceContext.CreateNew<Skill>();
        skill.Number = (short)SummonSkillNumber;
        await caster.SkillList!.AddLearnedSkillAsync(skill).ConfigureAwait(false);
        caster.Position = new Point(100, 100);
        member.Position = new Point(10, 10);

        await new SummonPartySkillPlugin().PerformSkillAsync(caster, caster, SummonSkillNumber).ConfigureAwait(false);
        if (casterLeaves)
        {
            await Task.Delay(500).ConfigureAwait(false);
            var otherMap = caster.PersistenceContext.CreateNew<GameMapDefinition>();
            otherMap.Number = 1;
            otherMap.TerrainData = new byte[ushort.MaxValue + 3];
            caster.GameContext.Configuration.Maps.Add(otherMap);
            await caster.WarpToAsync(new ExitGate { Map = otherMap, X1 = 200, X2 = 200, Y1 = 200, Y2 = 200 }).ConfigureAwait(false);
            await caster.ClientReadyAfterMapChangeAsync().ConfigureAwait(false);
        }

        await Task.Delay(7000).ConfigureAwait(false);

        Assert.That(member.Position.X, casterLeaves ? Is.EqualTo(10) : Is.GreaterThan(50));
    }
}

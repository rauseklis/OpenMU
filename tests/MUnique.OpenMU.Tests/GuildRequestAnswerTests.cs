// <copyright file="GuildRequestAnswerTests.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.GuildWar;
using MUnique.OpenMU.GameLogic.PlayerActions.Guild;
using MUnique.OpenMU.GameLogic.Views.Guild;
using MUnique.OpenMU.Interfaces;

/// <summary>
/// Checks who can answer guild requests, and when.
/// </summary>
[TestFixture]
public class GuildRequestAnswerTests
{
    /// <summary>
    /// A guild war can't be accepted by a normal guild member.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task OnlyTheGuildMasterCanAcceptAWarAsync()
    {
        var (requester, target) = await CreateWarRequestAsync().ConfigureAwait(false);
        target.GuildStatus = new GuildMemberStatus(2, GuildPosition.NormalMember);

        await new GuildWarAnswerAction().ProcessAnswerAsync(target, true).ConfigureAwait(false);

        Assert.That(target.GuildWarContext!.State, Is.EqualTo(GuildWarState.Requested));
        Assert.That(requester.GuildWarContext!.State, Is.EqualTo(GuildWarState.Requested));
    }

    /// <summary>
    /// After the war started, further answers change nothing.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task AWarCanOnlyBeAnsweredOnceAsync()
    {
        var (requester, target) = await CreateWarRequestAsync().ConfigureAwait(false);
        var action = new GuildWarAnswerAction();
        await action.ProcessAnswerAsync(target, true).ConfigureAwait(false);
        Assert.That(target.GuildWarContext!.State, Is.EqualTo(GuildWarState.Started));

        await action.ProcessAnswerAsync(target, false).ConfigureAwait(false);

        Assert.That(target.GuildWarContext, Is.Not.Null);
        Assert.That(requester.GuildWarContext, Is.Not.Null);
    }

    /// <summary>
    /// Leaving the world with a character drops its open requests.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task SwitchingTheCharacterDropsOpenRequestsAsync()
    {
        var (requester, target) = await CreateWarRequestAsync().ConfigureAwait(false);
        target.PendingAllianceRequest = (requester, GuildRelationshipType.Alliance, GuildRelationshipRequestType.Join);

        await target.SetSelectedCharacterAsync(null).ConfigureAwait(false);

        Assert.That(target.PendingAllianceRequest.Player, Is.Null);
        Assert.That(target.GuildWarContext, Is.Null);
        Assert.That(requester.GuildWarContext, Is.Null);
    }

    private static async Task<(Player Requester, Player Target)> CreateWarRequestAsync()
    {
        var requester = await PlayerTestHelper.CreatePlayerAsync().ConfigureAwait(false);
        var target = await PlayerTestHelper.CreatePlayerAsync(requester.GameContext).ConfigureAwait(false);
        requester.GuildStatus = new GuildMemberStatus(1, GuildPosition.GuildMaster);
        target.GuildStatus = new GuildMemberStatus(2, GuildPosition.GuildMaster);
        var score = new GuildWarScore { FirstGuildName = "Second", SecondGuildName = "First", MaximumScore = 20 };
        target.GuildWarContext = new GuildWarContext(GuildWarType.Normal, score, GuildWarTeam.First, requester);
        requester.GuildWarContext = new GuildWarContext(GuildWarType.Normal, score, GuildWarTeam.Second, null);
        return (requester, target);
    }
}

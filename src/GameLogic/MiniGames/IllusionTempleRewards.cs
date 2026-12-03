// <copyright file="IllusionTempleRewards.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.MiniGames;

using Microsoft.Extensions.Logging;
using MUnique.OpenMU.GameLogic.JewelBank;
using MUnique.OpenMU.GameLogic.PlugIns.PeriodicTasks;
using MUnique.OpenMU.GameLogic.Views.JewelBank;
using MUnique.OpenMU.Persistence.JewelBank;

/// <summary>
/// The rewards of the winners of the illusion temple: experience (master experience in the master temple),
/// Jewels of Chaos and extra items, of which the number grows with the temple. The items go to the Jewel Bank,
/// because the winner leaves the temple right after the result.
/// </summary>
public static class IllusionTempleRewards
{
    /// <summary>
    /// The Jewel of Chaos.
    /// </summary>
    public static readonly IllusionTempleRewardItem JewelOfChaos = new() { Name = "Jewel of Chaos", Group = 12, Number = 15 };

    /// <summary>
    /// Gets the configuration of the illusion temple, which is the configuration of its start plug-in.
    /// </summary>
    /// <param name="gameContext">The game context. It can be <c>null</c> while the event is still being created.</param>
    /// <returns>The configuration, or the default configuration if the plug-in isn't configured.</returns>
    public static IllusionTempleStartConfiguration GetConfiguration(IGameContext? gameContext)
    {
        return (gameContext?.PlugInManager.GetStrategy<MiniGameType, IPeriodicMiniGameStartPlugIn>(MiniGameType.IllusionTemple) as IllusionTempleStartPlugIn)?.Configuration
               ?? IllusionTempleStartConfiguration.Default;
    }

    /// <summary>
    /// Picks the reward items of a winner of the specified temple.
    /// </summary>
    /// <param name="configuration">The configuration.</param>
    /// <param name="templeNumber">The number of the temple, starting at 1.</param>
    /// <param name="random">Returns a random number between 0 (inclusive) and the given maximum (exclusive).</param>
    /// <returns>The reward items: first the Jewels of Chaos, then the extra items.</returns>
    public static IReadOnlyList<IllusionTempleRewardItem> PickItems(IllusionTempleStartConfiguration configuration, int templeNumber, Func<int, int> random)
    {
        var items = new List<IllusionTempleRewardItem>();
        for (var i = 0; i < configuration.ChaosRewardCount; i++)
        {
            items.Add(JewelOfChaos);
        }

        var pool = configuration.ExtraRewardItems;
        if (pool.Count > 0)
        {
            for (var i = 0; i < configuration.GetExtraRewardCount(templeNumber); i++)
            {
                items.Add(pool[random(pool.Count)]);
            }
        }

        return items;
    }

    /// <summary>
    /// Gives the experience to a winner.
    /// </summary>
    /// <param name="player">The winner.</param>
    /// <param name="configuration">The configuration.</param>
    /// <param name="templeNumber">The number of the temple, starting at 1.</param>
    /// <returns>The experience which the winner really got (normal or master experience).</returns>
    public static async ValueTask<int> GiveExperienceAsync(Player player, IllusionTempleStartConfiguration configuration, int templeNumber)
    {
        var amount = (int)Math.Clamp(configuration.GetExperienceReward(templeNumber), 0, int.MaxValue);
        if (amount <= 0 || player.SelectedCharacter is not { } character)
        {
            return 0;
        }

        if (templeNumber == configuration.MasterExperienceTemple && character.CharacterClass?.IsMasterClass == true)
        {
            var masterBefore = character.MasterExperience;
            await player.AddMasterExperienceRewardAsync(amount).ConfigureAwait(false);
            return (int)Math.Clamp(character.MasterExperience - masterBefore, 0, int.MaxValue);
        }

        var before = character.Experience;
        await player.AddExperienceAsync(amount, null).ConfigureAwait(false);
        return (int)Math.Clamp(character.Experience - before, 0, int.MaxValue);
    }

    /// <summary>
    /// Gives the reward items to a winner. They are put into his Jewel Bank. If that's not possible
    /// (e.g. the Jewel Bank isn't available), they are dropped where he stands and only he can pick them up.
    /// </summary>
    /// <param name="player">The winner.</param>
    /// <param name="items">The items.</param>
    /// <param name="logger">The logger.</param>
    /// <returns>The task.</returns>
    public static async ValueTask GiveItemsAsync(Player player, IReadOnlyList<IllusionTempleRewardItem> items, ILogger logger)
    {
        foreach (var group in items.GroupBy(item => (item.Group, item.Number, item.Level)))
        {
            var count = group.Count();
            if (await TryCreditToJewelBankAsync(player, group.Key.Group, group.Key.Number, group.Key.Level, count, logger).ConfigureAwait(false))
            {
                continue;
            }

            for (var i = 0; i < count; i++)
            {
                await DropAsync(player, group.First(), logger).ConfigureAwait(false);
            }
        }
    }

    private static async ValueTask<bool> TryCreditToJewelBankAsync(Player player, byte group, short number, byte level, int count, ILogger logger)
    {
        try
        {
            if (JewelBankKinds.Find(group, number, level) is not { } kind
                || JewelBankService.GetIdentity(player) is not { } who
                || JewelBankService.Create(player) is not { } service)
            {
                return false;
            }

            if (await service.CreditPickupAsync(who.AccountId, who.CharacterId, kind.Code, count).ConfigureAwait(false) is not { } newCount)
            {
                return false;
            }

            logger.LogInformation("Illusion temple reward: {Count} x {Item} went to the Jewel Bank of {Player}.", count, kind.Name, player);
            try
            {
                await player.InvokeViewPlugInAsync<IJewelBankPickupPlugIn>(p => p.JewelBankPickupAsync(kind.Code, (uint)count, (ulong)newCount)).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "The illusion temple reward of {Player} is in the Jewel Bank, but the client could not be notified.", player);
            }

            return true;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "The illusion temple reward of {Player} could not be put into the Jewel Bank; it's dropped instead.", player);
            return false;
        }
    }

    private static async ValueTask DropAsync(Player player, IllusionTempleRewardItem rewardItem, ILogger logger)
    {
        var definition = player.GameContext.Configuration.Items.FirstOrDefault(item => item.Group == rewardItem.Group && item.Number == rewardItem.Number);
        if (definition is null || player.CurrentMap is not { } map)
        {
            logger.LogWarning("The illusion temple reward {Item} of {Player} could not be given.", rewardItem, player);
            return;
        }

        var item = new TemporaryItem
        {
            Definition = definition,
            Level = rewardItem.Level,
            Durability = 1,
        };
        var droppedItem = new DroppedItem(item, player.Position, map, player, player.GetAsEnumerable(), false, TimeSpan.FromMinutes(2));
        await map.AddAsync(droppedItem).ConfigureAwait(false);
        logger.LogInformation("Illusion temple reward: {Item} was dropped for {Player}.", rewardItem, player);
    }
}

// <copyright file="BattlegroundNpcPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.MiniGames.Battlegrounds;

using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.GameLogic.NPC;
using MUnique.OpenMU.GameLogic.PlugIns;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Puts the sign-up NPC of the battleground into Devias. It's only added at runtime and only on the
/// server with the id 0, so nothing is written into the configuration.
/// </summary>
[PlugIn]
[Display(Name = nameof(BattlegroundNpcSpawnPlugIn), Description = "Places the battleground sign-up NPC in Devias (server 0 only).")]
[Guid("7C1B9F0E-4A55-4B7B-9D3E-5B2E0A6C9F11")]
public sealed class BattlegroundNpcSpawnPlugIn : IPeriodicTaskPlugIn
{
    /// <summary>
    /// The number of the NPC (Little Santa Red). Its model shows in the client; the Santa Village ones are told apart by the map.
    /// </summary>
    public const short NpcNumber = 470;

    /// <summary>
    /// The number of the map with the NPC (Devias).
    /// </summary>
    public const short NpcMapNumber = 2;

    private readonly ConditionalWeakTable<IGameContext, object> _spawned = new();

    /// <inheritdoc />
    public async ValueTask ExecuteTaskAsync(GameContext gameContext)
    {
        if (gameContext is not IGameServerContext { Id: 0 }
            || !this._spawned.TryAdd(gameContext, new object()))
        {
            return;
        }

        if (gameContext.Configuration.Monsters.FirstOrDefault(m => m.Number == NpcNumber) is not { } definition
            || await gameContext.GetMapAsync((ushort)NpcMapNumber).ConfigureAwait(false) is not { } map)
        {
            return;
        }

        var area = new MonsterSpawnArea
        {
            MonsterDefinition = definition,
            GameMap = map.Definition,
            Quantity = 1,
            Direction = Direction.SouthWest,
            X1 = 218,
            X2 = 218,
            Y1 = 51,
            Y2 = 51,
        };
        var npc = new NonPlayerCharacter(area, definition, map);
        npc.Initialize();
        await map.AddAsync(npc).ConfigureAwait(false);
        npc.OnSpawn();
    }

    /// <inheritdoc />
    public void ForceStart()
    {
        // The NPC is placed once, there is nothing to force.
    }
}

/// <summary>
/// Signs players up for the battleground, when they talk to the NPC.
/// </summary>
[PlugIn]
[Display(Name = nameof(BattlegroundNpcTalkPlugIn), Description = "Signs a player up for the battleground.")]
[Guid("0E3A6D52-8C7A-4C0F-B6B1-2A9E4F7D1C22")]
public sealed class BattlegroundNpcTalkPlugIn : IPlayerTalkToNpcPlugIn
{
    private static readonly TimeSpan ClickCooldown = TimeSpan.FromSeconds(3);

    private const int MinimumLevel = 200;

    private readonly ConditionalWeakTable<Player, StrongBox<long>> _lastClicks = new();

    /// <inheritdoc />
    public async ValueTask PlayerTalksToNpcAsync(Player player, NonPlayerCharacter npc, NpcTalkEventArgs eventArgs)
    {
        if (npc.Definition.Number != BattlegroundNpcSpawnPlugIn.NpcNumber
            || npc.CurrentMap.Definition.Number != BattlegroundNpcSpawnPlugIn.NpcMapNumber
            || player.GameContext is not IGameServerContext { Id: 0 })
        {
            return;
        }

        eventArgs.HasBeenHandled = true;

        if (player.Level < MinimumLevel)
        {
            await player.ShowBlueMessageAsync($"You need level {MinimumLevel} to join the Arena PvP event.").ConfigureAwait(false);
            return;
        }

        // A second click right after the first one would take the sign-up back at once.
        var now = Environment.TickCount64;
        var lastClick = this._lastClicks.GetOrCreateValue(player);
        if (now - lastClick.Value < ClickCooldown.TotalMilliseconds)
        {
            await player.ShowBlueMessageAsync("Please wait 3 seconds before clicking again.").ConfigureAwait(false);
            return;
        }

        lastClick.Value = now;
        var (isSignedUp, count) = BattlegroundSignup.Of(player.GameContext).Toggle(player);
        var message = isSignedUp
            ? $"You signed up for the Arena PvP event. Signed up: {count}."
            : $"You left the Arena PvP event list. Signed up: {count}.";
        await player.ShowBlueMessageAsync(message).ConfigureAwait(false);
    }
}

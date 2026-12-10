// <copyright file="InstantMoveAction.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlayerActions;

using MUnique.OpenMU.GameLogic.AntiCheat;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.GameLogic.Views.World;
using MUnique.OpenMU.Pathfinding;

/// <summary>
/// Handles a client's request to move its character without walking, which some skills do.
/// </summary>
public class InstantMoveAction
{
    /// <summary>
    /// The longest distance which one instant move of the game client can cover.
    /// </summary>
    public const int MaximumDistance = 15;

    private static readonly short[] ImmobilizingEffects =
    {
        0x39, // Stone
        0x3D, // Stun
        0x48, // Sleep
        0x92, // Freeze
        0x93, // Earth Binds
    };

    /// <summary>
    /// Moves the player to the target, if the character is able to get there.
    /// Otherwise the client is told where the character still is.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <param name="target">The requested target.</param>
    public async ValueTask MoveAsync(Player player, Point target)
    {
        if (player.CurrentMap is not { } map || player.Attributes is not { } attributes)
        {
            return;
        }

        if (!player.IsAlive
            || player.IsTeleporting
            || attributes[Stats.IsStunned] > 0
            || attributes[Stats.IsAsleep] > 0
            || player.MagicEffectList.ContainsAnyEffect(ImmobilizingEffects)
            || !map.Terrain.WalkMap[target.X, target.Y]
            || !player.IsInRange(target, MaximumDistance))
        {
            player.Logger.LogInformation("[AC] rule=move.instant action=refuse player={Player} from={From} to={To}", player, player.Position, target);
            await player.InvokeViewPlugInAsync<IObjectMovedPlugIn>(p => p.ObjectMovedAsync(player, MoveType.Instant)).ConfigureAwait(false);
            return;
        }

        if (InstantMoveBudget.ShouldRefuse(AntiCheatState.GetConfiguration(player.GameContext), player.Logger, player, player.Account?.LoginName ?? string.Empty, player.GetDistanceTo(target), DateTime.UtcNow))
        {
            await player.InvokeViewPlugInAsync<IObjectMovedPlugIn>(p => p.ObjectMovedAsync(player, MoveType.Instant)).ConfigureAwait(false);
            return;
        }

        await player.MoveAsync(target).ConfigureAwait(false);
    }
}

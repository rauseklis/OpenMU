// <copyright file="MonsterPushExtensions.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.NPC;

using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.GameLogic.Views.World;
using MUnique.OpenMU.Pathfinding;

/// <summary>
/// Extensions to push players away from monsters, like the knock-back of the monster skills of the original game.
/// </summary>
internal static class MonsterPushExtensions
{
    /// <summary>
    /// A player who attacked within this time counts as fighting.
    /// </summary>
    private static readonly TimeSpan AttackPause = TimeSpan.FromSeconds(2);

    /// <summary>
    /// Determines whether the player is walking or attacking. Moving such a player would interrupt that action.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <returns><see langword="true"/>, if the player shouldn't be moved.</returns>
    public static bool IsBusy(this Player player)
    {
        return player.IsWalking || DateTime.UtcNow - player.LastAttackTime < AttackPause;
    }

    /// <summary>
    /// Gets the chance that a lightning hit of a monster pushes a player: 50 % without lightning resistance,
    /// 25 % with a Pendant of Lighting +0 (resistance 1), 10 % with a +4 one (resistance 5) and above.
    /// </summary>
    /// <param name="resistance">The lightning resistance of the player.</param>
    /// <returns>The chance.</returns>
    public static double GetLightningPushChance(float resistance)
    {
        if (resistance <= 1)
        {
            return 0.5 - (Math.Max(0, resistance) * 0.25);
        }

        return Math.Max(0.1, 0.25 - ((resistance - 1) * 0.15 / 4));
    }

    /// <summary>
    /// Moves the target of a lightning skill of a monster by one field. A walking player steps aside and
    /// keeps walking. Targets which are no players are moved whenever the resistance didn't block the hit.
    /// </summary>
    /// <param name="target">The target.</param>
    /// <param name="resistance">The lightning resistance of the target.</param>
    public static async ValueTask MoveByMonsterLightningAsync(this IAttackable target, float resistance)
    {
        if (target is not Player player)
        {
            if (Rand.NextRandomBool(1 / (resistance + 1)))
            {
                await target.MoveRandomlyAsync().ConfigureAwait(false);
            }

            return;
        }

        if (!Rand.NextRandomBool(GetLightningPushChance(resistance)) || player.CurrentMap is not { } map)
        {
            return;
        }

        int offsetX;
        int offsetY;
        do
        {
            offsetX = Rand.NextInt(-1, 2);
            offsetY = Rand.NextInt(-1, 2);
        }
        while (offsetX == 0 && offsetY == 0);

        if (player.IsWalking)
        {
            // Moving the player on the server would end the walk on the client and set it back
            // to the position on the server, which is a few fields behind.
            await player.InvokeViewPlugInAsync<IShowPushNudgePlugIn>(p => p.NudgeAsync(offsetX, offsetY)).ConfigureAwait(false);
            return;
        }

        var x = (byte)(player.Position.X + offsetX);
        var y = (byte)(player.Position.Y + offsetY);
        if (map.Terrain.AIgrid[x, y] == 1)
        {
            await player.MoveAsync(new Point(x, y)).ConfigureAwait(false);
        }
    }

    /// <summary>
    /// Pushes a player away from the monster, field by field, until the distance is reached or
    /// the next field isn't walkable or part of a safezone.
    /// Stunned and frozen players aren't pushed, and neither are walking or attacking players.
    /// </summary>
    /// <param name="monster">The monster.</param>
    /// <param name="player">The player which is pushed.</param>
    /// <param name="distance">The maximum number of fields the player is pushed.</param>
    public static async ValueTask PushAwayAsync(this Monster monster, Player player, int distance)
    {
        if (distance <= 0
            || !player.IsAlive
            || player.IsBusy()
            || player.Attributes is not { } attributes
            || attributes[Stats.IsStunned] > 0
            || attributes[Stats.IsFrozen] > 0)
        {
            return;
        }

        var target = monster.CurrentMap.Terrain.GetPointAwayFrom(monster.Position, player.Position, distance);
        if (target != player.Position)
        {
            await player.MoveAsync(target).ConfigureAwait(false);
        }
    }

    /// <summary>
    /// Gets the point which is up to the specified distance away from the origin, in the direction from the origin to the start.
    /// It stops before fields which aren't walkable or part of a safezone.
    /// </summary>
    /// <param name="terrain">The terrain.</param>
    /// <param name="origin">The origin, from which the point is away.</param>
    /// <param name="start">The start point.</param>
    /// <param name="distance">The maximum number of fields.</param>
    /// <param name="canWalkOn">An optional additional condition for the fields, e.g. the walkable fields of a monster.</param>
    /// <returns>The point.</returns>
    public static Point GetPointAwayFrom(this GameMapTerrain terrain, Point origin, Point start, int distance, Func<Point, bool>? canWalkOn = null)
    {
        var direction = origin.GetDirectionTo(start);
        if (direction == Direction.Undefined)
        {
            direction = (Direction)Rand.NextInt(1, 9);
        }

        var target = start;
        for (var i = 0; i < distance; i++)
        {
            var next = target.CalculateTargetPoint(direction);
            if (!terrain.WalkMap[next.X, next.Y]
                || terrain.SafezoneMap[next.X, next.Y]
                || canWalkOn?.Invoke(next) == false)
            {
                break;
            }

            target = next;
        }

        return target;
    }
}

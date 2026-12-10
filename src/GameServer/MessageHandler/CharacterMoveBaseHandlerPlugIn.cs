// <copyright file="CharacterMoveBaseHandlerPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameServer.MessageHandler;

using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.PlayerActions;
using MUnique.OpenMU.Network.Packets.ClientToServer;
using MUnique.OpenMU.Pathfinding;

/// <summary>
/// Abstract packet handler for move packets.
/// </summary>
internal abstract class CharacterMoveBaseHandlerPlugIn : IPacketHandlerPlugIn
{
    private readonly InstantMoveAction _moveAction = new();

    /// <inheritdoc/>
    public bool IsEncryptionExpected => false;

    /// <inheritdoc/>
    public abstract byte Key { get; }

    /// <inheritdoc/>
    public async ValueTask HandlePacketAsync(Player player, Memory<byte> packet)
    {
        if (packet.Length < InstantMoveRequest.Length)
        {
            return;
        }

        InstantMoveRequest moveRequest = packet;
        await this._moveAction.MoveAsync(player, new Point(moveRequest.TargetX, moveRequest.TargetY)).ConfigureAwait(false);
    }
}
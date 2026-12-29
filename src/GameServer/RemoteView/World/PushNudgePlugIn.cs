// <copyright file="PushNudgePlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameServer.RemoteView.World;

using System.ComponentModel.DataAnnotations;
using System.Runtime.InteropServices;
using MUnique.OpenMU.GameLogic.Views;
using MUnique.OpenMU.GameLogic.Views.World;
using MUnique.OpenMU.Network;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Sends the push of a walking player. It's the "object moved" message with two more bytes, the offset plus one.
/// Its position fields hold the current position on the server, so an older client just moves there.
/// </summary>
[PlugIn]
[Display(Name = "Push nudge", Description = "Pushes a walking player one field aside without ending the walk.")]
[Guid("B7D24E61-0A8C-4F35-9C1B-5E62A7D0C4F8")]
public class PushNudgePlugIn : IShowPushNudgePlugIn
{
    private const byte InstantMoveCode = 0x15;
    private const int Length = 9;

    private readonly RemotePlayer _player;

    /// <summary>
    /// Initializes a new instance of the <see cref="PushNudgePlugIn"/> class.
    /// </summary>
    /// <param name="player">The player.</param>
    public PushNudgePlugIn(RemotePlayer player) => this._player = player;

    /// <inheritdoc />
    public async ValueTask NudgeAsync(int offsetX, int offsetY)
    {
        if (this._player.Connection is not { } connection)
        {
            return;
        }

        var objectId = this._player.GetId(this._player);
        var position = this._player.Position;

        int Write()
        {
            var span = connection.Output.GetSpan(Length)[..Length];
            span[0] = 0xC1;
            span[1] = Length;
            span[2] = InstantMoveCode;
            span[3] = (byte)(objectId >> 8);
            span[4] = (byte)objectId;
            span[5] = position.X;
            span[6] = position.Y;
            span[7] = (byte)(offsetX + 1);
            span[8] = (byte)(offsetY + 1);
            return Length;
        }

        await connection.SendAsync(Write).ConfigureAwait(false);
    }
}

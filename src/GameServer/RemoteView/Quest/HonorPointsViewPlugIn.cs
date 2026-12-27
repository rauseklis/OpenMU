// <copyright file="HonorPointsViewPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameServer.RemoteView.Quest;

using System.Buffers.Binary;
using System.Runtime.InteropServices;
using MUnique.OpenMU.GameLogic.Views.Quest;
using MUnique.OpenMU.Network;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// The default implementation of the <see cref="IHonorPointsPlugIn"/> which is forwarding the points to the client.
/// The packet is C1 08 F6 31 [points (4 bytes, little endian)].
/// </summary>
[PlugIn]
[Display(Name = "Honour Points view", Description = "The default implementation of the Honour Points view which is sending the points to the game client.")]
[Guid("7C1B9E52-0A4D-4F63-8B7E-2D95C6A1F348")]
public class HonorPointsViewPlugIn : IHonorPointsPlugIn
{
    private const int Size = 8;

    private readonly RemotePlayer _player;

    /// <summary>
    /// Initializes a new instance of the <see cref="HonorPointsViewPlugIn"/> class.
    /// </summary>
    /// <param name="player">The player.</param>
    public HonorPointsViewPlugIn(RemotePlayer player) => this._player = player;

    /// <inheritdoc />
    public async ValueTask ShowHonorPointsAsync(int points)
    {
        if (this._player.Connection is not { Connected: true } connection)
        {
            return;
        }

        int Write()
        {
            var span = connection.Output.GetSpan(Size)[..Size];
            span[0] = 0xC1;
            span[1] = Size;
            span[2] = 0xF6;
            span[3] = 0x31;
            BinaryPrimitives.WriteInt32LittleEndian(span[4..], points);
            return Size;
        }

        await connection.SendAsync(Write).ConfigureAwait(false);
    }
}

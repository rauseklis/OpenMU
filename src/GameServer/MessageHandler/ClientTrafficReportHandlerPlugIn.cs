// <copyright file="ClientTrafficReportHandlerPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameServer.MessageHandler;

using System.Runtime.InteropServices;
using Microsoft.Extensions.Logging;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.AntiCheat;
using MUnique.OpenMU.Network.Packets.ClientToServer;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Packet handler for the report in which the client tells how many messages it has sent on its connection.
/// </summary>
[PlugIn]
[Display(Name = "Client traffic report", Description = "Compares what the client says it sent with what the server received.")]
[Guid("8C3F1A62-4E9B-47D5-9A20-6B1E5D7C3F84")]
internal class ClientTrafficReportHandlerPlugIn : IPacketHandlerPlugIn
{
    /// <inheritdoc/>
    public bool IsEncryptionExpected => false;

    /// <inheritdoc/>
    public byte Key => ClientTrafficReport.Code;

    /// <inheritdoc/>
    public async ValueTask HandlePacketAsync(Player player, Memory<byte> packet)
    {
        if (player is not IReceivedTraffic traffic || player.Account is null || packet.Length < ClientTrafficReport.Length)
        {
            return;
        }

        try
        {
            ClientTrafficReport message = packet;
            await TrafficCheck.CheckAsync(player, traffic, message.Sequence, message.PacketCount, message.ByteCount, packet.Slice(15, 16)).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            player.Logger.LogDebug(ex, "Could not read a client traffic report.");
        }
    }
}

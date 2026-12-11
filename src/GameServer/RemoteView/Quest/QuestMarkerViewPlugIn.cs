// <copyright file="QuestMarkerViewPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameServer.RemoteView.Quest;

using System.Runtime.InteropServices;
using MUnique.OpenMU.GameLogic.Views.Quest;
using MUnique.OpenMU.Network;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// The default implementation of the <see cref="IQuestMarkerPlugIn"/> which is forwarding the markers to the client.
/// The packet is C1 F6 30 [count] and then for each npc [npc number (word, little endian)] [marker].
/// </summary>
[PlugIn]
[Display(Name = "Quest marker view", Description = "The default implementation of the quest marker view which is sending the markers to the game client.")]
[Guid("D3A6F0B8-71E4-4C25-9B1A-6E8C2F4D9A07")]
public class QuestMarkerViewPlugIn : IQuestMarkerPlugIn
{
    private const byte HeaderType = 0xC1;
    private const byte Code = 0xF6;
    private const byte SubCode = 0x30;

    private readonly RemotePlayer _player;

    /// <summary>
    /// Initializes a new instance of the <see cref="QuestMarkerViewPlugIn"/> class.
    /// </summary>
    /// <param name="player">The player.</param>
    public QuestMarkerViewPlugIn(RemotePlayer player) => this._player = player;

    /// <inheritdoc />
    public async ValueTask ShowQuestMarkersAsync(IReadOnlyDictionary<ushort, byte> markers)
    {
        if (this._player.Connection is not { Connected: true } connection)
        {
            return;
        }

        var entries = markers.Take(80).ToList();
        int Write()
        {
            var size = 5 + (entries.Count * 3);
            var span = connection.Output.GetSpan(size)[..size];
            span[0] = HeaderType;
            span[1] = (byte)size;
            span[2] = Code;
            span[3] = SubCode;
            span[4] = (byte)entries.Count;
            for (var i = 0; i < entries.Count; i++)
            {
                var offset = 5 + (i * 3);
                span[offset] = (byte)(entries[i].Key & 0xFF);
                span[offset + 1] = (byte)(entries[i].Key >> 8);
                span[offset + 2] = entries[i].Value;
            }

            return size;
        }

        await connection.SendAsync(Write).ConfigureAwait(false);
    }
}

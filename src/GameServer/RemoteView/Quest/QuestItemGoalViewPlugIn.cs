// <copyright file="QuestItemGoalViewPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameServer.RemoteView.Quest;

using System.Runtime.InteropServices;
using MUnique.OpenMU.GameLogic.Views.Quest;
using MUnique.OpenMU.Network;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// The default implementation of the <see cref="IQuestItemGoalPlugIn"/> which is forwarding the goals to the client.
/// The packet is C1 [size] F6 32 [count] and then for each item [group] [number (word, little endian)] [required].
/// </summary>
[PlugIn]
[Display(Name = "Quest item goal view", Description = "The default implementation of the quest item goal view which is sending the goals to the game client.")]
[Guid("2E8F4A17-6B3C-4D90-A5E1-9C07D2B84F6A")]
public class QuestItemGoalViewPlugIn : IQuestItemGoalPlugIn
{
    private readonly RemotePlayer _player;

    /// <summary>
    /// Initializes a new instance of the <see cref="QuestItemGoalViewPlugIn"/> class.
    /// </summary>
    /// <param name="player">The player.</param>
    public QuestItemGoalViewPlugIn(RemotePlayer player) => this._player = player;

    /// <inheritdoc />
    public async ValueTask ShowQuestItemGoalsAsync(IReadOnlyList<QuestItemGoal> goals)
    {
        if (this._player.Connection is not { Connected: true } connection)
        {
            return;
        }

        var entries = goals.Take(60).ToList();
        int Write()
        {
            var size = 5 + (entries.Count * 4);
            var span = connection.Output.GetSpan(size)[..size];
            span[0] = 0xC1;
            span[1] = (byte)size;
            span[2] = 0xF6;
            span[3] = 0x32;
            span[4] = (byte)entries.Count;
            for (var i = 0; i < entries.Count; i++)
            {
                var offset = 5 + (i * 4);
                span[offset] = entries[i].Group;
                span[offset + 1] = (byte)(entries[i].Number & 0xFF);
                span[offset + 2] = (byte)(entries[i].Number >> 8);
                span[offset + 3] = entries[i].Required;
            }

            return size;
        }

        await connection.SendAsync(Write).ConfigureAwait(false);
    }
}

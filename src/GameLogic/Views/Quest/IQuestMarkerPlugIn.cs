// <copyright file="IQuestMarkerPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.Views.Quest;

/// <summary>
/// Interface of a view whose implementation tells the client which quest giving npcs
/// have an available quest (yellow question mark) or a finished quest (green exclamation mark).
/// </summary>
/// <remarks>
/// Sends C1F630.
/// </remarks>
public interface IQuestMarkerPlugIn : IViewPlugIn
{
    /// <summary>
    /// Shows the quest markers. Npcs which are not in the list have no marker.
    /// </summary>
    /// <param name="markers">The marker of each npc by its number: 1 = quest available, 2 = quest ready to be handed in.</param>
    ValueTask ShowQuestMarkersAsync(IReadOnlyDictionary<ushort, byte> markers);
}

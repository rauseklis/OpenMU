// <copyright file="QuestMarkerPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns;

using System.Runtime.InteropServices;
using MUnique.OpenMU.GameLogic.PlayerActions.Quests;
using MUnique.OpenMU.GameLogic.Views.Quest;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Tells the client which npcs get a quest marker when the player enters the world or reaches a new level.
/// </summary>
[PlugIn]
[Display(Name = "Quest markers", Description = "Shows a yellow question mark above npcs with an available quest and a green exclamation mark above npcs where a quest can be handed in.")]
[Guid("8B4D2E61-5C7A-4F13-A0E9-3D6B1C72F5A4")]
public class QuestMarkerPlugIn : IPlayerStateChangedPlugIn, ICharacterLevelUpPlugIn
{
    /// <inheritdoc />
    public async ValueTask PlayerStateChangedAsync(Player player, State previousState, State currentState)
    {
        if (currentState == PlayerState.EnteredWorld && previousState != PlayerState.EnteredWorld)
        {
            await player.UpdateQuestMarkersAsync(force: true).ConfigureAwait(false);
            if (player.SelectedCharacter is { } character)
            {
                await player.InvokeViewPlugInAsync<IHonorPointsPlugIn>(p => p.ShowHonorPointsAsync(character.HonorPoints)).ConfigureAwait(false);
            }
        }
    }

    /// <inheritdoc />
    public void CharacterLeveledUp(Player player)
    {
        // The level changes which quests are available. The method can't be awaited.
        _ = player.UpdateQuestMarkersAsync().AsTask();
    }
}

// <copyright file="PostChatCommandPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.ChatCommands;

using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using MUnique.OpenMU.GameLogic.Views;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// A chat command plugin which handles post commands by sending a blue system message to all players.
/// </summary>
[Guid("ED2523C1-F66D-4B53-814E-D2FC0C1F46C0")]
[PlugIn]
[Display(Name = nameof(PlugInResources.PostChatCommandPlugIn_Name), Description = nameof(PlugInResources.PostChatCommandPlugIn_Description), ResourceType = typeof(PlugInResources))]
[ChatCommandHelp(CommandKey, CharacterStatus.Normal)]
public class PostChatCommandPlugIn : IChatCommandPlugIn
{
    private const string CommandKey = "/post";

    private static readonly TimeSpan MinimumInterval = TimeSpan.FromSeconds(5);
    private static readonly ConditionalWeakTable<Player, StrongBox<DateTime>> LastPosts = new();

    /// <inheritdoc />
    public string Key => CommandKey;

    /// <inheritdoc />
    public CharacterStatus MinCharacterStatusRequirement => CharacterStatus.Normal;

    /// <inheritdoc />
    public async ValueTask HandleCommandAsync(Player player, string command)
    {
        var regex = new Regex(Regex.Escape(CommandKey));
        var message = regex.Replace(command, string.Empty, 1)?.Trim();

        if (string.IsNullOrWhiteSpace(message))
        {
            return;
        }

        var now = DateTime.UtcNow;
        if (player.Account?.ChatBanUntil > now)
        {
            return;
        }

        var lastPost = LastPosts.GetValue(player, _ => new StrongBox<DateTime>(DateTime.MinValue));
        if (now - lastPost.Value < MinimumInterval)
        {
            return;
        }

        lastPost.Value = now;
        message = $"{player.SelectedCharacter?.Name}: {message}";
        await player.GameContext.SendGlobalChatMessageAsync("[POST]", message, ChatMessageType.Gens).ConfigureAwait(false);
    }
}
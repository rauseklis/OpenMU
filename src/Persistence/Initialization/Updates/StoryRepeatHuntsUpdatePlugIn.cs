// <copyright file="StoryRepeatHuntsUpdatePlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Makes the repeated hunts of chapters 3 to 5 of the story chain step up in kills.
/// </summary>
[PlugIn]
[Guid("C7D41F8A-2E96-4A53-B1C8-6F0A9D35E472")]
public sealed class StoryRepeatHuntsUpdatePlugIn : UpdatePlugInBase
{
    /// <inheritdoc />
    public override string Name => "Story hunts of Roland step up";

    /// <inheritdoc />
    public override string Description => "From chapter 3 on, a monster which Roland asks for again needs clearly more kills.";

    /// <inheritdoc />
    public override UpdateVersion Version => UpdateVersion.StoryRepeatHunts;

    /// <inheritdoc />
    public override string DataInitializationKey => VersionSeasonSix.DataInitialization.Id;

    /// <inheritdoc />
    public override bool IsMandatory => true;

    /// <inheritdoc />
    public override DateTime CreatedAt => new(2026, 12, 31, 18, 0, 0, DateTimeKind.Utc);

    /// <inheritdoc />
    protected override ValueTask ApplyAsync(IContext context, GameConfiguration gameConfiguration)
    {
        StoryChainUpdatePlugIn.UpdateKillCounts(gameConfiguration, firstPosition: 101);
        return ValueTask.CompletedTask;
    }
}

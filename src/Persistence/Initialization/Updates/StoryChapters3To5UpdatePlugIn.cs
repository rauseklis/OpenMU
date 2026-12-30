// <copyright file="StoryChapters3To5UpdatePlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Gives Roland the Quest Master chapters 3 to 5 of the story chain.
/// </summary>
[PlugIn]
[Guid("5E8A2C19-7F43-4B6D-A0E1-93D4B8C62F17")]
public sealed class StoryChapters3To5UpdatePlugIn : UpdatePlugInBase
{
    private static readonly (short Number, string OldName, string ClientName)[] Renames =
    [
        (58, "Tantallos", "Tantalos"),
        (70, "Queen Rainer", "Queen Rainier"),
        (77, "Dark Phoenix", "Phoenix of Darkness"),
    ];

    /// <inheritdoc />
    public override string Name => "Story chapters 3 to 5 of Roland";

    /// <inheritdoc />
    public override string Description => "Adds chapters 3 to 5 of the story quest chain to Roland the Quest Master.";

    /// <inheritdoc />
    public override UpdateVersion Version => UpdateVersion.StoryChapters3To5;

    /// <inheritdoc />
    public override string DataInitializationKey => VersionSeasonSix.DataInitialization.Id;

    /// <inheritdoc />
    public override bool IsMandatory => true;

    /// <inheritdoc />
    public override DateTime CreatedAt => new(2026, 12, 30, 12, 0, 0, DateTimeKind.Utc);

    /// <summary>
    /// Uses the client's names for the monsters of these chapters.
    /// </summary>
    /// <param name="gameConfiguration">The game configuration.</param>
    internal static void Rename(GameConfiguration gameConfiguration) => ClientMonsterNames.Apply(gameConfiguration, Renames);

    /// <inheritdoc />
    protected override ValueTask ApplyAsync(IContext context, GameConfiguration gameConfiguration)
    {
        StoryChainUpdatePlugIn.AddQuests(context, gameConfiguration);
        Rename(gameConfiguration);
        return ValueTask.CompletedTask;
    }
}

// <copyright file="DoppelgangerChestRewardsUpdatePlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.Persistence.Initialization.VersionSeasonSix.Events;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Replaces the drops of the two doppelganger reward chests (jewels and Crest of Monarch) with the boxes and jewels
/// of <see cref="DoppelgangerChestRewards"/>: the interim chest drops one reward, the final chest five.
/// Only chests which are already configured as reward chests are changed, and it's safe to run twice.
/// </summary>
[PlugIn]
[Display(Name = PlugInName, Description = PlugInDescription)]
[Guid("5C2B8E47-91D3-4A6F-B0E2-7F4D1A9C3E58")]
public class DoppelgangerChestRewardsUpdatePlugIn : UpdatePlugInBase
{
    /// <summary>
    /// The plug-in name.
    /// </summary>
    internal const string PlugInName = "Doppelganger chest rewards";

    /// <summary>
    /// The plug-in description.
    /// </summary>
    internal const string PlugInDescription = "The doppelganger reward chests drop boxes and jewels: the interim chest one reward, the final chest five. No Crest of Monarch.";

    /// <inheritdoc />
    public override string Name => PlugInName;

    /// <inheritdoc />
    public override string Description => PlugInDescription;

    /// <inheritdoc />
    public override UpdateVersion Version => UpdateVersion.DoppelgangerChestRewards;

    /// <inheritdoc />
    public override string DataInitializationKey => VersionSeasonSix.DataInitialization.Id;

    /// <inheritdoc />
    public override bool IsMandatory => true;

    /// <inheritdoc />
    public override DateTime CreatedAt => new(2026, 12, 01, 12, 0, 0, DateTimeKind.Utc);

    /// <inheritdoc />
    protected override async ValueTask ApplyAsync(IContext context, GameConfiguration gameConfiguration)
    {
        await DoppelgangerChestRewards.ReplaceAsync(context, gameConfiguration).ConfigureAwait(false);
    }
}

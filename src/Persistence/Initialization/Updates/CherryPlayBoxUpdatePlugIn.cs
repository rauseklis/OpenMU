// <copyright file="CherryPlayBoxUpdatePlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.Persistence.Initialization.VersionSeasonSix.Items;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Makes the Cherry Blossom Play-Box obtainable and changes the Golden branch exchange:
/// the dark skeletons drop the Play-Box in 10% of their kills (see <see cref="DarkSkeletonMonsters"/>);
/// every ordinary monster of level 20 or higher drops it as a small bonus (0.05%, Inferno 500x 0.10%);
/// the Golden x255 exchange gives Silver Box 6.33%, Loch's Feather 1% and Crest of Monarch 1%.
/// Running it again gives the same result.
/// </summary>
[PlugIn]
[Display(Name = PlugInName, Description = PlugInDescription)]
[Guid("B1E6C2A4-7D35-4F98-9A0B-3C5D8E2F1A64")]
public class CherryPlayBoxUpdatePlugIn : UpdatePlugInBase
{
    /// <summary>
    /// Gets the plugin name.
    /// </summary>
    internal const string PlugInName = "Cherry Blossom Play-Box drops";

    /// <summary>
    /// Gets the plugin description.
    /// </summary>
    internal const string PlugInDescription = "Dark skeletons drop the Cherry Blossom Play-Box (10%), every monster of level 20+ too (0.05%, Inferno 0.10%); Golden exchange with Loch's Feather and Crest of Monarch.";

    /// <inheritdoc />
    public override UpdateVersion Version => UpdateVersion.CherryPlayBox;

    /// <inheritdoc />
    public override string DataInitializationKey => VersionSeasonSix.DataInitialization.Id;

    /// <inheritdoc />
    public override string Name => PlugInName;

    /// <inheritdoc />
    public override string Description => PlugInDescription;

    /// <inheritdoc />
    public override bool IsMandatory => true;

    /// <inheritdoc />
    public override DateTime CreatedAt => new(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc);

    /// <inheritdoc />
    protected override async ValueTask ApplyAsync(IContext context, GameConfiguration gameConfiguration)
    {
        await DarkSkeletonMonsters.ReplaceDropsAsync(context, gameConfiguration).ConfigureAwait(false);
        new CherryBlossomRewards(context, gameConfiguration).ConfigureExchanges();
        new CherryPlayBoxBonusSources(context, gameConfiguration).Initialize();
        foreach (var server in (await context.GetAsync<GameServerDefinition>().ConfigureAwait(false))
            .Where(server => server.ServerID == 0 && server.GameConfiguration is { } configuration && configuration.GetId() == gameConfiguration.GetId()))
        {
            server.SmallBonusLevelChances = CherryPlayBoxBonusSources.SetPlayBoxChance(server.SmallBonusLevelChances, CherryPlayBoxBonusSources.InfernoChance);
        }
    }
}

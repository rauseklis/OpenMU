// <copyright file="AddWhiteRabbitUpdatePlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Adds the White Rabbit (monster 413) for the White Rabbit invasion (see <see cref="WhiteRabbitMonster"/>).
/// It has no normal spawn. Running it again changes nothing.
/// </summary>
[PlugIn]
[Display(Name = PlugInName, Description = PlugInDescription)]
[Guid("BDDB76F0-B068-493B-A8CA-95FD6C83E66D")]
public class AddWhiteRabbitUpdatePlugIn : UpdatePlugInBase
{
    /// <summary>
    /// Gets the plugin name.
    /// </summary>
    internal const string PlugInName = "Add White Rabbit";

    /// <summary>
    /// Gets the plugin description.
    /// </summary>
    internal const string PlugInDescription = "Adds the White Rabbit (monster 413) of the White Rabbit invasion with its drops: one jewel or Cherry Blossom Play-Box per kill.";

    /// <inheritdoc />
    public override UpdateVersion Version => UpdateVersion.AddWhiteRabbit;

    /// <inheritdoc />
    public override string DataInitializationKey => VersionSeasonSix.DataInitialization.Id;

    /// <inheritdoc />
    public override string Name => PlugInName;

    /// <inheritdoc />
    public override string Description => PlugInDescription;

    /// <inheritdoc />
    public override bool IsMandatory => true;

    /// <inheritdoc />
    public override DateTime CreatedAt => new(2026, 12, 23, 12, 0, 0, DateTimeKind.Utc);

    /// <inheritdoc />
    protected override ValueTask ApplyAsync(IContext context, GameConfiguration gameConfiguration)
    {
        WhiteRabbitMonster.AddMissing(context, gameConfiguration);
        return ValueTask.CompletedTask;
    }
}

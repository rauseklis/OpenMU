// <copyright file="LevelAfterResetUpdatePlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Runtime.InteropServices;
using System.Text.Json.Nodes;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.GameLogic.Resets;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// A character is level 1 after a reset. Only that value of the reset configuration is changed.
/// </summary>
[PlugIn]
[Guid("6D8A2F51-93C4-4E7B-A1D6-0B5C3E9F4872")]
public sealed class LevelAfterResetUpdatePlugIn : UpdatePlugInBase
{
    /// <inheritdoc />
    public override string Name => "Level 1 after reset";

    /// <inheritdoc />
    public override string Description => "A character is level 1 after a reset.";

    /// <inheritdoc />
    public override UpdateVersion Version => UpdateVersion.LevelAfterReset;

    /// <inheritdoc />
    public override string DataInitializationKey => VersionSeasonSix.DataInitialization.Id;

    /// <inheritdoc />
    public override bool IsMandatory => true;

    /// <inheritdoc />
    public override DateTime CreatedAt => new(2026, 12, 29, 22, 0, 0, DateTimeKind.Utc);

    /// <summary>
    /// Sets the level after reset in the stored JSON of the reset configuration.
    /// </summary>
    /// <param name="json">The stored configuration.</param>
    /// <returns>The changed configuration, or <c>null</c> if the configuration has an unexpected shape and was not changed.</returns>
    public static string? SetLevelAfterReset(string json)
    {
        if (JsonNode.Parse(json) is not JsonObject root || !root.ContainsKey(nameof(ResetConfiguration.LevelAfterReset)))
        {
            return null;
        }

        root[nameof(ResetConfiguration.LevelAfterReset)] = 1;
        return root.ToJsonString(new System.Text.Json.JsonSerializerOptions { WriteIndented = true });
    }

    /// <inheritdoc />
    protected override ValueTask ApplyAsync(IContext context, GameConfiguration gameConfiguration)
    {
        var typeId = typeof(ResetFeaturePlugIn).GUID;
        var plugInConfiguration = gameConfiguration.PlugInConfigurations.FirstOrDefault(c => c.TypeId == typeId);
        if (plugInConfiguration?.CustomConfiguration is { Length: > 0 } json
            && SetLevelAfterReset(json) is { } changed)
        {
            plugInConfiguration.CustomConfiguration = changed;
        }

        return ValueTask.CompletedTask;
    }
}

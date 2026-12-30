// <copyright file="LifeOptionAndSoulRateUpdatePlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Runtime.InteropServices;
using System.Text.Json.Nodes;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.GameLogic.PlayerActions.ItemConsumeActions;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// The additional item option goes up to +28 (shields +35), and the Jewel of Soul succeeds with 65 %, 90 % with Luck.
/// </summary>
[PlugIn]
[Guid("5B0C9E71-3A64-4D0F-9C55-2E8D17A4B6F3")]
public sealed class LifeOptionAndSoulRateUpdatePlugIn : UpdatePlugInBase
{
    private const int SoulSuccessRatePercentage = 65;

    /// <inheritdoc />
    public override string Name => "Life option up to +28, Jewel of Soul 65 %";

    /// <inheritdoc />
    public override string Description => "Item options go up to level seven. The Jewel of Soul succeeds with 65 %, 90 % with Luck.";

    /// <inheritdoc />
    public override UpdateVersion Version => UpdateVersion.LifeOptionAndSoulRate;

    /// <inheritdoc />
    public override string DataInitializationKey => VersionSeasonSix.DataInitialization.Id;

    /// <inheritdoc />
    public override bool IsMandatory => true;

    /// <inheritdoc />
    public override DateTime CreatedAt => new(2026, 12, 30, 16, 0, 0, DateTimeKind.Utc);

    /// <inheritdoc />
    protected override ValueTask ApplyAsync(IContext context, GameConfiguration gameConfiguration)
    {
        new VersionSeasonSix.AdditionalOptionLevels(context, gameConfiguration).Initialize();
        SetSoulSuccessRate(gameConfiguration);
        return ValueTask.CompletedTask;
    }

    // Only the one number is changed in the stored JSON, so anything else set in the admin panel stays.
    // Without a stored configuration, the server creates one at start from the new default.
    private static void SetSoulSuccessRate(GameConfiguration gameConfiguration)
    {
        var typeId = typeof(SoulJewelConsumeHandlerPlugIn).GUID;
        var plugIn = gameConfiguration.PlugInConfigurations.FirstOrDefault(c => c.TypeId == typeId);
        if (string.IsNullOrEmpty(plugIn?.CustomConfiguration)
            || JsonNode.Parse(plugIn.CustomConfiguration) is not JsonObject json)
        {
            return;
        }

        var key = json.Select(property => property.Key)
            .FirstOrDefault(name => string.Equals(name, nameof(UpgradeItemLevelConfiguration.SuccessRatePercentage), StringComparison.OrdinalIgnoreCase));
        json[key ?? nameof(UpgradeItemLevelConfiguration.SuccessRatePercentage)] = SoulSuccessRatePercentage;
        plugIn.CustomConfiguration = json.ToJsonString();
    }
}

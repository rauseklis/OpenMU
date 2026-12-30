// <copyright file="AdditionalOptionLevels.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.VersionSeasonSix;

using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Configuration.Items;

/// <summary>
/// Raises the additional item option (Jewel of Life) from four to seven levels: +28 for weapons, armor and wings,
/// +35 defense rate for shields, 7 % health recovery for wings which have that option.
/// Options which end below level four (jewelry) or have no levels (Dinorant) stay as they are.
/// </summary>
public sealed class AdditionalOptionLevels(IContext context, GameConfiguration configuration) : InitializerBase(context, configuration)
{
    private const int PreviousMaximumLevel = 4;

    private const int NewMaximumLevel = 7;

    /// <inheritdoc />
    public override void Initialize()
    {
        var options = this.GameConfiguration.ItemOptions
            .SelectMany(definition => definition.PossibleOptions)
            .Where(option => option.OptionType == ItemOptionTypes.Option && option.LevelType == LevelType.OptionLevel)
            .Distinct()
            .ToList();
        foreach (var option in options)
        {
            this.AddLevels(option);
        }
    }

    private void AddLevels(IncreasableItemOption option)
    {
        var levels = option.LevelDependentOptions.OrderByDescending(level => level.Level).ToList();
        if (levels.Count < 2 || levels[0].Level != PreviousMaximumLevel)
        {
            return;
        }

        var highest = levels[0].PowerUpDefinition!;
        var highestValue = highest.Boost!.ConstantValue!;
        var step = highestValue.Value - levels[1].PowerUpDefinition!.Boost!.ConstantValue!.Value;
        for (var level = PreviousMaximumLevel + 1; level <= NewMaximumLevel; level++)
        {
            var optionOfLevel = this.Context.CreateNew<ItemOptionOfLevel>();
            optionOfLevel.Level = level;
            optionOfLevel.PowerUpDefinition = this.CreatePowerUpDefinition(
                highest.TargetAttribute!,
                highestValue.Value + ((level - PreviousMaximumLevel) * step),
                highestValue.AggregateType);
            option.LevelDependentOptions.Add(optionOfLevel);
        }
    }
}

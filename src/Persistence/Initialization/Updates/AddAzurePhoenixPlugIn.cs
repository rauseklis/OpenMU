// <copyright file="AddAzurePhoenixPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Runtime.InteropServices;
using MUnique.OpenMU.AttributeSystem;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Adds the Azure Phoenix (1121), an event monster made from the Dark Phoenix (77), which the client draws blue and
/// bigger: twice the health and 80% of the combat strength (damage, defense, attack rate and defense rate); everything
/// else (level, resistances, speed, skill) as the Dark Phoenix. It has no spawn and no drops of its own; an event will
/// spawn it and give its drops. Safe to run twice.
/// </summary>
[PlugIn]
[Display(Name = PlugInName, Description = PlugInDescription)]
[Guid("8E2A6D41-7C3B-4F95-A1D8-3B6E0C9F2741")]
public class AddAzurePhoenixPlugIn : UpdatePlugInBase
{
    /// <summary>
    /// The plug-in name.
    /// </summary>
    internal const string PlugInName = "Add the Azure Phoenix";

    /// <summary>
    /// The plug-in description.
    /// </summary>
    internal const string PlugInDescription = "Adds the Azure Phoenix (1121), an event monster made from the Dark Phoenix (77) with twice the health and 80% combat strength, without spawns.";

    /// <summary>
    /// The number of the Azure Phoenix.
    /// </summary>
    internal const short AzurePhoenixNumber = 1121;

    /// <summary>
    /// The number of the Dark Phoenix, whose values the Azure Phoenix gets.
    /// </summary>
    internal const short DarkPhoenixNumber = 77;

    /// <summary>
    /// The health of the Azure Phoenix compared to the Dark Phoenix.
    /// </summary>
    internal const float HealthFactor = 2f;

    /// <summary>
    /// The combat strength of the Azure Phoenix compared to the Dark Phoenix.
    /// </summary>
    internal const float StrengthFactor = 0.8f;

    private const string AzurePhoenixName = "Azure Phoenix";

    /// <summary>
    /// The values which make the combat strength.
    /// </summary>
    private static readonly AttributeDefinition[] StrengthAttributes =
    [
        Stats.MinimumPhysBaseDmg,
        Stats.MaximumPhysBaseDmg,
        Stats.DefenseBase,
        Stats.AttackRatePvm,
        Stats.DefenseRatePvm,
    ];

    /// <inheritdoc />
    public override string Name => PlugInName;

    /// <inheritdoc />
    public override string Description => PlugInDescription;

    /// <inheritdoc />
    public override UpdateVersion Version => UpdateVersion.AddAzurePhoenix;

    /// <inheritdoc />
    public override string DataInitializationKey => VersionSeasonSix.DataInitialization.Id;

    /// <inheritdoc />
    public override bool IsMandatory => true;

    /// <inheritdoc />
    public override DateTime CreatedAt => new(2026, 11, 30, 18, 0, 0, DateTimeKind.Utc);

    /// <inheritdoc />
    protected override ValueTask ApplyAsync(IContext context, GameConfiguration gameConfiguration)
    {
        if (gameConfiguration.Monsters.Any(m => m.Number == AzurePhoenixNumber)
            || gameConfiguration.Monsters.FirstOrDefault(m => m.Number == DarkPhoenixNumber) is not { } darkPhoenix)
        {
            return ValueTask.CompletedTask;
        }

        var monster = context.CreateNew<MonsterDefinition>();
        gameConfiguration.Monsters.Add(monster);
        monster.Number = AzurePhoenixNumber;
        monster.Designation = AzurePhoenixName;
        monster.MoveRange = darkPhoenix.MoveRange;
        monster.AttackRange = darkPhoenix.AttackRange;
        monster.ViewRange = darkPhoenix.ViewRange;
        monster.MoveDelay = darkPhoenix.MoveDelay;
        monster.AttackDelay = darkPhoenix.AttackDelay;
        monster.RespawnDelay = darkPhoenix.RespawnDelay;
        monster.Attribute = darkPhoenix.Attribute;
        monster.NumberOfMaximumItemDrops = darkPhoenix.NumberOfMaximumItemDrops;
        monster.ObjectKind = darkPhoenix.ObjectKind;
        monster.IntelligenceTypeName = darkPhoenix.IntelligenceTypeName;
        monster.AttackSkill = darkPhoenix.AttackSkill;

        foreach (var source in darkPhoenix.Attributes)
        {
            var attribute = context.CreateNew<MonsterAttribute>();
            attribute.AttributeDefinition = source.AttributeDefinition;
            attribute.Value = source.Value * Factor(source.AttributeDefinition);
            monster.Attributes.Add(attribute);
        }

        return ValueTask.CompletedTask;
    }

    /// <summary>
    /// Gets the factor of a value of the Azure Phoenix compared to the Dark Phoenix.
    /// </summary>
    /// <param name="attribute">The attribute.</param>
    /// <returns>The factor.</returns>
    internal static float Factor(AttributeDefinition? attribute)
    {
        if (attribute is null)
        {
            return 1f;
        }

        if (attribute.Id == Stats.MaximumHealth.Id)
        {
            return HealthFactor;
        }

        return StrengthAttributes.Any(a => a.Id == attribute.Id) ? StrengthFactor : 1f;
    }
}

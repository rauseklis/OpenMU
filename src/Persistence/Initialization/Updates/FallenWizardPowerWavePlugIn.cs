// <copyright file="FallenWizardPowerWavePlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.Persistence.Initialization.Skills;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// The Fallen Wizard (1117) attacks with Power Wave instead of Energy Ball.
/// </summary>
[PlugIn]
[Display(Name = PlugInName, Description = PlugInDescription)]
[Guid("3A779C29-1A82-417F-90D7-516F17EFC575")]
public class FallenWizardPowerWavePlugIn : UpdatePlugInBase
{
    /// <summary>
    /// The plug-in name.
    /// </summary>
    internal const string PlugInName = "Fallen Wizard uses Power Wave";

    /// <summary>
    /// The plug-in description.
    /// </summary>
    internal const string PlugInDescription = "The Fallen Wizard (1117) attacks with Power Wave instead of Energy Ball.";

    private const short FallenWizardNumber = 1117;

    /// <inheritdoc />
    public override string Name => PlugInName;

    /// <inheritdoc />
    public override string Description => PlugInDescription;

    /// <inheritdoc />
    public override UpdateVersion Version => UpdateVersion.FallenWizardPowerWave;

    /// <inheritdoc />
    public override string DataInitializationKey => VersionSeasonSix.DataInitialization.Id;

    /// <inheritdoc />
    public override bool IsMandatory => true;

    /// <inheritdoc />
    public override DateTime CreatedAt => new(2026, 11, 29, 14, 0, 0, DateTimeKind.Utc);

    /// <inheritdoc />
    protected override ValueTask ApplyAsync(IContext context, GameConfiguration gameConfiguration)
    {
        var wizard = gameConfiguration.Monsters.FirstOrDefault(m => m.Number == FallenWizardNumber);
        var powerWave = gameConfiguration.Skills.FirstOrDefault(s => s.Number == (short)SkillNumber.PowerWave);
        if (wizard is not null && powerWave is not null)
        {
            wizard.AttackSkill = powerWave;
        }

        return ValueTask.CompletedTask;
    }
}

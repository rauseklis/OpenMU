// <copyright file="FallenWizardEnergyBallPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.Persistence.Initialization.Skills;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// The Fallen Wizard (1117) attacks with Energy Ball again (undoes <see cref="FallenWizardPowerWavePlugIn"/>).
/// </summary>
[PlugIn]
[Display(Name = PlugInName, Description = PlugInDescription)]
[Guid("EEF6ED78-4972-48C1-A158-E6167892FF64")]
public class FallenWizardEnergyBallPlugIn : UpdatePlugInBase
{
    /// <summary>
    /// The plug-in name.
    /// </summary>
    internal const string PlugInName = "Fallen Wizard uses Energy Ball again";

    /// <summary>
    /// The plug-in description.
    /// </summary>
    internal const string PlugInDescription = "The Fallen Wizard (1117) attacks with Energy Ball again instead of Power Wave.";

    private const short FallenWizardNumber = 1117;

    /// <inheritdoc />
    public override string Name => PlugInName;

    /// <inheritdoc />
    public override string Description => PlugInDescription;

    /// <inheritdoc />
    public override UpdateVersion Version => UpdateVersion.FallenWizardEnergyBall;

    /// <inheritdoc />
    public override string DataInitializationKey => VersionSeasonSix.DataInitialization.Id;

    /// <inheritdoc />
    public override bool IsMandatory => true;

    /// <inheritdoc />
    public override DateTime CreatedAt => new(2026, 11, 29, 16, 0, 0, DateTimeKind.Utc);

    /// <inheritdoc />
    protected override ValueTask ApplyAsync(IContext context, GameConfiguration gameConfiguration)
    {
        var wizard = gameConfiguration.Monsters.FirstOrDefault(m => m.Number == FallenWizardNumber);
        var energyBall = gameConfiguration.Skills.FirstOrDefault(s => s.Number == (short)SkillNumber.EnergyBall);
        if (wizard is not null && energyBall is not null)
        {
            wizard.AttackSkill = energyBall;
        }

        return ValueTask.CompletedTask;
    }
}

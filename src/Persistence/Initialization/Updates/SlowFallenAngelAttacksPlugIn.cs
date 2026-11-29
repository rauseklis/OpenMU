// <copyright file="SlowFallenAngelAttacksPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Slows down the attacks of the five fallen angels (1114-1118): each one attacks once every
/// 5 to 7 seconds, with a different delay per monster, instead of every 1.5 seconds.
/// </summary>
[PlugIn]
[Display(Name = PlugInName, Description = PlugInDescription)]
[Guid("0FB42952-7A4F-4A63-845F-4F72677C40C5")]
public class SlowFallenAngelAttacksPlugIn : UpdatePlugInBase
{
    /// <summary>
    /// The plug-in name.
    /// </summary>
    internal const string PlugInName = "Slow down the fallen angel attacks";

    /// <summary>
    /// The plug-in description.
    /// </summary>
    internal const string PlugInDescription = "The fallen angels (1114-1118) attack once every 5 to 7 seconds, a different delay for each monster.";

    // Monster number and attack delay in milliseconds.
    private static readonly (short Number, int AttackDelay)[] AttackDelays =
    [
        (1114, 5200), // Fallen Knight
        (1115, 6400), // Fallen Lord
        (1116, 5700), // Fallen Elf
        (1117, 6900), // Fallen Wizard
        (1118, 6100), // Fallen Summoner
    ];

    /// <inheritdoc />
    public override string Name => PlugInName;

    /// <inheritdoc />
    public override string Description => PlugInDescription;

    /// <inheritdoc />
    public override UpdateVersion Version => UpdateVersion.SlowFallenAngelAttacks;

    /// <inheritdoc />
    public override string DataInitializationKey => VersionSeasonSix.DataInitialization.Id;

    /// <inheritdoc />
    public override bool IsMandatory => true;

    /// <inheritdoc />
    public override DateTime CreatedAt => new(2026, 11, 29, 12, 0, 0, DateTimeKind.Utc);

    /// <inheritdoc />
    protected override ValueTask ApplyAsync(IContext context, GameConfiguration gameConfiguration)
    {
        foreach (var (number, attackDelay) in AttackDelays)
        {
            if (gameConfiguration.Monsters.FirstOrDefault(m => m.Number == number) is { } monster)
            {
                monster.AttackDelay = TimeSpan.FromMilliseconds(attackDelay);
            }
        }

        return ValueTask.CompletedTask;
    }
}

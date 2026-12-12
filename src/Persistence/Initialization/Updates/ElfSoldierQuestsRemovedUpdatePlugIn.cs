// <copyright file="ElfSoldierQuestsRemovedUpdatePlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Takes all quests away from the Shadow Phantom Soldier (Elf Soldier, 257), so that Roland the Quest Master is the only
/// quest giver of the quest engine. The quests stay in the database without a quest giver, so that no character data
/// which points at them is lost. Safe to run twice.
/// </summary>
[PlugIn]
[Display(Name = PlugInName, Description = PlugInDescription)]
[Guid("0B7E3A59-5C21-4F8D-A6D4-92E1C7B3F850")]
public class ElfSoldierQuestsRemovedUpdatePlugIn : UpdatePlugInBase
{
    /// <summary>
    /// The plug-in name.
    /// </summary>
    internal const string PlugInName = "Shadow Phantom Soldier gives no quests";

    /// <summary>
    /// The plug-in description.
    /// </summary>
    internal const string PlugInDescription = "Removes all quests from the Shadow Phantom Soldier (Elf Soldier); Roland the Quest Master is the only quest giver.";

    private const short ElfSoldierNumber = 257;

    /// <inheritdoc />
    public override string Name => PlugInName;

    /// <inheritdoc />
    public override string Description => PlugInDescription;

    /// <inheritdoc />
    public override UpdateVersion Version => UpdateVersion.ElfSoldierQuestsRemoved;

    /// <inheritdoc />
    public override string DataInitializationKey => VersionSeasonSix.DataInitialization.Id;

    /// <inheritdoc />
    public override bool IsMandatory => true;

    /// <inheritdoc />
    public override DateTime CreatedAt => new(2026, 12, 12, 14, 0, 0, DateTimeKind.Utc);

    /// <inheritdoc />
    protected override ValueTask ApplyAsync(IContext context, GameConfiguration gameConfiguration)
    {
        var soldier = gameConfiguration.Monsters.FirstOrDefault(m => m.Number == ElfSoldierNumber);
        if (soldier is null)
        {
            return ValueTask.CompletedTask;
        }

        foreach (var quest in soldier.Quests.ToList())
        {
            soldier.Quests.Remove(quest);
            quest.QuestGiver = null;
        }

        return ValueTask.CompletedTask;
    }
}

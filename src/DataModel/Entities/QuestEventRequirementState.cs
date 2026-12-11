// <copyright file="QuestEventRequirementState.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.DataModel.Entities;

using MUnique.OpenMU.DataModel.Configuration.Quests;

/// <summary>
/// Keeps the progress of the <see cref="QuestDefinition.RequiredEvents"/> of the currently active quest.
/// </summary>
public class QuestEventRequirementState
{
    /// <summary>
    /// Gets or sets the requirement for which this state is kept.
    /// </summary>
    public virtual QuestEventRequirement? Requirement { get; set; }

    /// <summary>
    /// Gets or sets how often the event of the <see cref="Requirement"/> has been completed.
    /// </summary>
    public int Count { get; set; }

    /// <inheritdoc />
    public override string ToString()
    {
        return $"{this.Count}/{this.Requirement?.MinimumNumber} {this.Requirement?.EventType}";
    }
}

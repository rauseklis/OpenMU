// <copyright file="QuestEventRequirement.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.DataModel.Configuration.Quests;

using MUnique.OpenMU.Annotations;

/// <summary>
/// The requirement of a <see cref="QuestDefinition"/> to complete an event.
/// </summary>
[Cloneable]
public partial class QuestEventRequirement
{
    /// <summary>
    /// Gets or sets the type of the event which must be completed.
    /// </summary>
    public MiniGameType EventType { get; set; }

    /// <summary>
    /// Gets or sets the level of the event, e.g. <c>3</c> for Blood Castle 3. <c>0</c> means every level counts.
    /// </summary>
    public byte EventLevel { get; set; }

    /// <summary>
    /// Gets or sets how often the event must be completed.
    /// </summary>
    public int MinimumNumber { get; set; }

    /// <inheritdoc />
    public override string ToString()
    {
        return this.EventLevel == 0
            ? $"{this.MinimumNumber}x {this.EventType}"
            : $"{this.MinimumNumber}x {this.EventType} {this.EventLevel}";
    }
}

// <copyright file="IQuestItemGoalPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.Views.Quest;

/// <summary>
/// An item which a running quest asks for.
/// </summary>
/// <param name="Group">The group of the item.</param>
/// <param name="Number">The number of the item in its group.</param>
/// <param name="Required">The number of pieces which are asked for.</param>
public readonly record struct QuestItemGoal(byte Group, short Number, byte Required);

/// <summary>
/// Interface of a view whose implementation tells the client how many pieces of which item the running quests ask for.
/// </summary>
/// <remarks>
/// Sends C1F632.
/// </remarks>
public interface IQuestItemGoalPlugIn : IViewPlugIn
{
    /// <summary>
    /// Shows the goals. Items which are not in the list are not asked for.
    /// </summary>
    /// <param name="goals">The goals.</param>
    ValueTask ShowQuestItemGoalsAsync(IReadOnlyList<QuestItemGoal> goals);
}

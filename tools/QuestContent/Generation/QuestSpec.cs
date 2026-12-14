// <copyright file="QuestSpec.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.QuestContent.Generation;

/// <summary>
/// A monster kill requirement.
/// </summary>
/// <param name="Monster">The monster number.</param>
/// <param name="Count">How many have to be killed.</param>
/// <param name="MapName">The map where the monster is hunted (for the quest text).</param>
public record KillSpec(short Monster, int Count, string MapName);

/// <summary>
/// An event requirement.
/// </summary>
/// <param name="EventType">The event type.</param>
/// <param name="Level">The event level.</param>
/// <param name="Count">How often the event has to be completed.</param>
public record EventSpec(string EventType, int Level, int Count);

/// <summary>
/// A reward.
/// </summary>
/// <param name="Type">The reward type: Money, LevelUpPoints, Levels or Item.</param>
/// <param name="Value">The value; for an item the amount.</param>
/// <param name="ItemKey">The key of the item, for item rewards.</param>
/// <param name="OncePerAccount">Whether it is paid once per account.</param>
public record RewardSpec(string Type, int Value, string? ItemKey, bool OncePerAccount);

/// <summary>
/// One generated quest.
/// </summary>
/// <param name="Id">The unique id, like <c>b00-01</c>.</param>
/// <param name="Group">The quest group: 100 for the chain, 101 for the Kalima bonus boss.</param>
/// <param name="Number">The quest number inside the group; the start number is <c>Number - 1</c>, the refuse number <c>Number + 1</c>.</param>
/// <param name="Map">The name of the map of the quest's block.</param>
/// <param name="Title">The title.</param>
/// <param name="MinLevel">The minimum character level.</param>
/// <param name="MaxLevel">The maximum character level.</param>
/// <param name="MinimumResets">The first reset which offers the quest.</param>
/// <param name="MaximumResets">The last reset which offers the quest.</param>
/// <param name="RequiresPrevious">Whether the previous quest of the chain has to be finished.</param>
/// <param name="PartySize">The needed party size, 0 for none.</param>
/// <param name="DistinctClasses">The needed number of different base classes, 0 for none.</param>
/// <param name="Kills">The monsters to kill.</param>
/// <param name="Events">The events to complete.</param>
/// <param name="Rewards">The rewards.</param>
public record QuestSpec(
    string Id,
    int Group,
    int Number,
    string Map,
    string Title,
    int MinLevel,
    int MaxLevel,
    int MinimumResets,
    int MaximumResets,
    bool RequiresPrevious,
    int PartySize,
    int DistinctClasses,
    IReadOnlyList<KillSpec> Kills,
    IReadOnlyList<EventSpec> Events,
    IReadOnlyList<RewardSpec> Rewards);

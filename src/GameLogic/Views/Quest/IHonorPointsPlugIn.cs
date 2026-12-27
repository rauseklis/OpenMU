// <copyright file="IHonorPointsPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.Views.Quest;

/// <summary>
/// Interface of a view whose implementation tells the client how many Honour Points the character has.
/// </summary>
/// <remarks>
/// Sends C1F631.
/// </remarks>
public interface IHonorPointsPlugIn : IViewPlugIn
{
    /// <summary>
    /// Shows the Honour Points of the character.
    /// </summary>
    /// <param name="points">The points.</param>
    ValueTask ShowHonorPointsAsync(int points);
}

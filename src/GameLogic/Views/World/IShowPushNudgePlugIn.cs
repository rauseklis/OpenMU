// <copyright file="IShowPushNudgePlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.Views.World;

/// <summary>
/// Interface of a view which pushes the own walking player one field aside, without ending the walk.
/// </summary>
public interface IShowPushNudgePlugIn : IViewPlugIn
{
    /// <summary>
    /// Asks the client to step aside. The client then continues its walk from the new field and
    /// sends it as a new walk, which updates the position on the server.
    /// </summary>
    /// <param name="offsetX">The offset in x direction, -1 to 1.</param>
    /// <param name="offsetY">The offset in y direction, -1 to 1.</param>
    ValueTask NudgeAsync(int offsetX, int offsetY);
}

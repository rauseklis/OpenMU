// <copyright file="TestData.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.QuestContent.Tests;

using MUnique.OpenMU.QuestContent.Catalog;

/// <summary>
/// Shares the (slow to build) catalogue between the tests.
/// </summary>
internal static class TestData
{
    private static GameCatalog? _catalog;

    /// <summary>
    /// Gets the catalogue of the initial game data.
    /// </summary>
    /// <returns>The catalogue.</returns>
    public static async Task<GameCatalog> GetCatalogAsync() => _catalog ??= await CatalogBuilder.BuildAsync().ConfigureAwait(false);
}

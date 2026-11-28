// <copyright file="FixFallenGuardsSpawnMapInstaller.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using MUnique.OpenMU.DataModel.Configuration;

/// <summary>
/// Moves the Fallen Guardian (650) and Fallen Sentinel (651) test spawns from the unreachable
/// Duel Arena map to the Arena map before the configuration is loaded.
/// </summary>
public static class FixFallenGuardsSpawnMapInstaller
{
    /// <summary>
    /// Installs the data update once. It only moves the test spawns and doesn't touch other configuration.
    /// </summary>
    /// <param name="provider">The persistence provider.</param>
    /// <returns>Whether the update was installed.</returns>
    public static async ValueTask<bool> ApplyIfNeededAsync(IPersistenceContextProvider provider)
    {
        using var context = provider.CreateNewContext();
        using var notifications = context.SuspendChangeNotifications();
        var state = (await context.GetAsync<ConfigurationUpdateState>().ConfigureAwait(false)).FirstOrDefault();
        if (state?.InitializationKey != VersionSeasonSix.DataInitialization.Id)
        {
            return false;
        }

        var updates = await context.GetAsync<ConfigurationUpdate>().ConfigureAwait(false);
        if (updates.Any(update => update.Version == (int)UpdateVersion.FixFallenGuardsSpawnMap && update.InstalledAt is not null))
        {
            return false;
        }

        var configuration = (await context.GetAsync<GameConfiguration>().ConfigureAwait(false)).Single();
        await new FixFallenGuardsSpawnMapPlugIn().ApplyUpdateAsync(context, configuration).ConfigureAwait(false);
        state.CurrentInstalledVersion = Math.Max(state.CurrentInstalledVersion, (int)UpdateVersion.FixFallenGuardsSpawnMap);
        await context.SaveChangesAsync().ConfigureAwait(false);
        return true;
    }
}

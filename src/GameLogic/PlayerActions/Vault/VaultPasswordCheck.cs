// <copyright file="VaultPasswordCheck.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlayerActions.Vault;

using MUnique.OpenMU.DataModel.Entities;

/// <summary>
/// Checks the account password which is needed to change the vault PIN, with a limit for wrong tries.
/// </summary>
internal static class VaultPasswordCheck
{
    /// <summary>
    /// Verifies the password of the account.
    /// </summary>
    /// <param name="account">The account.</param>
    /// <param name="password">The entered password.</param>
    /// <returns><c>true</c>, if the password is correct and there were not too many wrong tries before.</returns>
    public static bool Verify(Account account, string password)
    {
        // A key of its own, so that wrong passwords and wrong PINs are counted apart.
        var key = account.LoginName + "|password";
        if (!VaultPinThrottle.Shared.IsAllowed(key))
        {
            return false;
        }

        var correct = BCrypt.Net.BCrypt.Verify(password, account.PasswordHash);
        VaultPinThrottle.Shared.Record(key, correct);
        return correct;
    }
}

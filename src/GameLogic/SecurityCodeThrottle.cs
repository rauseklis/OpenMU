// <copyright file="SecurityCodeThrottle.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic;

using MUnique.OpenMU.GameLogic.AntiCheat;

/// <summary>
/// Limits how often the security code of an account can be entered wrongly. Without a limit, somebody
/// who got into an account could simply try all codes.
/// </summary>
internal static class SecurityCodeThrottle
{
    private const int MaximumFailures = 5;

    private static readonly TimeSpan Window = TimeSpan.FromMinutes(10);

    private static readonly FailureWindows Failures = new();

    /// <summary>
    /// Gets a value indicating whether the account has to wait before it can try again.
    /// </summary>
    /// <param name="accountName">The login name of the account.</param>
    /// <returns><c>true</c>, if the code must not be checked now.</returns>
    public static bool IsBlocked(string accountName) => Failures.CountInWindow(accountName, Window) >= MaximumFailures;

    /// <summary>
    /// Remembers that a wrong code was entered.
    /// </summary>
    /// <param name="accountName">The login name of the account.</param>
    public static void RecordFailure(string accountName) => Failures.Add(accountName, Window);
}

// <copyright file="ChatConnectionLimiter.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.ChatServer;

using System.Net;

/// <summary>
/// Limits how many connections the chat server keeps open, in total and per address, so that
/// nobody can use up its memory by just opening connections.
/// </summary>
internal sealed class ChatConnectionLimiter
{
    private readonly object _syncRoot = new();
    private readonly Dictionary<IPAddress, int> _perAddress = new();
    private readonly int _maximumPerAddress;
    private readonly int _maximumTotal;
    private int _total;

    /// <summary>
    /// Initializes a new instance of the <see cref="ChatConnectionLimiter"/> class.
    /// </summary>
    /// <param name="maximumPerAddress">The maximum number of connections of one address.</param>
    /// <param name="maximumTotal">The maximum number of connections.</param>
    public ChatConnectionLimiter(int maximumPerAddress = 40, int maximumTotal = 3000)
    {
        this._maximumPerAddress = maximumPerAddress;
        this._maximumTotal = maximumTotal;
    }

    /// <summary>
    /// Counts a new connection, if it's still allowed.
    /// </summary>
    /// <param name="address">The address of the connection.</param>
    /// <returns><c>true</c>, if the connection may stay.</returns>
    public bool TryAdd(IPAddress address)
    {
        lock (this._syncRoot)
        {
            this._perAddress.TryGetValue(address, out var count);
            if (count >= this._maximumPerAddress || this._total >= this._maximumTotal)
            {
                return false;
            }

            this._perAddress[address] = count + 1;
            this._total++;
            return true;
        }
    }

    /// <summary>
    /// Forgets a connection which was counted by <see cref="TryAdd"/>.
    /// </summary>
    /// <param name="address">The address of the connection.</param>
    public void Remove(IPAddress address)
    {
        lock (this._syncRoot)
        {
            if (!this._perAddress.TryGetValue(address, out var count))
            {
                return;
            }

            if (count <= 1)
            {
                this._perAddress.Remove(address);
            }
            else
            {
                this._perAddress[address] = count - 1;
            }

            this._total--;
        }
    }
}

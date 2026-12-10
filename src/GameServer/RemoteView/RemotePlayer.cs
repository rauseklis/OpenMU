// <copyright file="RemotePlayer.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameServer.RemoteView;

using System.Buffers;
using Microsoft.Extensions.Logging;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.AntiCheat;
using MUnique.OpenMU.GameLogic.Views;
using MUnique.OpenMU.GameServer.MessageHandler;
using MUnique.OpenMU.Network;
using MUnique.OpenMU.Network.PlugIns;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// A player that is playing through a remote connection.
/// </summary>
public class RemotePlayer : Player, IClientVersionProvider, IHasIpAddress, IConnectionTracked, MUnique.OpenMU.GameLogic.AntiCheat.IReceivedTraffic
{
    private readonly byte[] _packetBuffer = new byte[0xFF];
    private readonly DateTime _connectedUtc = DateTime.UtcNow;
    private long _receivedPackets;
    private long _receivedBytes;

    private readonly string? _ipAddress;
    private readonly PacketErrorBudget _packetErrors = new();

    private ClientVersion _clientVersion;

    /// <summary>
    /// Initializes a new instance of the <see cref="RemotePlayer"/> class.
    /// </summary>
    /// <param name="gameContext">The game context.</param>
    /// <param name="connection">The remote connection.</param>
    /// <param name="clientVersion">The expected client version of the connected player.</param>
    public RemotePlayer(IGameServerContext gameContext, IConnection connection, ClientVersion clientVersion)
        : base(gameContext)
    {
        this.Connection = connection;
        this._clientVersion = clientVersion;
        this._ipAddress = connection.EndPoint is System.Net.IPEndPoint ipEndPoint
            ? (ipEndPoint.Address.IsIPv4MappedToIPv6 ? ipEndPoint.Address.MapToIPv4() : ipEndPoint.Address).ToString()
            : null;
        this.MainPacketHandler = new MainPacketHandlerPlugInContainer(this, gameContext.PlugInManager, gameContext.LoggerFactory);
        this.MainPacketHandler.Initialize();
        this.Connection!.PacketReceived += this.PacketReceivedAsync;
        this.Connection!.Disconnected += this.DisconnectAsync;
    }

    /// <inheritdoc />
    public event EventHandler? ClientVersionChanged;

    /// <inheritdoc />
    public string? IpAddress => this._ipAddress;

    /// <inheritdoc />
    public TrackedConnection? TrackedConnection { get; set; }

    /// <inheritdoc />
    public long ReceivedPackets => System.Threading.Interlocked.Read(ref this._receivedPackets);

    /// <inheritdoc />
    public long ReceivedBytes => System.Threading.Interlocked.Read(ref this._receivedBytes);

    /// <inheritdoc />
    public MUnique.OpenMU.GameLogic.AntiCheat.TrafficReportState TrafficReports { get; } = new();

    /// <summary>
    /// Gets the time of the last received packet.
    /// </summary>
    public DateTime LastPacketUtc { get; private set; } = DateTime.UtcNow;

    /// <summary>
    /// Gets the time the last heartbeat (ping) arrived, or <see cref="DateTime.MinValue"/>.
    /// </summary>
    public DateTime LastPingUtc { get; private set; }

    /// <summary>
    /// Gets the tick count the client sent with its last heartbeat.
    /// </summary>
    public uint LastPingClientTick { get; private set; }

    /// <summary>
    /// Gets the number of heartbeats received.
    /// </summary>
    public int PingCount { get; private set; }

    /// <summary>
    /// Records a heartbeat.
    /// </summary>
    /// <param name="clientTick">The tick count of the client.</param>
    public void RecordPing(uint clientTick)
    {
        this.LastPingUtc = DateTime.UtcNow;
        this.LastPingClientTick = clientTick;
        this.PingCount++;
    }

    /// <summary>
    /// Gets the game server context.
    /// </summary>
    public IGameServerContext GameServerContext => (IGameServerContext)this.GameContext;

    /// <inheritdoc />
    public ClientVersion ClientVersion
    {
        get => this._clientVersion;

        set
        {
            if (value == this.ClientVersion)
            {
                return;
            }

            this._clientVersion = value;
            this.ClientVersionChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>
    /// Gets the connection.
    /// </summary>
    internal IConnection? Connection { get; private set; }

    /// <summary>
    /// Gets the currently effective appearance serializer.
    /// </summary>
    internal IAppearanceSerializer AppearanceSerializer => this.ViewPlugIns.GetPlugIn<IAppearanceSerializer>() ?? throw new Exception("No appearance serializer available.");

    /// <summary>
    /// Gets the currently effective item serializer.
    /// </summary>
    internal IItemSerializer ItemSerializer => this.ViewPlugIns.GetPlugIn<IItemSerializer>() ?? throw new Exception("No item serializer available.");

    /// <summary>
    /// Gets the main packet handler.
    /// </summary>
    /// <value>
    /// The main packet handler.
    /// </value>
    internal MainPacketHandlerPlugInContainer MainPacketHandler { get; }

    /// <inheritdoc />
    protected override bool IsPlayerStoreOpeningAfterEnterSupported => this.ClientVersion.Season > 100;

    /// <inheritdoc />
    protected override ICustomPlugInContainer<IViewPlugIn> CreateViewPlugInContainer()
    {
        return new ViewPlugInContainer(this, this.ClientVersion, this.GameContext.PlugInManager);
    }

    /// <inheritdoc/>
    protected override async ValueTask InternalDisconnectAsync()
    {
        try
        {
            MUnique.OpenMU.GameLogic.AntiCheat.TrafficCheck.OnSessionEnd(this, this, DateTime.UtcNow - this._connectedUtc);
        }
        catch (Exception ex)
        {
            // The check must never prevent a disconnect.
            this.Logger.LogDebug(ex, "The traffic check at the end of the session failed.");
        }

        await base.InternalDisconnectAsync().ConfigureAwait(false);
        if (this.Connection is { Connected: true })
        {
            await this.Connection.DisconnectAsync().ConfigureAwait(false);
            this.Connection.Dispose();
            this.Connection = null;
        }
    }

    /// <inheritdoc/>
    protected override async ValueTask DisposeAsyncCore()
    {
        // The teardown above only reaches the connection when the base teardown succeeded - a throw
        // out of it (which DisconnectAsync catches and continues from) would otherwise leave the
        // player disposed while its socket stays open with the packet handler still subscribed,
        // feeding client packets into the disposed player until the client gives up. And once the
        // player state advanced to Finished, the connection's own Disconnected -> DisconnectAsync
        // callback can no longer run the teardown either - so the disposal is the last place which
        // can still close it.
        if (this.Connection is { } connection)
        {
            this.Connection = null;
            connection.PacketReceived -= this.PacketReceivedAsync;
            connection.Disconnected -= this.DisconnectAsync;
            try
            {
                if (connection.Connected)
                {
                    await connection.DisconnectAsync().ConfigureAwait(false);
                }
            }
            catch (Exception ex)
            {
                this.Logger.LogError(ex, "Error while disconnecting the connection of player {Player} during disposal.", this);
            }
            finally
            {
                connection.Dispose();
            }
        }

        await base.DisposeAsyncCore().ConfigureAwait(false);
    }

    /// <summary>
    /// Is getting called when a packet got received from the connection of the player.
    /// </summary>
    /// <param name="sequence">The packet.</param>
    private async ValueTask PacketReceivedAsync(ReadOnlySequence<byte> sequence)
    {
        this.LastPacketUtc = DateTime.UtcNow;
        this.TrackedConnection?.Touch(this.LastPacketUtc);
        System.Threading.Interlocked.Increment(ref this._receivedPackets);
        System.Threading.Interlocked.Add(ref this._receivedBytes, sequence.Length);

        using var loggingScope = this.Logger.BeginScope(
            ("GameServer", this.GameServerContext.Id),
            ("Connection", this.Connection!),
            ("Account", this.GetAccountName()),
            ("Character", this.GetSelectedCharacterName()));

        Memory<byte> buffer = Memory<byte>.Empty;
        try
        {
            IMemoryOwner<byte>? owner = null;
            if (sequence.Length <= this._packetBuffer.Length)
            {
                sequence.CopyTo(this._packetBuffer);
                buffer = this._packetBuffer.AsMemory(0, this._packetBuffer.GetPacketSize());
            }
            else
            {
                owner = MemoryPool<byte>.Shared.Rent((int)sequence.Length);
                buffer = owner.Memory[..(int)sequence.Length];
                sequence.CopyTo(buffer.Span);
            }

            try
            {
                if (this.Logger.IsEnabled(LogLevel.Debug))
                {
                    this.Logger.LogDebug("[C->S] {0}", buffer.ToArray().AsString());
                }

                await this.RunPersistenceExclusiveAsync(() => this.HandlePacketIfConnectedAsync(buffer)).ConfigureAwait(false);
            }
            finally
            {
                owner?.Dispose();
            }
        }
        catch (Exception ex)
        {
            await this.HandlePacketErrorAsync(ex, buffer).ConfigureAwait(false);
        }
    }

    private ValueTask HandlePacketIfConnectedAsync(Memory<byte> buffer)
    {
        // A packet which had to wait for the teardown of this player must not act on it anymore.
        var state = this.PlayerState.CurrentState;
        if (state == GameLogic.PlayerState.Disconnected || state == GameLogic.PlayerState.Finished)
        {
            return ValueTask.CompletedTask;
        }

        return this.MainPacketHandler.HandlePacketAsync(this, buffer);
    }

    private async ValueTask HandlePacketErrorAsync(Exception exception, Memory<byte> buffer)
    {
        var configuration = AntiCheatState.GetConfiguration(this.GameContext);
        if (configuration.PacketErrorMode == AntiCheatMode.Off)
        {
            this.Logger.LogError(exception, $"Error while processing the message: {buffer.ToArray().AsString()}");
            return;
        }

        AntiCheatState.PacketErrors.Add(1);
        var decision = this._packetErrors.Record(DateTime.UtcNow, configuration.PacketErrorMaximumPerMinute, configuration.PacketErrorDetailLogsPerMinute);
        if (decision.SuppressedInPreviousWindow > 0)
        {
            this.Logger.LogWarning("[AC] rule=packet.errors suppressed={Suppressed} previous-minute", decision.SuppressedInPreviousWindow);
        }

        if (decision.LogDetail)
        {
            this.Logger.LogError(exception, $"Error while processing the message: {buffer.ToArray().AsString()}");
        }

        if (decision.Exceeded)
        {
            AntiCheatState.PacketErrorLimitsExceeded.Add(1);
            this.Logger.LogWarning("[AC] rule=packet.errors mode={Mode} errors={Errors} max={Max} ip={Ip} action={Action}", configuration.PacketErrorMode, decision.ErrorsInWindow, configuration.PacketErrorMaximumPerMinute, this._ipAddress, configuration.PacketErrorMode == AntiCheatMode.Enforce ? "disconnect" : "allow");
            if (configuration.PacketErrorMode == AntiCheatMode.Enforce)
            {
                await this.DisconnectAsync().ConfigureAwait(false);
            }
        }
    }

    private string GetAccountName()
    {
        var account = this.Account;
        if (account != null)
        {
            return account.LoginName;
        }

        return string.Empty;
    }

    private string GetSelectedCharacterName()
    {
        var character = this.SelectedCharacter;
        if (character != null)
        {
            return character.Name;
        }

        return string.Empty;
    }
}
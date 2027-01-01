// <copyright file="Program.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Startup;

using System;
using System.ComponentModel.Design;
using System.Diagnostics;
using System.IO;
using System.Text.Json.Serialization;
using System.Threading;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using MUnique.OpenMU.ChatServer;
using MUnique.OpenMU.ConnectServer;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.FriendServer;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.TestActors;
using MUnique.OpenMU.GameServer;
using MUnique.OpenMU.GuildServer;
using MUnique.OpenMU.Interfaces;
using MUnique.OpenMU.LoginServer;
using MUnique.OpenMU.Network;
using MUnique.OpenMU.Network.Analyzer;
using MUnique.OpenMU.Persistence;
using MUnique.OpenMU.Persistence.AdminAuth;
using MUnique.OpenMU.Persistence.EntityFramework;
using MUnique.OpenMU.Persistence.EntityFramework.AdminAuth;
using MUnique.OpenMU.Persistence.EntityFramework.Json;
using MUnique.OpenMU.Persistence.Initialization.Updates;
using MUnique.OpenMU.Persistence.Initialization.Version075;
using MUnique.OpenMU.Persistence.InMemory;
using MUnique.OpenMU.PlugIns;
using MUnique.OpenMU.Startup.TestActors;
using MUnique.OpenMU.Web.AdminPanel;
using MUnique.OpenMU.Web.AdminPanel.API;
using MUnique.OpenMU.Web.Map.Map;
using MUnique.OpenMU.Web.Shared;
using Nito.AsyncEx.Synchronous;
using Serilog;
using Serilog.Debugging;

/// <summary>
/// The startup class for an all-in-one game server.
/// </summary>
internal sealed class Program : IDisposable
{
    private static bool _confirmExit;
    private static SystemConfiguration? _systemConfiguration;

    /// <summary>
    /// Gets the resolved server time zone (from <see cref="SystemConfiguration.TimeZoneId"/>),
    /// used to interpret the times of periodic event schedules. Defaults to <see cref="TimeZoneInfo.Utc"/>.
    /// </summary>
    internal static TimeZoneInfo ServerTimeZone { get; private set; } = TimeZoneInfo.Utc;

    private readonly IDictionary<int, IGameServer> _gameServers = new Dictionary<int, IGameServer>();
    private readonly IList<IManageableServer> _servers = new List<IManageableServer>();
    private readonly Serilog.ILogger _logger;
    private readonly IConfiguration _configuration;

    private IHost? _serverHost;

    /// <summary>
    /// Initializes a new instance of the <see cref="Program"/> class.
    /// </summary>
    public Program()
    {
        AppDomain.CurrentDomain.UnhandledException += this.OnUnhandledException;
        SelfLog.Enable(Console.Error);
        var configuration = new ConfigurationBuilder()
            .SetBasePath(Directory.GetCurrentDirectory())
            .AddJsonFile("appsettings.json", false, true)
            .AddJsonFile($"appsettings.{Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? "Production"}.json", true, true)
            .AddEnvironmentVariables()
            .Build();

        this._configuration = configuration;
        this._logger = new LoggerConfiguration()
            .ReadFrom.Configuration(configuration)
            .CreateLogger();
    }

    /// <summary>
    /// The main method.
    /// </summary>
    /// <param name="args">The command line args.</param>
    public static async Task Main(string[] args)
    {
        using var exitCts = new CancellationTokenSource();
        var exitToken = exitCts.Token;

        void OnCancelKeyPress(object? sender, ConsoleCancelEventArgs e)
        {
            if (_confirmExit)
            {
#pragma warning disable VSTHRD103 // Call async methods when in an async method
                exitCts.Cancel();
#pragma warning restore VSTHRD103 // Call async methods when in an async method
                Console.CancelKeyPress -= OnCancelKeyPress;
                Console.WriteLine("\nBye! Press enter to finish");
            }
            else
            {
                _confirmExit = true;
                Console.Write("\nConfirm shutdown? (y/N) ");
            }
        }

        Console.CancelKeyPress += OnCancelKeyPress;

        AppDomain.CurrentDomain.ProcessExit += (sender, eventArgs) =>
        {
            if (!exitToken.IsCancellationRequested)
            {
#pragma warning disable VSTHRD103 // Call async methods when in an async method
                exitCts.Cancel();
#pragma warning restore VSTHRD103 // Call async methods when in an async method
                Debug.WriteLine("KILL");
            }
        };

        using var program = new Program();
        await program.InitializeAsync(args).ConfigureAwait(false);
        while (!exitToken.IsCancellationRequested)
        {
            await Task.Delay(100).ConfigureAwait(false);

            if (_systemConfiguration?.ReadConsoleInput is true)
            {
                await HandleConsoleInputAsync(exitCts, exitToken).ConfigureAwait(false);
            }
        }
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="Program"/> class.
    /// </summary>
    /// <param name="args">The command line args.</param>
    public async Task InitializeAsync(string[] args)
    {
        JsonConverterRegistry.RegisterConverter(new LocalizedStringJsonConverter());
        JsonConverterRegistry.RegisterConverter(new BinaryAsHexJsonConverter());

        this._logger.Information("Creating host...");
        this._serverHost = await this.CreateHostAsync(args).ConfigureAwait(false);

        var autoStart = _systemConfiguration?.AutoStart is true
                        || args.Contains("-autostart")
                        || !this.IsAdminPanelEnabled(args);

        if (_systemConfiguration is { }
            && this._serverHost.Services.GetService<IIpAddressResolver>() is ConfigurableIpResolver resolver)
        {
            resolver.Configure(_systemConfiguration.IpResolver, _systemConfiguration.IpResolverParameter);
        }

        if (autoStart)
        {
            foreach (var chatServer in this._servers.OfType<ChatServer>())
            {
                await chatServer.StartAsync().ConfigureAwait(false);
            }

            foreach (var gameServer in this._gameServers.Values)
            {
                await gameServer.StartAsync().ConfigureAwait(false);
            }

            foreach (var connectServer in this._servers.OfType<IConnectServer>())
            {
                await connectServer.StartAsync().ConfigureAwait(false);
            }
        }
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        this._serverHost?.StopAsync().WaitAndUnwrapException();
        this._serverHost?.Dispose();
    }

    private static void DisplayCommands()
    {
        var commandList = "help, exit, gc, pid";
        Console.WriteLine($"Commands available: {commandList}");
    }

    private static async Task HandleConsoleInputAsync(CancellationTokenSource exitCts, CancellationToken exitToken)
    {
        Console.Write("> ");
        var input = (await Console.In.ReadLineAsync(exitToken).ConfigureAwait(false))?.ToLower();

        switch (input)
        {
            case "y" when _confirmExit:
            case "exit":
                await exitCts.CancelAsync().ConfigureAwait(false);
                break;
            case "gc":
                GC.Collect();
                Console.WriteLine("Garbage Collected!");
                break;
            case "pid":
                var process = Process.GetCurrentProcess();
                var pid = process.Id.ToString();
                Console.WriteLine($"PID: {pid}");
                break;
            case "?":
            case "help":
                DisplayCommands();
                break;
            case "":
            case null:
                break;
            default:
                Console.WriteLine("Unknown command");
                DisplayCommands();
                break;
        }

        if (_confirmExit && !string.IsNullOrWhiteSpace(input))
        {
            _confirmExit = false;
        }
    }

    private void OnUnhandledException(object sender, UnhandledExceptionEventArgs e)
    {
        if (e.IsTerminating)
        {
            this._logger.Fatal(e.ExceptionObject as Exception, "Unhandled exception leading to terminating application: {0}", e.ExceptionObject);
        }
        else
        {
            this._logger.Error(e.ExceptionObject as Exception, "Unhandled exception: {0}", e.ExceptionObject);
        }
    }

    private async Task<IHost> CreateHostAsync(string[] args)
    {
        // Ensure GameLogic and GameServer Assemblies are loaded
        _ = GameLogic.Rand.NextInt(1, 2);
        _ = DataInitialization.Id;
        _ = OpenMU.GameServer.ClientVersionResolver.DefaultVersion;

        var addAdminPanel = this.IsAdminPanelEnabled(args);
        await new ConfigFileDatabaseConnectionStringProvider().InitializeAsync(default).ConfigureAwait(false);

        var builder = WebApplication.CreateBuilder(args);

        builder.Host.UseSerilog(this._logger);
        if (addAdminPanel)
        {
            // The storage of the admin panel users has to be registered before the panel itself,
            // which only adds a fallback when nothing else is registered.
            builder.Services.AddAdminUserRepository();
            builder.Services.AddSingleton<IBackupService>(s =>
            {
                var contextProvider = s.GetRequiredService<IMigratableDatabaseContextProvider>();
                if (contextProvider is IPersistenceContextProvider persistenceContextProvider)
                {
                    return new BackupService(persistenceContextProvider, s.GetRequiredService<IAdminUserRepository>());
                }

                return new InMemoryBackupService(s.GetRequiredService<IPersistenceContextProvider>(), s.GetRequiredService<IAdminUserRepository>());
            });
            if (!args.Contains("-demo"))
            {
                // A snapshot of the database is only possible when there is a real database.
                builder.Services.AddSingleton<IDatabaseSnapshotService, DatabaseSnapshotService>();
            }

            builder.AddAdminPanel(includeMapApp: true);
        }

        builder.Services.AddSingleton(this._servers)
            .AddSingleton<IConfigurationChangePublisher, ConfigurationChangeHandler>()
            .AddSingleton<IConfigurationChangeListener, ConfigurationChangeListener>()
            .AddSingleton<ConfigurationChangeMediator>()
            .AddSingleton<IConfigurationChangeMediator>(s => s.GetRequiredService<ConfigurationChangeMediator>())
            .AddSingleton<IConfigurationChangeMediatorListener>(s => s.GetRequiredService<ConfigurationChangeMediator>())
            .AddSingleton(s => this.CreateIpResolver(s, args))
            .AddSingleton(this._gameServers)
            .AddSingleton(this._gameServers.Values)
            .AddSingleton(s =>
                this.DeterminePersistenceContextProviderAsync(
                    args,
                    s.GetService<ILoggerFactory>() ?? throw new InvalidOperationException($"{nameof(ILoggerFactory)} not registered."),
                    s.GetService<IConfigurationChangeListener>() ?? throw new InvalidOperationException($"{nameof(IConfigurationChangeListener)} not registered."),
                    s.GetService<IConfigurationChangePublisher>() ?? throw new InvalidOperationException($"{nameof(IConfigurationChangePublisher)} not registered."))
                    .WaitAndUnwrapException())
            .AddSingleton<IPersistenceContextProvider>(s => s.GetService<IMigratableDatabaseContextProvider>()!)
            .AddSingleton<Lazy<IPersistenceContextProvider>>(s => new(() => s.GetService<IMigratableDatabaseContextProvider>()!))
            .AddSingleton<ILoginServer, LoginServer>()
            .AddSingleton<IGuildServer, GuildServer>()
            .AddSingleton<IFriendServer, FriendServer>()
            .AddSingleton<ChatServer>()
            .AddSingleton<IChatServer>(s => s.GetService<ChatServer>()!)
            .AddSingleton<ConnectServerFactory>()
            .AddSingleton<ConnectServerContainer>()
            .AddSingleton<IConnectServerInstanceManager>(provider => provider.GetService<ConnectServerContainer>()!)
            .AddSingleton<GameServerContainer>()
            .AddSingleton<IGameServerInstanceManager>(provider => provider.GetService<GameServerContainer>()!)
            .AddScoped<IMapFactory, JavascriptMapFactory>()
            .AddSingleton<SetupService>()
            .AddSingleton<IEnumerable<IConnectServer>>(provider => provider.GetService<ConnectServerContainer>() ?? throw new Exception($"{nameof(ConnectServerContainer)} not registered."))
            .AddSingleton<IGuildChangePublisher, GuildChangeToGameServerPublisher>()
            .AddSingleton<IFriendNotifier, FriendNotifierToGameServer>()
            .AddSingleton<PlugInManager>()
            .AddSingleton<IServerProvider, LocalServerProvider>()
            .AddSingleton<IPacketCaptureService>(CreatePacketCaptureService)
            .AddSingleton<ICollection<PlugInConfiguration>>(this.PlugInConfigurationsFactory)
            .AddTransient<ReferenceHandler, ByDataSourceReferenceHandler>(provider =>
            {
                var persistenceContextProvider = provider.GetService<IPersistenceContextProvider>();
                var dataSource = new GameConfigurationDataSource(
                    provider.GetService<ILogger<GameConfigurationDataSource>>()!,
                    persistenceContextProvider!);
                using var configurationContext = persistenceContextProvider!.CreateNewConfigurationContext();
                var configId = configurationContext.GetDefaultGameConfigurationIdAsync(default).AsTask().WaitAndUnwrapException();
                if (configId is { } gameConfigurationId)
                {
                    dataSource.GetOwnerAsync(gameConfigurationId).AsTask().WaitAndUnwrapException();
                }
                else
                {
                    // The database doesn't contain a game configuration yet. It's created later,
                    // e.g. through the admin panel. The data source is then loaded again,
                    // see OnDatabaseInitializedAsync.
                    this._logger.Debug("No game configuration found in the database, so the data source is not loaded yet.");
                }

                var referenceHandler = new ByDataSourceReferenceHandler(dataSource);
                return referenceHandler;
            })
            .AddSingleton<IDataSource<GameConfiguration>, GameConfigurationDataSource>()
            .AddHostedService<ChatServerContainer>()
            .AddHostedService<GameServerContainer>()
            .AddHostedService(provider => provider.GetService<GameServerContainer>()!)
            .AddHostedService(provider => provider.GetService<ConnectServerContainer>()!)
            .AddNetworkObservation()
            .AddControllers().AddApplicationPart(typeof(ServerController).Assembly);

        this.AddActorControlEndpoint(builder.Services);
        this.AddWebsiteApi(builder.Services);

        var host = builder.Build();

        // NpgsqlLoggingConfiguration.InitializeLogging(host.Services.GetRequiredService<ILoggerFactory>())
        this._logger.Information("Host created");

        if (addAdminPanel)
        {
            host.ConfigureAdminPanel();
        }

        // When the server is started with an uninitialized database, the plugin configurations
        // are not available yet. They're created during the data initialization, so we have to
        // load them afterwards. The subscribers are invoked one after another in the order of
        // their registration, so we subscribe before the host is started (and with it, the
        // server containers) to get the plugins ready before the servers are restarted.
        host.Services.GetRequiredService<SetupService>().DatabaseInitialized += () => this.OnDatabaseInitializedAsync(host.Services);

        this._logger.Information("Starting host...");
        var stopwatch = new Stopwatch();
        stopwatch.Start();

        await host.StartAsync().ConfigureAwait(false);
        stopwatch.Stop();
        this._logger.Information("Host started, elapsed time: {elapsed}", stopwatch.Elapsed);
        this._logger.Information("Admin Panel bound to urls: {urls}", string.Join("; ", host.Urls));
        return host;
    }

    /// <summary>
    /// Adds the website API (rankings, character pages, account registration and login check for the public website),
    /// but only when its environment variables are set, see <see cref="MUnique.OpenMU.WebsiteApi.WebsiteApiOptions"/> and docs/website-api.md.
    /// </summary>
    /// <param name="services">The service collection.</param>
    private void AddWebsiteApi(IServiceCollection services)
    {
        MUnique.OpenMU.WebsiteApi.WebsiteApiService.AddIfConfigured(
            services,
            provider => new WebsiteApiStatusSource(provider.GetRequiredService<IDictionary<int, IGameServer>>()),
            message => this._logger.Information(message));
    }

    /// <summary>
    /// Adds the test actor control endpoint, but only when <c>OPENMU_ACTOR_PORT</c> names a
    /// port; it binds loopback unless <c>OPENMU_ACTOR_ADDRESS</c> says otherwise. It is
    /// unauthenticated development tooling and stays off by default, and it is registered after
    /// the server containers on purpose -
    /// hosted services are stopped in reverse order, so the actors are logged out (and their
    /// progress saved) before the game servers go down.
    /// </summary>
    /// <param name="services">The service collection.</param>
    private void AddActorControlEndpoint(IServiceCollection services)
    {
        if (ActorControlService.ConfiguredOptions is not { } actorOptions)
        {
            if (!string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(ActorControlService.PortVariableName)))
            {
                this._logger.Warning("{portVariable} is set, but it or {addressVariable} is not valid; the actor control endpoint stays off.", ActorControlService.PortVariableName, ActorControlService.AddressVariableName);
            }

            return;
        }

        this._logger.Information("Actor control endpoint enabled on {endPoint}", actorOptions.EndPoint);
        services
            .AddSingleton(actorOptions)
            .AddSingleton<IGameServerContextLocator>(_ => new GameServerContextLocator(this._gameServers))
            .AddSingleton<IActorFactory, ActorFactory>()
            .AddSingleton<IActorRegistry, ActorRegistry>()
            .AddSingleton<BotsController>()
            .AddSingleton<ActorProtocolHandler>()
            .AddHostedService<ActorControlService>();
    }

    private IIpAddressResolver CreateIpResolver(IServiceProvider serviceProvider, string[] args)
    {
        (IpResolverType IpResolver, string? IpResolverParameter)? settings = default;
        if (_systemConfiguration is not null)
        {
            settings = (_systemConfiguration.IpResolver, _systemConfiguration.IpResolverParameter);
        }

        return IpAddressResolverFactory.CreateIpResolver(args, settings, serviceProvider.GetService<ILoggerFactory>()!);
    }

    private ICollection<PlugInConfiguration> PlugInConfigurationsFactory(IServiceProvider serviceProvider)
    {
        var persistenceContextProvider = serviceProvider.GetService<IPersistenceContextProvider>() ?? throw new Exception($"{nameof(IPersistenceContextProvider)} not registered.");
        using var context = persistenceContextProvider.CreateNewTypedContext(typeof(PlugInConfiguration), false);

        var configs = context.GetAsync<PlugInConfiguration>().AsTask().WaitAndUnwrapException().ToList();

        var referenceHandler = new ByDataSourceReferenceHandler(
            new GameConfigurationDataSource(serviceProvider.GetService<ILogger<GameConfigurationDataSource>>()!, persistenceContextProvider));

        // We check if we miss any plugin configurations in the database. If we do, we try to add them.
        var pluginManager = new PlugInManager(null, serviceProvider.GetService<ILoggerFactory>()!, serviceProvider, referenceHandler);
        pluginManager.DiscoverAndRegisterPlugIns();

        var typesWithCustomConfig = pluginManager.KnownPlugInTypes.Where(t => t.GetInterfaces().Contains(typeof(ISupportDefaultCustomConfiguration))).ToDictionary(t => t.GUID, t => t);

        using var notificationSuspension = context.SuspendChangeNotifications();
        var typesWithMissingCustomConfigs = configs.Where(c => string.IsNullOrWhiteSpace(c.CustomConfiguration) && typesWithCustomConfig.ContainsKey(c.TypeId)).ToList();
        if (typesWithMissingCustomConfigs.Any())
        {
            typesWithMissingCustomConfigs.ForEach(c => this.CreateDefaultPlugInConfiguration(typesWithCustomConfig[c.TypeId]!, c, referenceHandler));
            _ = context.SaveChangesAsync().AsTask().WaitAndUnwrapException();
        }

        var typesWithMissingConfigs = pluginManager.KnownPlugInTypes.Where(t => configs.All(c => c.TypeId != t.GUID)).ToList();
        if (!typesWithMissingConfigs.Any())
        {
            return configs;
        }

        configs.AddRange(this.CreateMissingPlugInConfigurations(typesWithMissingConfigs, persistenceContextProvider, referenceHandler));
        _ = context.SaveChangesAsync().AsTask().WaitAndUnwrapException();
        return configs;
    }

    private async ValueTask OnDatabaseInitializedAsync(IServiceProvider services)
    {
        try
        {
            if (services.GetService<PlugInManager>() is not { } plugInManager
                || services.GetService<IPersistenceContextProvider>() is not { } persistenceContextProvider)
            {
                return;
            }

            var configurations = await this.LoadPlugInConfigurationsAsync(plugInManager, persistenceContextProvider).ConfigureAwait(false);
            plugInManager.ReadConfigurations(configurations);

            if (services.GetService<ICollection<PlugInConfiguration>>() is { } registeredConfigurations)
            {
                // The registered collection was created before the data initialization
                // and would keep the outdated (or empty) configurations otherwise.
                registeredConfigurations.Clear();
                configurations.ForEach(registeredConfigurations.Add);
            }

            this._logger.Information("Applied {count} plugin configurations after the database initialization.", configurations.Count);
        }
        catch (Exception ex)
        {
            this._logger.Error(ex, "Error when applying the plugin configurations after the database initialization.");
        }
    }

    private async ValueTask<List<PlugInConfiguration>> LoadPlugInConfigurationsAsync(PlugInManager plugInManager, IPersistenceContextProvider persistenceContextProvider)
    {
        if (plugInManager.CustomConfigReferenceHandler is ByDataSourceReferenceHandler referenceHandler)
        {
            // The data source of the reference handler was loaded (or not) before the data
            // initialization. Without reloading it, the references within the custom plugin
            // configurations would be resolved on the previous - now deleted - game configuration.
            var dataSource = referenceHandler.DataSource;
            await dataSource.ForceDiscardChangesAsync().ConfigureAwait(false);
            var gameConfiguration = await dataSource.GetOwnerAsync().ConfigureAwait(false);

            // The configurations of the data source are used, so that they stay alive
            // as long as the reference handler does.
            return gameConfiguration.PlugInConfigurations.ToList();
        }

        using var context = persistenceContextProvider.CreateNewTypedContext(typeof(PlugInConfiguration), false);
        return (await context.GetAsync<PlugInConfiguration>().ConfigureAwait(false)).ToList();
    }

    private IEnumerable<PlugInConfiguration> CreateMissingPlugInConfigurations(IEnumerable<Type> plugInTypes, IPersistenceContextProvider persistenceContextProvider, ReferenceHandler referenceHandler)
    {
        GameConfiguration? gameConfiguration;

        using (var context = persistenceContextProvider.CreateNewContext())
        {
            gameConfiguration = context.GetAsync<GameConfiguration>().AsTask().WaitAndUnwrapException().FirstOrDefault();
        }

        if (gameConfiguration is null)
        {
            // The database is not initialized yet - the plugin configurations are created
            // together with the game configuration.
            this._logger.Warning("No game configuration found in the database, so the missing plugin configurations can't be created yet.");
            yield break;
        }

        using var saveContext = persistenceContextProvider.CreateNewContext(gameConfiguration);
        saveContext.Attach(gameConfiguration);
        foreach (var plugInType in plugInTypes)
        {
            var plugInConfiguration = saveContext.CreateNew<PlugInConfiguration>();
            plugInConfiguration.TypeId = plugInType.GUID;
            plugInConfiguration.IsActive = !plugInType.IsAssignableTo(typeof(IDisabledByDefault));
            gameConfiguration.PlugInConfigurations.Add(plugInConfiguration);
            if (plugInType.GetInterfaces().Contains(typeof(ISupportDefaultCustomConfiguration)))
            {
                this.CreateDefaultPlugInConfiguration(plugInType, plugInConfiguration, referenceHandler);
            }

            yield return plugInConfiguration;
        }

        using var notificationSuspension = saveContext.SuspendChangeNotifications();
        _ = saveContext.SaveChangesAsync().AsTask().WaitAndUnwrapException();
    }

    private void CreateDefaultPlugInConfiguration(Type plugInType, PlugInConfiguration plugInConfiguration, ReferenceHandler referenceHandler)
    {
        try
        {
            var plugin = (ISupportDefaultCustomConfiguration)Activator.CreateInstance(plugInType)!;
            var defaultConfig = plugin.CreateDefaultConfig();
            plugInConfiguration.SetConfiguration(defaultConfig, referenceHandler);
        }
        catch (Exception ex)
        {
            this._logger.Warning(ex, "Could not create custom default configuration for plugin type {plugInType}", plugInType);
        }
    }

    private ushort DetermineUshort(string parameterName, string[] args, ushort defaultValue)
    {
        var parameter = args.FirstOrDefault(a => a.StartsWith($"-{parameterName}:", StringComparison.InvariantCultureIgnoreCase));
        if (parameter != null
            && int.TryParse(parameter.Substring(parameter.IndexOf(':') + 1), out int value)
            && value is >= 0 and <= ushort.MaxValue)
        {
            return (ushort)value;
        }

        return defaultValue;
    }

    private bool IsAdminPanelEnabled(string[] args) => this.IsFeatureEnabled("adminpanel", args);

    private bool IsFeatureEnabled(string featureName, string[] args)
    {
        var parameter = args.FirstOrDefault(a => a.StartsWith($"-{featureName}:", StringComparison.InvariantCultureIgnoreCase));
        if (parameter is null)
        {
            return true;
        }

        return parameter.Substring(parameter.IndexOf(':') + 1).StartsWith("enabled", StringComparison.InvariantCultureIgnoreCase);
    }

    private string GetVersionParameter(string[] args)
    {
        var parameter = args.FirstOrDefault(a => a.StartsWith("-version:", StringComparison.InvariantCultureIgnoreCase));
        if (parameter is null)
        {
            return "season6"; // default
        }

        return parameter.Substring(parameter.IndexOf(':') + 1);
    }

    private async Task<IMigratableDatabaseContextProvider> DeterminePersistenceContextProviderAsync(string[] args, ILoggerFactory loggerFactory, IConfigurationChangeListener changeListener, IConfigurationChangePublisher changePublisher)
    {
        var version = this.GetVersionParameter(args);

        IMigratableDatabaseContextProvider contextProvider;
        if (args.Contains("-demo"))
        {
            var inMemoryProvider = new InMemoryPersistenceContextProvider();
            contextProvider = inMemoryProvider;
            await this.InitializeDataAsync(version, loggerFactory, contextProvider).ConfigureAwait(false);
            inMemoryProvider.ChangePublisher = changePublisher;
        }
        else
        {
            contextProvider = await this.PrepareRepositoryProviderAsync(args.Contains("-reinit"), version, loggerFactory, changeListener).ConfigureAwait(false);
        }

        await this.InstallAncientUpdatesAsync(contextProvider).ConfigureAwait(false);

        if (await RibbonBoxShopUpdateInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false))
        {
            this._logger.Information("Added ribbon boxes to the Lorencia bar for 1,000 Zen each.");
        }

        if (await RibbonBoxRewardsUpdateInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false))
        {
            this._logger.Information("Installed the approved red, green and blue ribbon box contents.");
        }

        if (await PetsAndQuestItemsNotDroppableUpdateInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false))
        {
            this._logger.Information("Made the pets, mounts and quest items undroppable.");
        }

        if (await RibbonOpeningOddsAndBloodCastleUpdateInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false))
        {
            this._logger.Information("Installed corrected ribbon opening odds and Blood Castle completion payouts.");
        }

        await this.InstallDevilSquareRewardsAsync(contextProvider).ConfigureAwait(false);
        await this.InstallReusableEventTicketsAsync(contextProvider).ConfigureAwait(false);
        await this.InstallBonusProgressionAsync(contextProvider).ConfigureAwait(false);

        if (await CherryBlossomRewardsInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false))
        {
            this._logger.Information("Installed Cherry Blossom Play-Box and Noria branch rewards.");
        }

        if (await CrywolfEventInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false))
        {
            this._logger.Information("Installed the data of the crywolf event. The event stays disabled until its plug-in is enabled.");
        }

        if (await BloodCastleRewardBalanceInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false))
        {
            this._logger.Information("Installed fixed Blood Castle experience and repaired empty Ribbon payouts.");
        }

        if (await ChocolateBonusStockInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false))
        {
            this._logger.Information("Installed missing bonus test stock and empty Red/Blue Chocolate rewards.");
        }

        if (await LorenciaShopLayoutInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false))
        {
            this._logger.Information("Installed Lorencia bar horizontal progression layout.");
        }

        if (await ChocolateEndgameInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false))
        {
            this._logger.Information("Installed reviewed Chocolate endgame rewards and disabled socket functionality.");
        }

        if (await KundunProgressionInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false))
        {
            this._logger.Information("Installed pre-Pink Kundun +1 through +5 Excellent progression.");
        }

        if (await CherryExchangeRevisionInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false))
        {
            this._logger.Information("Installed six equal rewards for each Cherry Blossom leaf exchange.");
        }

        if (await AbsoluteBonusProgressionInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false))
        {
            this._logger.Information("Installed absolute monster bonus chances and fruit-free Heaven rewards.");
        }

        if (await ArchangelWeaponSpeedUpdateInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false))
        {
            this._logger.Information("Installed attack speed 50 for the Divine Archangel weapons and the Absolute Scepter.");
        }

        if (await CherryWeightedExchangesInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false))
        {
            this._logger.Information("Installed weighted Red and Golden Cherry Blossom exchanges.");
        }

        if (await UniqueRewardWeightsInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false))
        {
            this._logger.Information("Installed unique equipment reward weights without class-route duplication.");
        }

        if (await RewardCategoryRatiosInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false))
        {
            this._logger.Information("Installed armor-focused reward category ratios with normalized internal weights preserved.");
        }

        if (await ChaosCastleBoxRewardsInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false))
        {
            this._logger.Information("Installed approved Chaos Castle Ancient box rewards on both worlds.");
        }

        if (await WorldGameplayParityInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false))
        {
            this._logger.Information("Installed matching bonus progression on all worlds, preserving EXP and player data.");
        }

        if (await FlameRangeAndCadenceInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false))
        {
            this._logger.Information("Installed the enlarged Scroll of Flame area and two guaranteed hits.");
        }

        if (await ChaosItemUpgradeRatesInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false))
        {
            this._logger.Information("Installed item upgrade bases 60/60/55/55/20/20 and Luck +20 for both worlds.");
        }

        if (await ZyroLorenciaSpotInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false))
        {
            this._logger.Information("Moved Wandering Merchant Zyro's Lorencia spawn point to 124/144.");
        }

        if (await ReportedFixesInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false))
        {
            this._logger.Information("Enabled the stat commands, set Scroll of Flame to a 1-tile radius and limited Loch's Feather to Dark Phoenix.");
        }

        if (await FlameRadiusOnePointFiveInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false))
        {
            this._logger.Information("Set the Scroll of Flame radius to 1.5 tiles.");
        }

        if (await RemoveShopValuablesInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false))
        {
            this._logger.Information("Removed jewels, boxes and other valuables from the shops.");
        }

        if (await ArenaWarriorMonstersInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false))
        {
            this._logger.Information("Added the Arena Warrior monsters and their Arena spawns.");
        }

        if (await InvisibleSetInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false))
        {
            this._logger.Information("Added the Invisible set.");
        }

        if (await ElfSoldierBuffDurationInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false))
        {
            this._logger.Information("Set the Elf Soldier buff duration to 2 hours 30 minutes.");
        }

        if (await BonusOpeningRedistributionInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false))
        {
            this._logger.Information("Installed the new opening chances of Silver, Gold, Heart of Love, Firecracker and Box of Heaven.");
        }

        if (await BonusLevelSourcesInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false))
        {
            this._logger.Information("Installed the level-based sources of the small bonuses.");
        }

        if (await InfernoMonsterScalingAndDropTimeInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false))
        {
            this._logger.Information("Set the item drop time to 30 seconds and installed the monster scaling of server 1.");
        }

        if (await ShopPotionStacksInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false))
        {
            this._logger.Information("Potions now stack to 50 and the shops sell them in amounts of 1, 10 and 25.");
        }

        if (await InfernoAttackRate150Installer.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false))
        {
            this._logger.Information("Raised the monster attack rate increase of server 1 to 150%.");
        }

        if (await QuestItemDropRatesInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false))
        {
            this._logger.Information("Made the class quest items rarer.");
        }

        if (await ResetFruitTiersInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false))
        {
            this._logger.Information("Set the fruit costs of the resets (25, 50, 75, 100 and 150 fruits per reset range).");
        }

        if (await MonsterBalanceInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false))
        {
            this._logger.Information("Installed the monster balance (the x5 server gets its own monster scaling, common drops halved, no excellent rings or pendants).");
        }

        if (await ShopPotionLayoutInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false))
        {
            this._logger.Information("Laid the shop potions out in aligned rows.");
        }

        if (await HealthLossPerHitInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false))
        {
            this._logger.Information("Installed the health loss per hit of the Imp, the Demon and the wings.");
        }

        if (await LorenciaBarCustomItemsInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false))
        {
            this._logger.Information("Added the Invisible set and the Mace of King to the shop of Lumen the Barmaid.");
        }

        if (await InfernoGoldenMonstersInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false))
        {
            this._logger.Information("Boosted the Golden monsters of server 1.");
        }

        if (await DarkSkeletonMonstersInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false))
        {
            this._logger.Information("Added the Dark Skeleton and Dark Reaper monsters and their Devias test spawns.");
        }

        if (await DarkSkeletonDropsInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false))
        {
            this._logger.Information("Gave the Dark Skeleton and Dark Reaper their box drops.");
        }

        if (await DarkSkeletonValuesChangeInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false))
        {
            this._logger.Information("Changed the values and drops of the Dark Skeleton and Dark Reaper.");
        }

        if (await DarkMageInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false))
        {
            this._logger.Information("Added the Dark Mage, its drops and its Devias test spawn.");
        }

        if (await DarkReaperAttackDelayInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false))
        {
            this._logger.Information("The Dark Reaper now hits once every 5 seconds.");
        }

        if (await DarkInvasionBothServersInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false))
        {
            this._logger.Information("The Dark Skeleton invasion now also runs on server 2 (internal id 1) with monsters at half strength.");
        }

        if (await FallenGuardsInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false))
        {
            this._logger.Information("Added the Fallen Guardian and Fallen Sentinel monsters and their Duel Arena test spawns.");
        }

        if (await FixFallenGuardsSpawnMapInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false))
        {
            this._logger.Information("Moved the Fallen Guardian and Fallen Sentinel test spawns to the Arena map.");
        }

        if (await RemoveFallenGuardsInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false))
        {
            this._logger.Information("Removed the Fallen Guardian and Fallen Sentinel test monsters.");
        }

        if (await AddFallenAngelsInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false))
        {
            this._logger.Information("Added the five fallen angel monsters (1114-1118) and their test spawns.");
        }

        if (await SlowFallenAngelAttacksInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false))
        {
            this._logger.Information("Slowed down the fallen angel attacks (1114-1118) to one every 5 to 7 seconds.");
        }

        if (await FallenWizardPowerWaveInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false))
        {
            this._logger.Information("The Fallen Wizard (1117) now attacks with Power Wave.");
        }

        if (await FallenWizardEnergyBallInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false))
        {
            this._logger.Information("The Fallen Wizard (1117) attacks with Energy Ball again.");
        }

        if (await RemoveBloodCastleAngelsInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false))
        {
            this._logger.Information("Removed the Blood Castle angel test monsters (1119, 1120) and their Devias spawns.");
        }

        if (await IcarusPhoenixFeatherOnlyInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false))
        {
            this._logger.Information("Removed Loch's Feather (level 0) from all drop groups: it now only comes from the Icarus Phoenix invasion.");
        }

        if (await RestoreIcarusDarkPhoenixInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false))
        {
            this._logger.Information("Restored the normal Dark Phoenix spawn on Icarus.");
        }

        if (await AddAzurePhoenixInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false))
        {
            this._logger.Information("Added the Azure Phoenix (1121) event monster.");
        }

        if (await AzurePhoenixMessagesInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false))
        {
            this._logger.Information("The Icarus Phoenix invasion messages name the Azure Phoenix.");
        }

        if (await AddSeaWormInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false))
        {
            this._logger.Information("Gave the Sea Worm (monster 50) its drops for the Atlans Sea Worm invasion.");
        }

        if (await AddGhostAndPouchInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false))
        {
            this._logger.Information("Added the Fire Flame Ghost (463) and the Fortune Pouch (365) with their drops for their events.");
        }

        if (await CherryPlayBoxInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false))
        {
            this._logger.Information("Installed the Cherry Blossom Play-Box drops and the new Golden branch exchange.");
        }

        if (await DoppelgangerChestRewardsInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false))
        {
            this._logger.Information("The Doppelganger reward chests got their new rewards.");
        }

        if (await ImperialGuardianDataInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false))
        {
            this._logger.Information("Added the Imperial Guardian event data.");
        }

        if (await IllusionTempleDataInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false))
        {
            this._logger.Information("Added the Illusion Temple event data.");
        }

        // After the Illusion Temple data, which it changes.
        if (await RolandQuestMasterInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false))
        {
            this._logger.Information("Set up Roland the Quest Master and moved the Illusion Temple entrance to the Illusion Sorcerer.");
        }

        if (await QuestChapterOneInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false))
        {
            this._logger.Information("Added the quests of all resets to Roland the Quest Master.");
        }

        if (await DeviasYetiSpawnsInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false))
        {
            this._logger.Information("Added standard Yetis to Devias.");
        }

        if (await OriginalMonsterSpawnsInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false))
        {
            this._logger.Information("Set the monster spawns of the normal maps and Blood Castle 1 to 7 to the original Season 6 ones.");
        }

        if (await HuntingSpotsInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false))
        {
            this._logger.Information("Added the hunting spots.");
        }

        if (await StoryChainInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false))
        {
            this._logger.Information("Added chapters 1 and 2 of the story chain to Roland the Quest Master.");
        }

        if (await BattleSetsInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false))
        {
            this._logger.Information("Added the Battle armor sets.");
        }

        if (await ElfSoldierQuestsRemovedInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false))
        {
            this._logger.Information("Removed all quests from the Shadow Phantom Soldier.");
        }

        if (await AddWhiteRabbitInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false))
        {
            this._logger.Information("Added the White Rabbit (413) of the White Rabbit invasion.");
        }

        if (await WhiteRabbitBothServersInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false))
        {
            this._logger.Information("The White Rabbit invasion now runs on both servers (10 each) and spawns in Elbeland too.");
        }

        if (await AddDeathKingInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false))
        {
            this._logger.Information("Added the Death King (55) and the Death Bone (56) of the Death King invasion.");
        }

        if (await IcarusPhoenixBothServersInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false))
        {
            this._logger.Information("The Icarus Phoenix invasion now runs on both servers.");
        }

        if (await CastleSiegePerServerInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false))
        {
            this._logger.Information("Every game server got its own Castle Siege settings: 5x on Saturday, 500x on Sunday.");
        }

        if (await AddDivineClawsInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false))
        {
            this._logger.Information("Added the Divine Claws of the Archangel (0, 56), dropping from the Red Ribbon Box.");
        }

        if (await DivineClawsSpeedInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false))
        {
            this._logger.Information("The Divine Claws of the Archangel now have attack speed 40.");
        }

        if (await AddBlessedArchangelWeaponsInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false))
        {
            this._logger.Information("Added the six Blessed Archangel weapons (0/51, 0/61, 2/25, 4/30, 5/49, 5/50).");
        }

        if (await AddPreviewShieldsInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false))
        {
            this._logger.Information("Added the thirteen preview shields (group 6, numbers 22-34).");
        }

        await this.ReadSystemConfigurationAsync(contextProvider).ConfigureAwait(false);

        return contextProvider;
    }

    private async Task InstallBonusProgressionAsync(IPersistenceContextProvider contextProvider)
    {
        if (await BonusProgressionInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false))
        {
            this._logger.Information("Installed approved bonus progression and Star rewards.");
        }
    }

    private async Task InstallReusableEventTicketsAsync(IPersistenceContextProvider contextProvider)
    {
        if (await ReusableEventTicketsInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false))
        {
            this._logger.Information("Installed reusable BC, DS and Kalima tickets and Lumen test listings.");
        }
    }

    private async Task InstallDevilSquareRewardsAsync(IPersistenceContextProvider contextProvider)
    {
        if (await DevilSquareRewardsUpdateInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false))
        {
            this._logger.Information("Installed the reviewed Devil Square completion rewards.");
        }

        if (await DevilSquareFinalRewardsInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false))
        {
            this._logger.Information("Installed final Devil Square EXP and removed completion items; Zen payouts are unchanged.");
        }

        if (await DevilSquareSevenExperienceInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false))
        {
            this._logger.Information("Installed revised Devil Square seven completion EXP.");
        }
    }

    private async Task InstallAncientUpdatesAsync(IPersistenceContextProvider contextProvider)
    {
        if (await AncientTierBoxUpdateInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false))
        {
            this._logger.Information("Installed the approved Ancient box rewards and Lorencia shop listings.");
        }

        if (await TierOneAncientStatsUpdateInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false))
        {
            this._logger.Information("Installed the approved Tier 1 Ancient full-set stat bonuses.");
        }

        if (await TierTwoAncientStatsUpdateInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false))
        {
            this._logger.Information("Installed the approved Tier 2 Ancient full-set stat bonuses.");
        }

        if (await ArgoSpiritTierTwoUpdateInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false))
        {
            this._logger.Information("Replaced Gaia with Argo Spirit in the approved Tier 2 Ancient rewards.");
        }

        if (await MoveBrassToGoldMedalInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false))
        {
            this._logger.Information("Moved the Brass armor set to the Gold Medal rewards and added Bronze to the Silver Medal.");
        }

        if (await RemoveDeviasTestSpawnsInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false))
        {
            this._logger.Information("Removed the test monster spawns (Dark Skeleton, Reaper, Mage and the fallen angels) from Devias.");
        }

        if (await RebalanceArchangelWeaponsInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false))
        {
            this._logger.Information("Rebalanced the Divine and Blessed Archangel weapons.");
        }

        if (await BarShopExpansionInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false))
        {
            this._logger.Information("Expanded the Lorencia bar shops (Thompson with the preview shields, Lumen with the Blessed weapons).");
        }

        if (await BattleSetTestShopInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false))
        {
            this._logger.Information("Added the temporary Battle set shops to Lorencia.");
        }

        if (await LandOfTrialsBoloReworkInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false))
        {
            this._logger.Information("Reworked the Land of Trials spawns and camps, Erohim's excellent drops, the fruit bonus and Bolo's shop.");
        }

        if (await SilverMedalLevelsInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false))
        {
            this._logger.Information("The Silver Medal now drops from monsters of level 20 to 42.");
        }

        if (await GoldenDragonMessagesInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false))
        {
            this._logger.Information("The Golden Invasion is now announced as the Golden Dragon invasion.");
        }

        if (await DungeonHellSpidersInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false))
        {
            this._logger.Information("Added the Hell Spiders to the Dungeon.");
        }

        if (await DungeonSkeletonsInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false))
        {
            this._logger.Information("Added the Dungeon skeletons and updated the monster names.");
        }

        if (await StoryChapters3To5Installer.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false))
        {
            this._logger.Information("Added chapters 3 to 5 of the story quest chain.");
        }

        if (await StoryRepeatHuntsInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false))
        {
            this._logger.Information("Stepped up the repeated hunts of the story quest chain.");
        }

        if (await SellFruitsInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false))
        {
            this._logger.Information("Fruits can be sold to NPC merchants again.");
        }

        if (await LifeOptionAndSoulRateInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false))
        {
            this._logger.Information("Item options now go up to +28, and the Jewel of Soul succeeds with 65 %.");
        }

        if (await SpotSpacingInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false))
        {
            this._logger.Information("Moved the monster spots which were too close together.");
        }

        if (await InfernoHealthAndSeaWormInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false))
        {
            this._logger.Information("Raised the monster health of server 1 and strengthened the Sea Worm.");
        }

        if (await JewelDropRateInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false))
        {
            this._logger.Information("Ordinary monsters now drop a jewel with a chance of 0.1 %.");
        }

        if (await SkeletonNamesHealthAndElfBuffInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false))
        {
            this._logger.Information("Updated the skeleton names, the x500 monster health and the Elf Soldier buff.");
        }

        if (await PetAndSealBalanceInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false))
        {
            this._logger.Information("Installed the pet, mount and seal balance update.");
        }

        // Must stay after the pet balance, which sets the older Pet Skeleton values.
        if (await XShopBalanceInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false))
        {
            this._logger.Information("Installed the X shop balance update.");
        }

        if (await EventGoblinPointsInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false))
        {
            this._logger.Information("Set the Goblin Points of the event monsters.");
        }

        if (await LevelAfterResetInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false))
        {
            this._logger.Information("Characters are now level 1 after a reset.");
        }

        if (await JewelDropLoweredInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false))
        {
            this._logger.Information("Ordinary monsters now drop a jewel with a chance of 0.085 %.");
        }

        if (await ScrollOfEmperorDropInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false))
        {
            this._logger.Information("The Scroll of Emperor now drops with a chance of 3 %.");
        }

        if (await ClassQuestDropsInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false))
        {
            this._logger.Information("The class quest items now drop with a chance of 1 %.");
        }

        if (await GoldenInvasionRewardsInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false))
        {
            this._logger.Information("The Golden Invasion has its new monster counts and drops.");
        }
    }

    private async Task<IMigratableDatabaseContextProvider> PrepareRepositoryProviderAsync(bool reinit, string version, ILoggerFactory loggerFactory, IConfigurationChangeListener changeListener)
    {
        var contextProvider = new PersistenceContextProvider(loggerFactory, changeListener);
        if (reinit || !await contextProvider.DatabaseExistsAsync().ConfigureAwait(false))
        {
            // The database can be provisioned externally (e.g. by a Kubernetes operator,
            // infrastructure-as-code, or a managed cloud database), where the connecting role is
            // typically not permitted to create or drop databases. Enabling
            // Database:AssumeExternallyProvisioned keeps the existing database and only builds its
            // schema via migrations, instead of dropping and recreating it. The default (false)
            // preserves the original drop-and-recreate behaviour; an explicit -reinit always recreates.
            var assumeExternallyProvisioned = !reinit
                && this._configuration.GetValue<bool>("Database:AssumeExternallyProvisioned");

            this._logger.Information(assumeExternallyProvisioned
                ? "Building the schema on the externally-provisioned database (no drop/create)..."
                : "The database is getting (re-)initialized...");
            using var update = await contextProvider.ReCreateDatabaseAsync(dropExistingDatabase: !assumeExternallyProvisioned).ConfigureAwait(false);
            await this.InitializeDataAsync(version, loggerFactory, contextProvider).ConfigureAwait(false);
            this._logger.Information("...initialization finished.");
        }
        else if (!await contextProvider.IsDatabaseUpToDateAsync().ConfigureAwait(false))
        {
            if (_systemConfiguration?.AutoUpdateSchema is true || await contextProvider.ShouldDoAutoSchemaUpdateAsync().ConfigureAwait(false))
            {
                Console.WriteLine("The database schema needs to be updated before the server can be started. Updating...");
                await contextProvider.ApplyAllPendingUpdatesAsync().ConfigureAwait(false);
                Console.WriteLine("The database schema has been successfully updated.");
            }
            else
            {
                Console.WriteLine("The database schema needs to be updated before the server can be started. Apply update? (y/n)");
                var key = Console.ReadLine()?.ToLowerInvariant();
                if (key == "y")
                {
                    await contextProvider.ApplyAllPendingUpdatesAsync().ConfigureAwait(false);
                    Console.WriteLine("The database schema has been successfully updated.");
                }
                else
                {
                    Console.WriteLine("Cancelled the schema update process, can't start the server.");
                    return null!;
                }
            }
        }
        else
        {
            // everything is fine and ready
        }

        return contextProvider;
    }

    private static IPacketCaptureService CreatePacketCaptureService(IServiceProvider serviceProvider)
    {
        var serverProvider = serviceProvider.GetService<IServerProvider>()
                             ?? throw new InvalidOperationException($"{nameof(IServerProvider)} not registered.");
        var bufferSize = _systemConfiguration?.NetworkAnalyzerLiveBufferSize ?? 0;
        return new PacketCaptureService(
            serverProvider,
            bufferSize > 0 ? bufferSize : LiveCapturedConnection.DefaultMaximumPacketCount);
    }

    private async Task ReadSystemConfigurationAsync(IPersistenceContextProvider persistenceContextProvider)
    {
        using var context = persistenceContextProvider.CreateNewTypedContext(typeof(SystemConfiguration), false);
        var config = (await context.GetAsync<SystemConfiguration>().ConfigureAwait(false)).FirstOrDefault();
        if (config != null)
        {
            _systemConfiguration = config;
        }

        ServerTimeZone = this.ResolveServerTimeZone(_systemConfiguration?.TimeZoneId);
    }

    private TimeZoneInfo ResolveServerTimeZone(string? timeZoneId)
    {
        if (string.IsNullOrWhiteSpace(timeZoneId))
        {
            return TimeZoneInfo.Utc;
        }

        try
        {
            // FindSystemTimeZoneById accepts both IANA and Windows ids on all platforms since .NET 6 (ICU).
            return TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
        }
        catch (Exception ex) when (ex is TimeZoneNotFoundException or InvalidTimeZoneException)
        {
            this._logger.Warning(ex, "Could not resolve configured server time zone '{TimeZoneId}'. Falling back to UTC.", timeZoneId);
            return TimeZoneInfo.Utc;
        }
    }

    private async Task InitializeDataAsync(string version, ILoggerFactory loggerFactory, IPersistenceContextProvider contextProvider)
    {
        var serviceContainer = new ServiceContainer();
        serviceContainer.AddService(typeof(ILoggerFactory), loggerFactory);
        serviceContainer.AddService(typeof(IPersistenceContextProvider), contextProvider);

        var referenceHandler = new ByDataSourceReferenceHandler(
            new GameConfigurationDataSource(serviceContainer.GetService<ILogger<GameConfigurationDataSource>>()!, contextProvider));

        var plugInManager = new PlugInManager(null, loggerFactory, serviceContainer, referenceHandler);
        plugInManager.DiscoverAndRegisterPlugInsOf<IDataInitializationPlugIn>();
        var initialization = plugInManager.GetStrategy<IDataInitializationPlugIn>(version) ?? throw new Exception("Data initialization plugin not found");
        await initialization.CreateInitialDataAsync(3, true).ConfigureAwait(false);
    }
}

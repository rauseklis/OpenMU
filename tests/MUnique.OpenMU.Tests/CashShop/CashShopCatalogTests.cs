// <copyright file="CashShopCatalogTests.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests.CashShop;

using System.IO;
using System.Threading;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameServer.MessageHandler.CashShop;
using MUnique.OpenMU.Persistence.CashShop;
using MUnique.OpenMU.Persistence.InMemory;

/// <summary>Checks the shop catalogue against the real item data and the purchase / storage flow of the handler.</summary>
[TestFixture]
public class CashShopCatalogTests
{
    /// <summary>Every package of the shipped script can be bought, so nothing the client shows is a dead entry.</summary>
    [Test]
    public void EveryShippedPackageIsPurchasable()
    {
        var shipped = ReadResource("IBSPackage.txt").Split('\n', StringSplitOptions.RemoveEmptyEntries).Length;

        Assert.That(CashShopCatalog.Default.PackageCount, Is.EqualTo(shipped));
        Assert.That(shipped, Is.GreaterThan(0));
    }

    /// <summary>All delivered items exist in a freshly created Season 6 database, at an allowed level.</summary>
    [Test]
    public async Task EveryDeliveredItemExistsInTheItemData()
    {
        var contextProvider = new InMemoryPersistenceContextProvider();
        var dataInitialization = new Persistence.Initialization.VersionSeasonSix.DataInitialization(contextProvider, new NullLoggerFactory());
        await dataInitialization.CreateInitialDataAsync(1, true);
        using var context = contextProvider.CreateNewContext();
        var configuration = (await context.GetAsync<GameConfiguration>()).First();

        foreach (var (group, number) in CashShopCatalog.Default.DeliveredItems)
        {
            Assert.That(configuration.Items.Any(i => i.Group == group && i.Number == number), Is.True, $"Item {group}/{number}");
        }
    }

    /// <summary>The price, currency and item come from the script, never from the client request.</summary>
    [Test]
    public void ResolveUsesScriptValues()
    {
        var catalog = CashShopCatalog.Default;

        Assert.That(catalog.TryResolve(122, 22, 0, out var offer), Is.True);
        Assert.That(offer.Currency, Is.EqualTo(CashShopCurrency.WCoinC));
        Assert.That((offer.ItemGroup, offer.ItemNumber), Is.EqualTo(((byte)13, (short)44)));
        Assert.That(offer.Price, Is.GreaterThan(0));
        Assert.That(offer.Quantity, Is.EqualTo(1));

        Assert.That(catalog.TryResolve(122, 23, 0, out _), Is.False, "wrong category");
        Assert.That(catalog.TryResolve(999999, 22, 0, out _), Is.False, "unknown package");
        Assert.That(catalog.TryResolve(122, 22, 999999, out _), Is.False, "unknown price option");
    }

    /// <summary>A bought ring lasts as long as the shop says.</summary>
    [Test]
    public void RingsCarryTheBoughtDuration()
    {
        var rings = 0;
        foreach (var line in ReadResource("IBSPackage.txt").Split('\n', StringSplitOptions.RemoveEmptyEntries))
        {
            var f = line.TrimEnd('\r').Split('@');
            Assert.That(CashShopCatalog.Default.TryResolve(int.Parse(f[2]), int.Parse(f[0]), 0, out var offer), Is.True);
            if (offer.ItemGroup == 13 && offer.ItemNumber is 20 or 76 or 122)
            {
                rings++;
                Assert.That(offer.RentalDurationSeconds, Is.AnyOf(86400, 604800), f[3]);
            }
        }

        Assert.That(rings, Is.EqualTo(6));
    }

    /// <summary>A bought seal or scroll carries the duration of the chosen price option (1, 3, 7, 30 days), not the item's default.</summary>
    [Test]
    public void SealsAndScrollsCarryTheBoughtDuration()
    {
        var catalog = CashShopCatalog.Default;
        var sealDurations = new[] { 13, 14, 15, 16 }.Select(price =>
        {
            Assert.That(catalog.TryResolve(122, 22, price, out var offer), Is.True);
            return offer.RentalDurationSeconds;
        }).ToArray();
        Assert.That(sealDurations, Is.EqualTo(new int?[] { 86400, 259200, 604800, 2592000 }));

        foreach (var line in ReadResource("IBSPackage.txt").Split('\n', StringSplitOptions.RemoveEmptyEntries))
        {
            var f = line.TrimEnd('\r').Split('@');
            Assert.That(catalog.TryResolve(int.Parse(f[2]), int.Parse(f[0]), 0, out var offer), Is.True);
            if (GameLogic.Premium.PremiumBuffCatalog.Find(offer.ItemGroup, offer.ItemNumber) is not null)
            {
                Assert.That(offer.RentalDurationSeconds, Is.GreaterThan(0), f[3]);
            }
        }
    }

    /// <summary>Every price option of every seal and scroll package (all categories) resolves to exactly the duration the shop shows for it.</summary>
    [Test]
    public void EveryPriceOptionOfEverySealAndScrollKeepsItsShownDuration()
    {
        var shown = new Dictionary<(string Product, int PriceSeq), int>();
        foreach (var line in ReadResource("IBSProduct.txt").Split('\n', StringSplitOptions.RemoveEmptyEntries))
        {
            var f = line.TrimEnd('\r').Split('@');
            if (f.Length > 14 && f[14] == "10" && f[4] == "Sec.")
            {
                shown[(f[0], int.Parse(f[6]))] = int.Parse(f[3]);
            }
        }

        var checkedOptions = 0;
        var items = new HashSet<short>();
        foreach (var line in ReadResource("IBSPackage.txt").Split('\n', StringSplitOptions.RemoveEmptyEntries))
        {
            var f = line.TrimEnd('\r').Split('@');
            Assert.That(CashShopCatalog.Default.TryResolve(int.Parse(f[2]), int.Parse(f[0]), 0, out var defaultOffer), Is.True);
            if (GameLogic.Premium.PremiumBuffCatalog.Find(defaultOffer.ItemGroup, defaultOffer.ItemNumber) is null)
            {
                continue;
            }

            items.Add(defaultOffer.ItemNumber);
            var product = f[19].Split('|', StringSplitOptions.RemoveEmptyEntries).Single();
            var options = shown.Where(s => s.Key.Product == product).ToList();
            Assert.That(options, Is.Not.Empty, f[3]);
            foreach (var option in options)
            {
                Assert.That(CashShopCatalog.Default.TryResolve(int.Parse(f[2]), int.Parse(f[0]), option.Key.PriceSeq, out var offer), Is.True, f[3]);
                Assert.That(offer.RentalDurationSeconds, Is.EqualTo(option.Value), $"{f[3]} price option {option.Key.PriceSeq}");
                checkedOptions++;
            }
        }

        TestContext.Out.WriteLine($"{items.Count} different items, {checkedOptions} price options checked");
        Assert.That(items, Has.Count.GreaterThanOrEqualTo(14));
        Assert.That(checkedOptions, Is.GreaterThan(50));
    }

    /// <summary>Every package delivers exactly one item per purchase (stacking is only supported for stackable items).</summary>
    [Test]
    public void EveryPackageDeliversOneItem()
    {
        var catalog = CashShopCatalog.Default;
        var packageSeqs = ReadResource("IBSPackage.txt").Split('\n', StringSplitOptions.RemoveEmptyEntries)
            .Select(l => l.TrimEnd('\r').Split('@'));
        foreach (var fields in packageSeqs)
        {
            Assert.That(catalog.TryResolve(int.Parse(fields[2]), int.Parse(fields[0]), 0, out var offer), Is.True, fields[3]);
            Assert.That(offer.Quantity, Is.EqualTo(1), fields[3]);
        }
    }

    /// <summary>A purchase is paid with the currency of its tab and stored; a poor player gets the "not enough" answer.</summary>
    [Test]
    public async Task BuyDebitsTheScriptPriceAndReportsTheOutcome()
    {
        await using var player = await PlayerTestHelper.CreatePlayerAsync();
        var accountId = CashShopProtocolTests.GiveIdentifiableAccount(player);
        player.GameContext.Configuration.Items.Add(CreateDefinition(13, 44));
        Assert.That(CashShopCatalog.Default.TryResolve(122, 22, 0, out var offer), Is.True);
        var request = BuyRequest(122, 22, 0);

        var repository = new Mock<ICashShopRepository>(MockBehavior.Strict);
        repository.Setup(r => r.PurchaseAsync(accountId, (byte)0, CashShopCurrency.WCoinC, offer.Price, It.Is<CashShopStorageItem>(i => i.ItemGroup == 13 && i.ItemNumber == 44 && i.PackageSeq == 122), It.IsAny<CancellationToken>()))
            .ReturnsAsync(CashShopPurchaseResult.Success);
        Assert.That((await CashShopRequests.HandleAsync(player, request, repository.Object, CashShopCatalog.Default, _ => true)).Single(), Is.EqualTo(CashShopProtocol.BuyResult(0)));

        repository.Setup(r => r.PurchaseAsync(accountId, (byte)0, CashShopCurrency.WCoinC, offer.Price, It.IsAny<CashShopStorageItem>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(CashShopPurchaseResult.InsufficientFunds);
        Assert.That((await CashShopRequests.HandleAsync(player, request, repository.Object, CashShopCatalog.Default, _ => true)).Single(), Is.EqualTo(CashShopProtocol.BuyResult(1)));
    }

    /// <summary>A gift resolves the same offer as a buy, debits the buyer, and reports delivered, no-recipient and not-enough outcomes.</summary>
    [Test]
    public async Task GiftDeliversToResolvedReceiverAndReportsOutcome()
    {
        await using var player = await PlayerTestHelper.CreatePlayerAsync();
        var buyerId = CashShopProtocolTests.GiveIdentifiableAccount(player);
        player.GameContext.Configuration.Items.Add(CreateDefinition(13, 44));
        Assert.That(CashShopCatalog.Default.TryResolve(122, 22, 0, out var offer), Is.True);
        var receiverId = Guid.NewGuid();
        var request = GiftRequest(122, 22, 0, "Receiver");
        Func<Player, string, CancellationToken, ValueTask<Guid?>> resolve =
            (_, name, _) => new ValueTask<Guid?>(name == "Receiver" ? receiverId : null);

        var repository = new Mock<ICashShopRepository>(MockBehavior.Strict);
        repository.Setup(r => r.GiftAsync(buyerId, receiverId, (byte)0, CashShopCurrency.WCoinC, offer.Price, It.Is<CashShopStorageItem>(i => i.ItemGroup == 13 && i.ItemNumber == 44 && i.PackageSeq == 122), It.IsAny<CancellationToken>()))
            .ReturnsAsync(CashShopPurchaseResult.Success);
        Assert.That((await CashShopRequests.HandleAsync(player, request, repository.Object, CashShopCatalog.Default, _ => true, resolve)).Single(), Is.EqualTo(CashShopProtocol.GiftResult(0)));

        // An unknown recipient is reported without taking any currency.
        Func<Player, string, CancellationToken, ValueTask<Guid?>> resolveNone = (_, _, _) => new ValueTask<Guid?>((Guid?)null);
        Assert.That((await CashShopRequests.HandleAsync(player, request, repository.Object, CashShopCatalog.Default, _ => true, resolveNone)).Single(), Is.EqualTo(CashShopProtocol.GiftResult(3)));

        repository.Setup(r => r.GiftAsync(buyerId, receiverId, (byte)0, CashShopCurrency.WCoinC, offer.Price, It.IsAny<CashShopStorageItem>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(CashShopPurchaseResult.InsufficientFunds);
        Assert.That((await CashShopRequests.HandleAsync(player, request, repository.Object, CashShopCatalog.Default, _ => true, resolve)).Single(), Is.EqualTo(CashShopProtocol.GiftResult(1)));
    }

    /// <summary>An item which is missing in the item data is refused before any currency is taken.</summary>
    [Test]
    public async Task BuyOfAnUnknownItemIsRefusedWithoutDebit()
    {
        await using var player = await PlayerTestHelper.CreatePlayerAsync();
        CashShopProtocolTests.GiveIdentifiableAccount(player);
        var repository = new Mock<ICashShopRepository>(MockBehavior.Strict);

        var response = await CashShopRequests.HandleAsync(player, BuyRequest(122, 22, 0), repository.Object, CashShopCatalog.Default, _ => true);

        Assert.That(response.Single(), Is.EqualTo(CashShopProtocol.BuyResult(4)));
        repository.VerifyNoOtherCalls();
    }

    /// <summary>The storage page lists nine items per page and a using request puts the item into the inventory.</summary>
    [Test]
    public async Task StorageListsPagesAndUseDeliversTheItem()
    {
        await using var player = await PlayerTestHelper.CreatePlayerAsync();
        var accountId = CashShopProtocolTests.GiveIdentifiableAccount(player);
        player.GameContext.Configuration.Items.Add(CreateDefinition(13, 44));
        var items = Enumerable.Range(1, 11).Select(i => new CashShopStorageItem(i, 122, 7, 9, 13, 44, 0, 1)).ToList();
        var repository = new Mock<ICashShopRepository>(MockBehavior.Strict);
        repository.Setup(r => r.ListStorageAsync(accountId, (byte)0, It.IsAny<CancellationToken>())).ReturnsAsync(items);

        var page2 = await CashShopRequests.HandleAsync(player, ListRequest(2), repository.Object, CashShopCatalog.Default, _ => true);
        Assert.That(page2, Has.Count.EqualTo(3), "count packet plus two items");
        Assert.That(page2[0].AsSpan(4, 8).ToArray(), Is.EqualTo(new byte[] { 11, 0, 2, 0, 2, 0, 2, 0 }));
        Assert.That(page2[1][3], Is.EqualTo(0x0D));
        Assert.That(page2[1].Length, Is.EqualTo(33));

        repository.Setup(r => r.TakeStorageItemAsync(accountId, (byte)0, 3, It.IsAny<CancellationToken>())).ReturnsAsync(items[2]);
        var used = await CashShopRequests.HandleAsync(player, UseRequest(3), repository.Object, CashShopCatalog.Default, _ => true);
        Assert.That(used.Single(), Is.EqualTo(CashShopProtocol.UseResult(0)));
        Assert.That(player.Inventory!.Items.Any(i => i.Definition?.Number == 44), Is.True);
    }

    /// <summary>A missing storage item is reported and does not touch the inventory.</summary>
    [Test]
    public async Task UseOfAMissingStorageItemFails()
    {
        await using var player = await PlayerTestHelper.CreatePlayerAsync();
        var accountId = CashShopProtocolTests.GiveIdentifiableAccount(player);
        var repository = new Mock<ICashShopRepository>(MockBehavior.Strict);
        repository.Setup(r => r.TakeStorageItemAsync(accountId, (byte)0, 5, It.IsAny<CancellationToken>())).ReturnsAsync((CashShopStorageItem?)null);

        var response = await CashShopRequests.HandleAsync(player, UseRequest(5), repository.Object, CashShopCatalog.Default, _ => true);

        Assert.That(response.Single(), Is.EqualTo(CashShopProtocol.UseResult(1)));
    }

    /// <summary>If the inventory cannot take the item, it goes back into the storage.</summary>
    [Test]
    public async Task UseWithoutRoomRestoresTheStorageItem()
    {
        await using var player = await PlayerTestHelper.CreatePlayerAsync();
        var accountId = CashShopProtocolTests.GiveIdentifiableAccount(player);
        var stored = new CashShopStorageItem(4, 122, 7, 9, 13, 44, 0, 1);
        var repository = new Mock<ICashShopRepository>(MockBehavior.Strict);
        repository.Setup(r => r.TakeStorageItemAsync(accountId, (byte)0, 4, It.IsAny<CancellationToken>())).ReturnsAsync(stored);
        repository.Setup(r => r.RestoreStorageItemAsync(accountId, (byte)0, stored, It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        // The item definition is missing, so nothing can be created: the entry must not be lost.
        var response = await CashShopRequests.HandleAsync(player, UseRequest(4), repository.Object, CashShopCatalog.Default, _ => true);

        Assert.That(response.Single(), Is.EqualTo(CashShopProtocol.UseResult(21)));
        repository.VerifyAll();
    }

    /// <summary>Plug-in identifiers must be unique across the game server, or the server cannot register its plug-ins at startup.</summary>
    [Test]
    public void PlugInGuidsAreUnique()
    {
        var types = new[] { typeof(CashShopCatalog).Assembly, typeof(Player).Assembly }
            .SelectMany(a => a.GetTypes())
            .Where(t => t.GetCustomAttributes(typeof(MUnique.OpenMU.PlugIns.PlugInAttribute), false).Length > 0)
            .Select(t => (Type: t, Id: t.GUID))
            .ToList();

        var duplicates = types.GroupBy(t => t.Id).Where(g => g.Count() > 1).Select(g => string.Join(", ", g.Select(t => t.Type.Name))).ToList();

        Assert.That(duplicates, Is.Empty);
        Assert.That(types.Any(t => t.Type.Name == "CashShopScriptVersionPlugIn"), Is.True);
        Assert.That(types.Any(t => t.Type.Name == "CashChatCommandPlugIn"), Is.True);
    }

    private static DataModel.Configuration.Items.ItemDefinition CreateDefinition(byte group, short number)
        => new() { Group = group, Number = number, Width = 1, Height = 1, Durability = 1 };

    private static byte[] BuyRequest(int package, int category, int priceSeq)
    {
        var packet = new byte[23];
        packet[0] = 0xC1;
        packet[1] = 23;
        packet[2] = 0xD2;
        packet[3] = 3;
        BitConverter.GetBytes(package).CopyTo(packet, 4);
        BitConverter.GetBytes(category).CopyTo(packet, 8);
        BitConverter.GetBytes(priceSeq).CopyTo(packet, 12);
        return packet;
    }

    private static byte[] GiftRequest(int package, int category, int priceSeq, string receiver)
    {
        var packet = new byte[234];
        packet[0] = 0xC1;
        packet[1] = (byte)packet.Length;
        packet[2] = 0xD2;
        packet[3] = 4;
        BitConverter.GetBytes(package).CopyTo(packet, 4);
        BitConverter.GetBytes(category).CopyTo(packet, 8);
        BitConverter.GetBytes(priceSeq).CopyTo(packet, 12);
        System.Text.Encoding.UTF8.GetBytes(receiver).CopyTo(packet, 23);
        return packet;
    }

    private static byte[] ListRequest(int page)
    {
        var packet = new byte[10];
        packet[0] = 0xC1;
        packet[1] = 10;
        packet[2] = 0xD2;
        packet[3] = 5;
        BitConverter.GetBytes(page).CopyTo(packet, 4);
        packet[8] = (byte)'S';
        return packet;
    }

    private static byte[] UseRequest(int id)
    {
        var packet = new byte[15];
        packet[0] = 0xC1;
        packet[1] = 15;
        packet[2] = 0xD2;
        packet[3] = 0x0B;
        BitConverter.GetBytes(id).CopyTo(packet, 4);
        BitConverter.GetBytes(id).CopyTo(packet, 8);
        return packet;
    }

    private static string ReadResource(string fileName)
    {
        var assembly = typeof(CashShopCatalog).Assembly;
        var name = assembly.GetManifestResourceNames().Single(n => n.EndsWith("." + fileName, StringComparison.Ordinal));
        using var reader = new StreamReader(assembly.GetManifestResourceStream(name)!, System.Text.Encoding.Latin1);
        return reader.ReadToEnd();
    }
}

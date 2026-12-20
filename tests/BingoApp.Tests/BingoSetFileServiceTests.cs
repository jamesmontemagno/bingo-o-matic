using System.Text;
using BingoApp.Models;
using BingoApp.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BingoApp.Tests;

[TestClass]
public class BingoSetFileServiceTests
{
    [TestMethod]
    public void ExportAndImportRoundTripCreatesANewSetId()
    {
        var original = new BingoSet
        {
            Id = Guid.NewGuid(),
            Name = "Team Night",
            Items = ["Pizza", "Trivia", "Prizes"]
        };

        var file = BingoSetFileService.Export(original);
        var imported = BingoSetFileService.Import(file);

        Assert.AreNotEqual(original.Id, imported.Id);
        Assert.AreEqual(original.Name, imported.Name);
        CollectionAssert.AreEqual(original.Items, imported.Items);
        StringAssert.Contains(file, "\"format\": \"bingo-o-matic-set\"");
        StringAssert.Contains(file, "\"version\": 1");
    }

    [TestMethod]
    public void ImportRejectsMalformedJson()
    {
        Assert.ThrowsException<FormatException>(() => BingoSetFileService.Import("{"));
    }

    [TestMethod]
    public async Task ImportStreamRejectsInvalidUtf8()
    {
        await using var stream = new MemoryStream(new byte[] { 0xc3, 0x28 });

        await Assert.ThrowsExceptionAsync<FormatException>(() => BingoSetFileService.ImportAsync(stream));
    }

    [TestMethod]
    public async Task ImportStreamAcceptsUtf8ByteOrderMark()
    {
        var json = BingoSetFileService.Export(new BingoSet { Name = "UTF-8 Set", Items = ["A"] });
        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(json)).ToArray();
        await using var stream = new MemoryStream(bytes);

        var imported = await BingoSetFileService.ImportAsync(stream);

        Assert.AreEqual("UTF-8 Set", imported.Name);
        CollectionAssert.AreEqual(new[] { "A" }, imported.Items);
    }

    [DataTestMethod]
    [DataRow("{\"format\":\"bingo-o-matic-set\",\"version\":2,\"name\":\"Set\",\"items\":[\"A\"]}")]
    [DataRow("{\"format\":\"other\",\"version\":1,\"name\":\"Set\",\"items\":[\"A\"]}")]
    [DataRow("{\"format\":\"bingo-o-matic-set\",\"version\":1,\"name\":\" \",\"items\":[\"A\"]}")]
    [DataRow("{\"format\":\"bingo-o-matic-set\",\"version\":1,\"name\":\"Set\"}")]
    [DataRow("{\"format\":\"bingo-o-matic-set\",\"version\":1,\"name\":\"Set\",\"items\":[]}")]
    [DataRow("{\"format\":\"bingo-o-matic-set\",\"version\":1,\"name\":\"Set\",\"items\":[1]}")]
    [DataRow("{\"format\":\"bingo-o-matic-set\",\"version\":1,\"name\":\"Set\",\"items\":[\"A\",\"a\"]}")]
    [DataRow("{\"format\":\"bingo-o-matic-set\",\"version\":1,\"name\":\"Set\",\"items\":[\"\"]}")]
    [DataRow("{\"format\":\"bingo-o-matic-set\",\"version\":1,\"name\":\"Set\",\"name\":\"Other\",\"items\":[\"A\"]}")]
    [DataRow("{\"format\":\"bingo-o-matic-set\",\"version\":1,\"name\":\"Set\",\"items\":[\"A\"],\"id\":\"123\"}")]
    public void ImportRejectsMalformedUnsupportedAndDuplicateFields(string json)
    {
        Assert.ThrowsException<FormatException>(() => BingoSetFileService.Import(json));
    }

    [TestMethod]
    public async Task DuplicateImportDoesNotReplaceTheExistingSet()
    {
        await using var service = new BingoSetService(new MemoryBrowserStorageService());
        var existing = new BingoSet { Name = "Team Night", Items = ["Original"] };
        await service.AddSetAsync(existing);

        var imported = BingoSetFileService.Import(
            BingoSetFileService.Export(new BingoSet { Name = "team night", Items = ["Replacement"] }));

        await Assert.ThrowsExceptionAsync<ArgumentException>(() => service.AddSetAsync(imported));

        var stored = await service.GetByNameAsync(existing.Name);
        Assert.IsNotNull(stored);
        CollectionAssert.AreEqual(existing.Items, stored.Items);
    }

    [TestMethod]
    public void ExportRejectsSetsThatCannotBeImported()
    {
        var set = new BingoSet { Name = "Too large", Items = ["A", "a"] };

        Assert.ThrowsException<FormatException>(() => BingoSetFileService.Export(set));
    }

    [TestMethod]
    public void ExportRejectsFilesLargerThanTheImportLimit()
    {
        var set = new BingoSet
        {
            Name = "Large",
            Items = [new string('x', BingoSetFileService.MaximumFileSize)]
        };

        Assert.ThrowsException<FormatException>(() => BingoSetFileService.Export(set));
    }

    [TestMethod]
    public void ImportMeasuresTheFileLimitInUtf8Bytes()
    {
        var json = new string('é', BingoSetFileService.MaximumFileSize / 2 + 1);

        Assert.ThrowsException<FormatException>(() => BingoSetFileService.Import(json));
    }

    private sealed class MemoryBrowserStorageService : IBrowserStorageService
    {
        private readonly Dictionary<string, object> _items = new();

        public ValueTask InitializeAsync(string storeName) => ValueTask.CompletedTask;

        public ValueTask<T?> GetItemAsync<T>(string key) =>
            ValueTask.FromResult(_items.TryGetValue(key, out var item) ? (T)item : default);

        public ValueTask<IEnumerable<T>> GetAllItemsAsync<T>() =>
            ValueTask.FromResult<IEnumerable<T>>(_items.Values.OfType<T>().ToArray());

        public ValueTask SetItemAsync<T>(string key, T item)
        {
            _items[key] = item!;
            return ValueTask.CompletedTask;
        }

        public ValueTask SetItemsAsync<T>(IDictionary<string, T> items)
        {
            _items.Clear();
            foreach (var item in items)
                _items[item.Key] = item.Value!;
            return ValueTask.CompletedTask;
        }

        public ValueTask RemoveItemAsync(string key)
        {
            _items.Remove(key);
            return ValueTask.CompletedTask;
        }

        public ValueTask ClearAsync()
        {
            _items.Clear();
            return ValueTask.CompletedTask;
        }
    }
}

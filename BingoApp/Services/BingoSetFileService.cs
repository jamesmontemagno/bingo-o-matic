using System.Text;
using System.Text.Json;
using BingoApp.Models;

namespace BingoApp.Services;

public static class BingoSetFileService
{
    private const string FileFormat = "bingo-o-matic-set";
    private const int FileVersion = 1;
    private static readonly UTF8Encoding StrictUtf8 = new(false, true);
    public const int MaximumFileSize = 1024 * 1024;
    private const int MaximumItems = 10_000;

    public static string Export(BingoSet set)
    {
        ArgumentNullException.ThrowIfNull(set);
        ValidateSet(set.Name, set.Items);

        var json = JsonSerializer.Serialize(
            new PortableBingoSet(FileFormat, FileVersion, set.Name, set.Items),
            new JsonSerializerOptions { WriteIndented = true, PropertyNamingPolicy = JsonNamingPolicy.CamelCase });
        if (Encoding.UTF8.GetByteCount(json) > MaximumFileSize)
            throw new FormatException("The bingo set is too large to export as a portable file.");
        return json;
    }

    public static async Task<BingoSet> ImportAsync(Stream stream)
    {
        ArgumentNullException.ThrowIfNull(stream);

        using var contents = new MemoryStream();
        var buffer = new byte[81920];
        int bytesRead;
        while ((bytesRead = await stream.ReadAsync(buffer.AsMemory())) > 0)
        {
            if (contents.Length + bytesRead > MaximumFileSize)
                throw new FormatException("The bingo set file is too large.");
            await contents.WriteAsync(buffer.AsMemory(0, bytesRead));
        }

        var bytes = contents.ToArray();
        var offset = bytes.AsSpan().StartsWith(Encoding.UTF8.Preamble)
            ? Encoding.UTF8.Preamble.Length
            : 0;
        string json;
        try
        {
            json = StrictUtf8.GetString(bytes, offset, bytes.Length - offset);
        }
        catch (DecoderFallbackException exception)
        {
            throw new FormatException("The bingo set file is not valid UTF-8 text.", exception);
        }

        return Import(json);
    }

    public static BingoSet Import(string json)
    {
        ArgumentNullException.ThrowIfNull(json);
        if (Encoding.UTF8.GetByteCount(json) > MaximumFileSize)
            throw new FormatException("The bingo set file is too large.");

        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(json, new JsonDocumentOptions { MaxDepth = 8 });
        }
        catch (JsonException exception)
        {
            throw new FormatException("The bingo set file is not valid JSON.", exception);
        }

        using (document)
        {
            return Import(document.RootElement);
        }
    }

    private static BingoSet Import(JsonElement root)
    {
        if (root.ValueKind != JsonValueKind.Object)
            throw new FormatException("The bingo set file must contain a JSON object.");

        var properties = new Dictionary<string, JsonElement>(StringComparer.Ordinal);
        foreach (var property in root.EnumerateObject())
        {
            if (property.Name is not ("format" or "version" or "name" or "items"))
                throw new FormatException($"Unknown bingo set field: {property.Name}.");
            if (!properties.TryAdd(property.Name, property.Value))
                throw new FormatException($"Duplicate bingo set field: {property.Name}.");
        }

        if (properties.Count != 4)
            throw new FormatException("The bingo set file is missing required fields.");
        if (properties["format"].ValueKind != JsonValueKind.String ||
            properties["format"].GetString() != FileFormat)
            throw new FormatException("This is not a Bingo-o-matic set file.");
        if (properties["version"].ValueKind != JsonValueKind.Number ||
            !properties["version"].TryGetInt32(out var version) ||
            version != FileVersion)
            throw new FormatException("This bingo set file version is not supported.");
        if (properties["name"].ValueKind != JsonValueKind.String)
            throw new FormatException("The bingo set name must be text.");
        if (properties["items"].ValueKind != JsonValueKind.Array)
            throw new FormatException("The bingo set items must be an array.");

        var name = properties["name"].GetString()!;
        var itemValues = properties["items"].EnumerateArray().ToArray();
        if (itemValues.Length > MaximumItems)
            throw new FormatException($"A bingo set cannot contain more than {MaximumItems} items.");

        var items = new string[itemValues.Length];
        for (var index = 0; index < itemValues.Length; index++)
        {
            if (itemValues[index].ValueKind != JsonValueKind.String)
                throw new FormatException("Every bingo set item must be text.");
            items[index] = itemValues[index].GetString()!;
        }

        ValidateSet(name, items);
        return new BingoSet { Name = name, Items = items };
    }

    private static void ValidateSet(string name, string[]? items)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new FormatException("A bingo set must have a name.");
        if (items is null || items.Length == 0)
            throw new FormatException("A bingo set must contain at least one item.");
        if (items.Length > MaximumItems)
            throw new FormatException($"A bingo set cannot contain more than {MaximumItems} items.");

        var uniqueItems = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var item in items)
        {
            if (string.IsNullOrWhiteSpace(item))
                throw new FormatException("Bingo set items cannot be empty.");
            if (!uniqueItems.Add(item))
                throw new FormatException("Bingo set items cannot contain duplicates.");
        }
    }

    private sealed record PortableBingoSet(string Format, int Version, string Name, string[] Items);
}

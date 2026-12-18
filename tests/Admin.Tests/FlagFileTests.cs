using System.Text.Json;
using System.Text.Json.Nodes;
using Xunit;

namespace Admin.Tests;

public sealed class FlagFileTests : IDisposable
{
    private const string Document = """
        {"flags":{
          "demo":{"state":"ENABLED","variants":{"on":true,"off":false},"defaultVariant":"off","metadata":{"owner":"test"}},
          "other":{"state":"ENABLED","variants":{"blue":"blue"},"defaultVariant":"blue"}
        }}
        """;

    private readonly string path = Path.GetTempFileName();
    public void Dispose() => File.Delete(path);

    [Fact]
    public void RoundTripPreservesMetadataAndOtherFlags()
    {
        File.WriteAllText(path, Document);
        var store = new FlagFile(path);
        var (flags, revision) = store.Read();
        Assert.Equal("on", FlagFile.Next("demo", flags["demo"]));
        Assert.False(store.TryChange("other", revision));
        Assert.True(store.TryChange("demo", revision));
        var (updated, current) = store.Read();
        Assert.Equal("off", FlagFile.Next("demo", updated["demo"]));
        Assert.False(store.TryChange("demo", revision));
        Assert.True(store.TryChange("demo", current));
        Assert.True(JsonNode.DeepEquals(JsonNode.Parse(Document), store.Read().Flags.Root));
    }

    [Theory]
    [InlineData("demo", "missing")]
    [InlineData("demo", null)]
    [InlineData("demo", "true")]
    [InlineData(" ", "off")]
    public void RejectsInvalidFormWithoutWriting(string key, string? variant)
    {
        var json = Document.Replace("demo", key).Replace("\"defaultVariant\":\"off\"", $"\"defaultVariant\":{JsonSerializer.Serialize(variant)}");
        File.WriteAllText(path, json);
        var store = new FlagFile(path);
        Assert.False(store.TryChange(key, store.Read().Revision));
        Assert.Equal(json, File.ReadAllText(path));
    }

    [Theory]
    [InlineData("{")]
    [InlineData("{\"flags\":{\"a\":{},\"a\":{}}}")]
    public void RejectsMalformedOrDuplicateJson(string json)
    {
        File.WriteAllText(path, json);
        Assert.ThrowsAny<JsonException>(() => new FlagFile(path).Read());
    }
}

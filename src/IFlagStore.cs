using System.Text.Json.Nodes;

namespace Admin;

public interface IFlagStore
{
    ValueTask<(JsonObject Flags, string Revision)> ReadAsync();
    ValueTask<bool> TryChangeAsync(string key, string revision);
}

internal static class FlagDocument
{
    public static JsonObject Parse(ReadOnlySpan<byte> bytes) =>
        JsonNode.Parse(bytes, null, new() { AllowDuplicateProperties = false })?["flags"]?.AsObject()
        ?? throw new InvalidDataException();
}

using System.Text.Json.Nodes;
using System.Security.Cryptography;

namespace Admin;

public sealed class FlagFile(string path) : IFlagStore
{
    private readonly Lock gate = new();

    ValueTask<(JsonObject Flags, string Revision)> IFlagStore.ReadAsync() => new(Read());

    ValueTask<bool> IFlagStore.TryChangeAsync(string key, string revision) => new(TryChange(key, revision));

    public static string? Next(string key, JsonNode? node)
    {
        if (!string.IsNullOrWhiteSpace(key) &&
            node is JsonObject flag && flag["state"]?.ToString() == "ENABLED" &&
            !flag.ContainsKey("targeting") && flag["variants"] is JsonObject variants &&
            variants.Count == 2 && JsonNode.DeepEquals(variants["on"], JsonValue.Create(true)) &&
            JsonNode.DeepEquals(variants["off"], JsonValue.Create(false)))
        {
            return flag["defaultVariant"]?.ToString() switch
            {
                "on" => "off",
                "off" => "on",
                _ => null
            };
        }
        return null;
    }

    public bool TryChange(string key, string revision)
    {
        lock (gate)
        {
            var (flags, current) = Read();
            if (revision != current || Next(key, flags[key]) is not string next)
            {
                return false;
            }
            flags[key]!["defaultVariant"] = next;
            var temp = $"{path}.{Guid.NewGuid():N}.tmp";
            try
            {
                File.WriteAllText(temp, flags.Root.ToJsonString(new System.Text.Json.JsonSerializerOptions { WriteIndented = true }));
                File.Move(temp, path, overwrite: true);
                return true;
            }
            finally
            {
                File.Delete(temp);
            }
        }
    }

    public (JsonObject Flags, string Revision) Read()
    {
        var bytes = File.ReadAllBytes(path);
        return (FlagDocument.Parse(bytes), Convert.ToHexString(SHA256.HashData(bytes)));
    }
}

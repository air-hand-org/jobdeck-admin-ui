using System.Text.Json;

using var client = new HttpClient();
using var before = await JsonDocument.ParseAsync(Console.OpenStandardInput());
using var after = JsonDocument.Parse(await client.GetStringAsync(args[0]));
if (before.RootElement.GetProperty("generation").GetString() != after.RootElement.GetProperty("generation").GetString())
{
    throw new InvalidDataException("Restart rewrote the unchanged flag object.");
}

using var stored = JsonDocument.Parse(await client.GetStringAsync($"{args[0]}?alt=media"));
var flags = stored.RootElement.GetProperty("flags");
if (stored.RootElement.GetProperty("metadata").GetProperty("owner").GetString() != "local" ||
    flags.GetProperty("local-only").GetProperty("state").GetString() != "DISABLED" ||
    flags.GetProperty("cloudsql-retry-suppression").GetProperty("defaultVariant").GetString() != "on" ||
    flags.GetProperty("demo-hello-enabled").GetProperty("defaultVariant").GetString() != "off")
{
    throw new InvalidDataException("Expected the new flag alongside unchanged local settings.");
}

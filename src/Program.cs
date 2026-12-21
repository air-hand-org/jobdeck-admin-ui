using Admin;

var builder = WebApplication.CreateBuilder(args);
if (!builder.Environment.IsDevelopment())
{
    throw new InvalidOperationException("Local development only. No authentication configured.");
}

builder.Services.AddRazorComponents();
IFlagStore store = builder.Configuration["STORAGE_EMULATOR_HOST"] is { Length: > 0 } host
    ? await GcsFlagStore.CreateAsync(host, builder.Configuration["FLAGS_BUCKET"] ?? "jobdeck-flags")
    : new FlagFile(Path.GetFullPath(builder.Configuration["FlagsPath"] ?? "flags.json"));
builder.Services.AddSingleton(store);
var app = builder.Build();
app.UseAntiforgery();
app.MapGet("/", () => Results.Redirect("/flags"));
app.MapRazorComponents<Flags>();
app.MapPost("/flags/change", async (IFlagStore flags, [Microsoft.AspNetCore.Mvc.FromForm] string key,
    [Microsoft.AspNetCore.Mvc.FromForm] string revision) =>
    await flags.TryChangeAsync(key, revision) ? Results.Redirect("/flags") : Results.Conflict("Reload /flags and check the current definition."));
app.Run();

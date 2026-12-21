using Admin;

var builder = WebApplication.CreateBuilder(args);
if (!builder.Environment.IsDevelopment())
{
    throw new InvalidOperationException("Local development only. No authentication configured.");
}

if (string.IsNullOrWhiteSpace(builder.Configuration["urls"]) && builder.Configuration["PORT"] is string port)
{
    if (!int.TryParse(port, out var number) || number is < 1 or > 65535)
    {
        throw new InvalidOperationException("PORT must be between 1 and 65535.");
    }
    builder.WebHost.UseUrls($"http://0.0.0.0:{number}");
}

builder.Services.AddRazorComponents();
builder.Services.AddSingleton(new FlagFile(Path.GetFullPath(builder.Configuration["FlagsPath"] ?? "flags.json")));
var app = builder.Build();
app.UseAntiforgery();
app.MapGet("/", () => Results.Redirect("/flags"));
app.MapRazorComponents<Flags>();
app.MapPost("/flags/change", (FlagFile store, [Microsoft.AspNetCore.Mvc.FromForm] string key,
    [Microsoft.AspNetCore.Mvc.FromForm] string revision) =>
    store.TryChange(key, revision) ? Results.Redirect("/flags") : Results.Conflict("Reload /flags and check the current definition."));
app.Run();

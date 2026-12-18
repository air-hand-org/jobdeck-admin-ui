using Admin;

var builder = WebApplication.CreateBuilder(args);
if (!builder.Environment.IsDevelopment())
{
    throw new InvalidOperationException("Local development only. No authentication configured.");
}

builder.WebHost.ConfigureKestrel(server => server.Listen(System.Net.IPAddress.Loopback, 5187));
builder.Configuration["AllowedHosts"] = "127.0.0.1;localhost";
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

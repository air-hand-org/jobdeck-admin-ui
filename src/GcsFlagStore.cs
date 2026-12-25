using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Google;
using Google.Apis.Http;
using Google.Cloud.Storage.V1;

namespace Admin;

internal sealed class GcsFlagStore(StorageClient client, string bucket) : IFlagStore
{
    private const string ObjectName = "flags.json";

    public static async Task<GcsFlagStore> CreateAsync(string host, string bucket)
    {
        if (!Uri.TryCreate(host, UriKind.Absolute, out var endpoint) || endpoint.Scheme != Uri.UriSchemeHttp ||
            endpoint.AbsolutePath != "/" || endpoint.UserInfo.Length != 0 || endpoint.Query.Length != 0 || endpoint.Fragment.Length != 0)
        {
            throw new InvalidOperationException("STORAGE_EMULATOR_HOST must be an HTTP origin (http://host:port).");
        }

        var client = new StorageClientBuilder
        {
            BaseUri = new Uri(endpoint, "storage/v1/").AbsoluteUri,
            UnauthenticatedAccess = true,
            HttpClientFactory = new EmulatorHttpClientFactory(endpoint)
        }.Build();
        var store = new GcsFlagStore(client, bucket);
        await store.InitializeAsync();
        return store;
    }

    private async Task InitializeAsync()
    {
        try
        {
            await client.GetBucketAsync(bucket);
        }
        catch (GoogleApiException ex) when (ex.HttpStatusCode == HttpStatusCode.NotFound)
        {
            try
            {
                await client.CreateBucketAsync("jobdeck-local", bucket);
            }
            catch (GoogleApiException conflict) when (conflict.HttpStatusCode == HttpStatusCode.Conflict)
            {
                // Another instance created the bucket.
            }
        }

        using var seed = typeof(GcsFlagStore).Assembly.GetManifestResourceStream("flags.example.json")
            ?? throw new InvalidOperationException("Bundled flags.example.json is missing.");
        var defaults = (await JsonNode.ParseAsync(seed))?["flags"]?.AsObject()
            ?? throw new InvalidDataException("Bundled flags.example.json has no flags.");

        // A competing editor may win the conditional write. Merge again from its revision.
        for (var attempt = 0; attempt < 3; attempt++)
        {
            JsonObject flags;
            string revision;
            try
            {
                (flags, revision) = await ReadAsync();
            }
            catch (GoogleApiException ex) when (ex.HttpStatusCode == HttpStatusCode.NotFound)
            {
                seed.Position = 0;
                if (await UploadAsync(seed, 0))
                {
                    return;
                }

                continue;
            }

            var changed = false;
            foreach (var (key, definition) in defaults)
            {
                if (flags.ContainsKey(key))
                {
                    continue;
                }

                flags.Add(key, definition?.DeepClone());
                changed = true;
            }
            if (!changed || await WriteAsync(flags, revision))
            {
                return;
            }
        }
        throw new InvalidOperationException("Could not initialize flags after repeated concurrent edits.");
    }

    public async ValueTask<(JsonObject Flags, string Revision)> ReadAsync()
    {
        using var stream = new MemoryStream();
        var obj = await client.DownloadObjectAsync(bucket, ObjectName, stream);
        var generation = obj.Generation ?? throw new InvalidDataException("Storage response has no object generation.");
        return (FlagDocument.Parse(stream.GetBuffer().AsSpan(0, (int)stream.Length)), generation.ToString(CultureInfo.InvariantCulture));
    }

    public async ValueTask<bool> TryChangeAsync(string key, string revision)
    {
        var (flags, current) = await ReadAsync();
        if (revision != current || FlagFile.Next(key, flags[key]) is not string next)
        {
            return false;
        }
        flags[key]!["defaultVariant"] = next;
        return await WriteAsync(flags, current);
    }

    private async Task<bool> WriteAsync(JsonObject flags, string current)
    {
        using var data = new MemoryStream(Encoding.UTF8.GetBytes(flags.Root.ToJsonString(new JsonSerializerOptions { WriteIndented = true })));
        return await UploadAsync(data, long.Parse(current, CultureInfo.InvariantCulture));
    }

    private async Task<bool> UploadAsync(Stream data, long generation)
    {
        try
        {
            await client.UploadObjectAsync(bucket, ObjectName, "application/json", data, new() { IfGenerationMatch = generation });
            return true;
        }
        catch (GoogleApiException ex) when (ex.HttpStatusCode == HttpStatusCode.PreconditionFailed)
        {
            return false;
        }
    }

    private sealed class EmulatorHttpClientFactory(Uri endpoint) : HttpClientFactory
    {
        protected override HttpMessageHandler CreateHandler(CreateHttpClientArgs args) =>
            new UploadLocationHandler(endpoint) { InnerHandler = base.CreateHandler(args) };
    }

    private sealed class UploadLocationHandler(Uri endpoint) : DelegatingHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var response = await base.SendAsync(request, cancellationToken);
            if (request.Method == HttpMethod.Post && request.RequestUri?.AbsolutePath.StartsWith("/upload/storage/v1/", StringComparison.Ordinal) == true &&
                response.IsSuccessStatusCode && response.Headers.Location is { IsAbsoluteUri: true } location)
            {
                // fake-gcs-server can advertise its container origin instead of the mapped Aspire address.
                response.Headers.Location = new UriBuilder(endpoint) { Path = location.AbsolutePath, Query = location.Query }.Uri;
            }
            return response;
        }
    }
}

using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Soenneker.Dtos.HttpClientOptions;
using Soenneker.Extensions.Configuration;
using Soenneker.Reddit.Ads.HttpClients.Abstract;
using Soenneker.Utils.HttpClientCache.Abstract;

namespace Soenneker.Reddit.Ads.HttpClients;

public sealed class RedditAdsOpenApiHttpClient : IRedditAdsOpenApiHttpClient
{
    private readonly string _httpClientCacheKey = CreateCacheKey();

    private readonly IHttpClientCache _httpClientCache;
    private readonly IConfiguration _config;

    private static readonly Uri _prodBaseAddress = new("https://ads-api.reddit.com/api/v3/");

    public RedditAdsOpenApiHttpClient(IHttpClientCache httpClientCache, IConfiguration config)
    {
        _httpClientCache = httpClientCache;
        _config = config;
    }

    public ValueTask<HttpClient> Get(CancellationToken cancellationToken = default)
    {
        return _httpClientCache.Get(_httpClientCacheKey, _config, static config =>
        {
            string? baseUrl = config["Reddit:Ads:ClientBaseUrl"];
            if (baseUrl is not null && (!baseUrl.EndsWith('/') || baseUrl.EndsWith("//", StringComparison.Ordinal)))
                baseUrl = string.Concat(baseUrl.AsSpan().TrimEnd('/'), "/");

            var apiKey = config.GetStringStrict("Reddit:Ads:AccessToken");
            string authHeaderName = config["Reddit:Ads:AuthHeaderName"] ?? "Authorization";
            string? template = config["Reddit:Ads:AuthHeaderValueTemplate"];
            string authHeaderValue = template is null ? "Bearer " + apiKey : template.Replace("{token}", apiKey, StringComparison.Ordinal);

            return new HttpClientOptions
            {
                BaseAddress = baseUrl is null ? _prodBaseAddress : new Uri(baseUrl),
                DefaultRequestHeaders = new Dictionary<string, string>
                {
                    {authHeaderName, authHeaderValue},
                }
            };
        }, cancellationToken);
    }

    private static string CreateCacheKey()
    {
        Span<byte> bytes = stackalloc byte[16];
        Guid.NewGuid().TryWriteBytes(bytes);
        return System.Buffers.Text.Base64Url.EncodeToString(bytes);
    }

    public void Dispose()
    {
        _httpClientCache.RemoveSync(_httpClientCacheKey);
    }

    public ValueTask DisposeAsync()
    {
        return _httpClientCache.Remove(_httpClientCacheKey);
    }
}

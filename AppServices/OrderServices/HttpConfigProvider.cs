using Microsoft.Extensions.Configuration;
using System.Text;
using System.Text.Json;

public class HttpConfigProvider : ConfigurationProvider
{
    private readonly string _url;
    private readonly string? _username;
    private readonly string? _password;
    private static Dictionary<string, string>? _lastKnownGood; // cache

    public HttpConfigProvider(string url, string? username = null, string? password = null)
    {
        _url = url;
        _username = username;
        _password = password;
    }

    public override void Load()
    {
        using var client = new HttpClient
        {
            Timeout = TimeSpan.FromSeconds(5) // prevent hang
        };

        // Add Basic Auth if credentials provided
        if (!string.IsNullOrEmpty(_username) && !string.IsNullOrEmpty(_password))
        {
            var bytes = Encoding.UTF8.GetBytes($"{_username}:{_password}");
            var base64 = Convert.ToBase64String(bytes);
            client.DefaultRequestHeaders.Authorization =
                new System.Net.Http.Headers.AuthenticationHeaderValue("Basic", base64);
        }

        Exception? lastEx = null;

        // Retry policy (3 attempts, exponential backoff)
        for (int attempt = 1; attempt <= 3; attempt++)
        {
            try
            {
                var json = client.GetStringAsync(_url).Result;
                var data = JsonSerializer.Deserialize<Dictionary<string, string>>(json);

                if (data != null && data.Any())
                {
                    Data = data;
                    _lastKnownGood = data; // cache successful config
                    return;
                }
            }
            catch (Exception ex)
            {
                lastEx = ex;
                Task.Delay(TimeSpan.FromSeconds(Math.Pow(2, attempt))).Wait();
            }
        }

        // If retries failed, fallback to last known good config
        if (_lastKnownGood != null)
        {
            Data = _lastKnownGood;
        }
        else
        {
            // Fail gracefully (empty config, log error)
            Data = new Dictionary<string, string>();
            Console.WriteLine($"[HttpConfigProvider] ERROR: Could not fetch config from {_url}. {lastEx?.Message}");
        }
    }
}

public class HttpConfigSource : IConfigurationSource
{
    private readonly string _url;
    private readonly string? _username;
    private readonly string? _password;

    public HttpConfigSource(string url, string? username = null, string? password = null)
    {
        _url = url;
        _username = username;
        _password = password;
    }

    public IConfigurationProvider Build(IConfigurationBuilder builder)
        => new HttpConfigProvider(_url, _username, _password);
}

public static class HttpConfigExtensions
{
    public static IConfigurationBuilder AddHttpConfig(
        this IConfigurationBuilder builder,
        string url,
        string? username = null,
        string? password = null)
    {
        return builder.Add(new HttpConfigSource(url, username, password));
    }
}

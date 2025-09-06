using System.Text;
using System.Text.Json;

public class HttpConfigProvider : ConfigurationProvider
{
    private readonly string _url;
    private readonly string? _username;
    private readonly string? _password;

    public HttpConfigProvider(string url, string? username = null, string? password = null)
    {
        _url = url;
        _username = username;
        _password = password;
    }

    public override void Load()
    {
        using var client = new HttpClient();

        // Add Basic Auth header if provided
        if (!string.IsNullOrEmpty(_username) && !string.IsNullOrEmpty(_password))
        {
            var bytes = Encoding.UTF8.GetBytes($"{_username}:{_password}");
            var base64 = Convert.ToBase64String(bytes);
            client.DefaultRequestHeaders.Authorization =
                new System.Net.Http.Headers.AuthenticationHeaderValue("Basic", base64);
        }

        var json = client.GetStringAsync(_url).Result;

        Console.WriteLine($"{json}");



        var data = JsonSerializer.Deserialize<Dictionary<string, string>>(json);
        Data = data ?? new Dictionary<string, string>();

        Console.WriteLine("config data count", data.Count);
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

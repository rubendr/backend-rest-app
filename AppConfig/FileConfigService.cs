using System.Text.Json;

namespace ConfigServer.Services
{
    /// <summary>
    /// Loads JSON configuration files from disk.
    /// Files expected under {root}/{appName}.json and optional {root}/{appName}-{profile}.json
    /// Returns a flattened dictionary where nested keys are joined by ':'.
    /// </summary>
    public class FileConfigService
    {
        private readonly string _rootFolder;
        private readonly JsonSerializerOptions _jsonOptions = new() { PropertyNameCaseInsensitive = true };

        public FileConfigService(string rootFolder)
        {
            _rootFolder = rootFolder;
            if (!Directory.Exists(_rootFolder))
            {
                Directory.CreateDirectory(_rootFolder);
            }
        }

        public async Task<IDictionary<string, string>> GetConfigAsync(string appName, string? profile = null, CancellationToken ct = default)
        {
            var data = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            // Base file: {appName}.json
            var basePath = Path.Combine(_rootFolder, $"{appName}.json");
            if (File.Exists(basePath))
            {
                using var s = File.OpenRead(basePath);
                using var doc = await JsonDocument.ParseAsync(s, cancellationToken: ct);
                FlattenJsonElement(doc.RootElement, prefix: null, data);
            }

            // Profile override: {appName}-{profile}.json
            if (!string.IsNullOrEmpty(profile))
            {
                var profilePath = Path.Combine(_rootFolder, $"{appName}-{profile}.json");
                if (File.Exists(profilePath))
                {
                    using var s = File.OpenRead(profilePath);
                    using var doc = await JsonDocument.ParseAsync(s, cancellationToken: ct);
                    var overrideData = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                    FlattenJsonElement(doc.RootElement, prefix: null, overrideData);

                    // override base keys with profile-specific values
                    foreach (var kv in overrideData)
                        data[kv.Key] = kv.Value;
                }
            }

            return data;
        }

        private void FlattenJsonElement(JsonElement element, string? prefix, IDictionary<string, string> outDict)
        {
            switch (element.ValueKind)
            {
                case JsonValueKind.Object:
                    foreach (var prop in element.EnumerateObject())
                    {
                        var key = string.IsNullOrEmpty(prefix) ? prop.Name : $"{prefix}:{prop.Name}";
                        FlattenJsonElement(prop.Value, key, outDict);
                    }
                    break;

                case JsonValueKind.Array:
                    // For arrays, store each element with an index suffix: key:0, key:1 ...
                    var idx = 0;
                    foreach (var item in element.EnumerateArray())
                    {
                        var key = $"{prefix}:{idx}";
                        FlattenJsonElement(item, key, outDict);
                        idx++;
                    }
                    break;

                default:
                    // primitive
                    outDict[prefix ?? string.Empty] = element.ToString();
                    break;
            }
        }
    }
}

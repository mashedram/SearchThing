using System.Text.Json;
using System.Text.Json.Serialization;
using MelonLoader;

namespace SearchThing.BarcodeNameSystem;

class BnsConfigEntry
{
    [JsonPropertyName("version")]
    public string Version { get; set; }
    [JsonPropertyName("Name")]
    public string Name { get; set; }
    [JsonPropertyName("url")]
    public string Url { get; set; }
}

public static class BnsManager
{
    private static IReadOnlyList<BnsConfigEntry> EnsureDirectory()
    {
        var directory = UserData.BnsConfigPath;
        if (!Directory.Exists(directory))
        {
            Directory.CreateDirectory(directory);
            
            var filePath = Path.Combine(directory, "default.json");
            var writer = File.CreateText(filePath);
            var data = JsonSerializer.Serialize(new BnsConfigEntry()
            {
                Version = "V1",
                Url = "http://localhost:5000"
            });
            writer.Write(data);
            writer.Close();
        }
        
        var files = Directory.GetFiles(directory, "*.json");
        var entries = new List<BnsConfigEntry>();
        foreach (var file in files)
        {
            var reader = File.OpenText(file);
            var data = reader.ReadToEnd();
            reader.Close();
            
            var entry = JsonSerializer.Deserialize<BnsConfigEntry>(data);
            if (entry == null)
            {
                MelonLogger.Warning($"Failed to deserialize BNS config file: {file}");
                continue;
            }
            
            entries.Add(entry);
        }
        
        return entries;
    }
    
    private static readonly Dictionary<string, Func<BnsConfigEntry, IBnsProvider>> _providerFactories = new()
    {
        { "V1", config => new Server.RemoteBnsV1Server(new Uri(config.Url)) }
    };
    private static readonly Dictionary<string, IBnsProvider> _providers = new();
    
    public static void Initialize()
    {
        var entries = EnsureDirectory();
        if (entries.Count == 0)
        {
            MelonLogger.Warning("No BNS config files found.");
            return;
        }
        
        foreach (var bnsConfigEntry in entries)
        {
            var factory = _providerFactories.GetValueOrDefault(bnsConfigEntry.Version);
            if (factory == null)
            {
                MelonLogger.Warning($"No provider factory found for version: {bnsConfigEntry.Version}");
                continue;
            }
            
            var provider = factory(bnsConfigEntry);
            _providers[bnsConfigEntry.Name] = provider;
        }
    }
    
    public static IBnsProvider? GetProvider(string name)
    {
        return _providers.GetValueOrDefault(name);
    }
}
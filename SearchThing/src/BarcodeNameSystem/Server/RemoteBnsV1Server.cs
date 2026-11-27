using System.Net.Http.Json;
using System.Text.Json.Serialization;
using Il2CppSLZ.Marrow.Warehouse;
using SearchThing.Search.Data;
using SearchThing.Util;

namespace SearchThing.BarcodeNameSystem.Server;

class BnsCrateV1
{
    [JsonPropertyName("barcode")]
    public string Barcode { get; set; }
    [JsonPropertyName("name")]
    public string Name { get; set; }
    [JsonPropertyName("author")]
    public string Author { get; set; }
    [JsonPropertyName("tags")]
    public ICollection<string> Tags { get; set; }
    [JsonPropertyName("pallet_name")]
    public string PalletName { get; set; }
}

class BnsSearchResponseV1
{
    [JsonPropertyName("crates")]
    public IReadOnlyList<BnsCrateV1> Crates { get; set; }
}

class BnsSourceResponseV1
{
    [JsonPropertyName("file_id")]
    public long FileId { get; set; }
    [JsonPropertyName("mod_id")]
    public long ModId { get; set; }
}

class RemoteCrateV1 : IBarcodedItemInfo
{
    // TODO : Implement an actual Guid so that the prefab system doesn't freak out
    public Guid Id { get; } = Guid.NewGuid();
    public string Name { get; init; }
    public bool Redacted { get; init; }
    public DateTime DateAdded { get; init; }
    public MarrowBarcode Barcode { get; init; }
}

class RemoteModV1 : IRemoteModItemInfo
{
    public long ModId { get; init; }
    public long FileId { get; init; }
}

public class RemoteBnsV1Server : IBnsProvider
{
    private readonly Uri url;
    
    public RemoteBnsV1Server(Uri url)
    {
        this.url = url;
    }
    
    // There is a 250ms bounce on the search endpoint, so we cache the last search result for 250ms to avoid unnecessary requests.
    private readonly TimeSpan _searchCacheDuration = TimeSpan.FromMilliseconds(250);
    
    private DateTime _lastSearchTime = DateTime.MinValue;
    private Task<IReadOnlyList<RemoteCrateV1>>? _lastSearchTask;

    private string GetPlatformKey()
    {
        return Mod.Platform switch
        {
            ModPlatform.Windows => "windows",
            ModPlatform.Android => "android",
            _ => throw new NotImplementedException()
        };
    }
    
    private string GetSearchUrl(string query)
    {
        return $"{url}/search?query={query}&platform={GetPlatformKey()}";
    }
    
    private string GetSourceUrl(string barcode)
    {
        return $"{url}/source?barcode={barcode}&platform={GetPlatformKey()}";
    }
    
    private async Task<IReadOnlyList<RemoteCrateV1>> SearchInternal(HttpClient client, string query)
    {
        var searchUrl = GetSearchUrl(query);
        var response = await client.GetAsync(searchUrl);
        
        if (!response.IsSuccessStatusCode)
        {
            throw new Exception($"Failed to search for crates. Status code: {response.StatusCode}");
        }
        
        var searchResponse = await response.Content.ReadFromJsonAsync<BnsSearchResponseV1>();
        if (searchResponse == null)
        {
            throw new Exception("Failed to deserialize search response.");
        }
        
        var crates = searchResponse.Crates.Select(crate => new RemoteCrateV1
        {
            Name = crate.Name,
            Barcode = new MarrowBarcode(crate.Barcode),
            Redacted = false,
            DateAdded = DateTime.UtcNow // TODO : This should be the date the crate was added to the database, but we don't have that information from the server.
        }).ToList();
        
        return crates;
    }

    public async Task<IReadOnlyList<IBarcodedItemInfo>> Search(HttpClient client, string query)
    {
        var now = DateTime.UtcNow;
        if (now - _lastSearchTime < _searchCacheDuration && _lastSearchTask != null)
        {
            return await _lastSearchTask;
        }
        
        _lastSearchTime = now;
        _lastSearchTask = SearchInternal(client, query);
        return await _lastSearchTask;
    }
    
    public async Task<IRemoteModItemInfo> GetItemInfo(HttpClient client, IBarcodedItemInfo itemInfo)
    {
        var barcode = itemInfo.Barcode;
        var sourceUrl = GetSourceUrl(barcode);
        var response = await client.GetAsync(sourceUrl);
         
        if (!response.IsSuccessStatusCode)
        {
            throw new Exception($"Failed to get item info for barcode {barcode}. Status code: {response.StatusCode}");
        }
        
        var sourceResponse = await response.Content.ReadFromJsonAsync<BnsSourceResponseV1>();
        if (sourceResponse == null)
        {
            throw new Exception($"Failed to deserialize source response for barcode {barcode}.");
        }

        return new RemoteModV1
        {
            FileId = sourceResponse.FileId,
            ModId = sourceResponse.ModId
        };
    }
}
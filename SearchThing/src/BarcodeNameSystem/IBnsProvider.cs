using SearchThing.Search.Data;

namespace SearchThing.BarcodeNameSystem;

/// <summary>
/// Represents a provider for the Barcode Name System (BNS) that can search for items and retrieve item information based on barcodes.
/// <remarks>Do NOT interact with the Unity engine or any Unity objects in this interface, this will result in a crash.</remarks>
/// </summary>
public interface IBnsProvider
{
    Task<IReadOnlyList<IBarcodedItemInfo>> Search(HttpClient client, string query);
    Task<IRemoteModItemInfo> GetItemInfo(HttpClient client, IBarcodedItemInfo item);
}
using System.Diagnostics.CodeAnalysis;
using Il2CppSLZ.Marrow.Forklift.Model;
using Il2CppSLZ.Marrow.Warehouse;
using LiteDB;
using SearchThing.Downloading;
using SearchThing.Extensions.Sort;
using SearchThing.Search.Database.Entity;
using SearchThing.Search.Search;
using SearchThing.Search.Sorting;

// We can't trust the nullability of LiteDB's FindOne method, so we disable the warning for this file.
// ReSharper disable ConditionIsAlwaysTrueOrFalseAccordingToNullableAPIContract

namespace SearchThing.Search.Database;

public static class CrateDatabaseManager
{
    private static LiteDatabase _db = null!;
    private static ILiteCollection<KnownCrate> _knownCrates = null!;

    public static void Initialize(string path)
    {
        _db = new LiteDatabase(path);
        _knownCrates = _db.GetCollection<KnownCrate>("known_crates");

        _knownCrates.EnsureIndex(x => x.Id, true);
        _knownCrates.EnsureIndex(x => x.Barcode, true);
    }

    public static void Dispose()
    {
        _db.Dispose();
    }

    // Crate accessors

    private static ModFile? GetModId(Crate crate)
    {
        // Try to get the manifest for the crate's pallet
        if (!AssetWarehouse.Instance.palletManifests.TryGetValue(crate._pallet._barcode, out var manifest))
            return null;

        var listing = manifest.ModListing;
        if (listing == null)
            return null;

        foreach (var target in listing.Targets)
        {
            var modIOTarget = target.Value.TryCast<ModIOModTarget>();

            if (modIOTarget != null)
            {
                return new ModFile(modIOTarget.ModId, modIOTarget.ModfileId);
            }
        }

        return null;
    }

    public static void CreateKnownCrate(Guid guid, Crate crate)
    {
        var barcode = crate._barcode._id;
        var knownCrate = _knownCrates.FindOne(kc => kc.Barcode == barcode);
        
        if (knownCrate is not null)
            return;
        
        var maybeModFile = GetModId(crate);
        if (maybeModFile == null)
            return;
        
        knownCrate = new KnownCrate
        {
            Id = guid,
            Name = crate.name,
            Barcode = barcode,
            ModFile = maybeModFile
        };
        _knownCrates.Insert(knownCrate);
    }
    
    public static bool TryGetKnownCrate(string barcode, [MaybeNullWhen(false)] out KnownCrate knownCrate)
    {
        knownCrate = _knownCrates.FindOne(kc => kc.Barcode == barcode);
        return knownCrate != null;
    }

    public static string? GetBarcode(Guid crateId)
    {
        var knownCrate = _knownCrates.FindOne(kc => kc.Id == crateId);
        return knownCrate?.Barcode;
    }
    
    public static void Search(string query, ISearchOrder order, Action<ISearchResults<KnownCrateInfo>> callback)
    {
        // TODO - Implement a more efficient search mechanism, possibly using LiteDB's query capabilities instead of in-memory filtering.
        // TODO - FUCK THIS OFF TO ANOTHER THREAD FOR THE LOVE OF GOD
        var results = _knownCrates.Find(kc => kc.Name.Contains(query, StringComparison.OrdinalIgnoreCase))
            .Select(kc => new KnownCrateInfo(kc))
            .ToList();

        // Sort the results based on the provided order
        results = order switch
        {
            AlphabeticalSearchOrder => results.OrderBy(r => r.Name).ToList(),
            DateNewAddedSearchOrder => results.OrderByDescending(r => r.Id).ToList(),
            DateOldAddedSearchOrder => results.OrderBy(r => r.Id).ToList(),
            _ => results
        };

        callback(new SearchResults<KnownCrateInfo>(results));
    }
}
using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using BoneLib;
using Il2CppSLZ.Marrow.Forklift.Model;
using Il2CppSLZ.Marrow.Warehouse;
using LiteDB;
using MelonLoader;
using SearchThing.Downloading;
using SearchThing.Extensions.Sort;
using SearchThing.Search.Database.Entity;
using SearchThing.Search.Search;
using SearchThing.Search.Sorting;
using SearchThing.Util;

// We can't trust the nullability of LiteDB's FindOne method, so we disable the warning for this file.
// ReSharper disable ConditionIsAlwaysTrueOrFalseAccordingToNullableAPIContract

namespace SearchThing.Search.Database;

public static class CrateDatabaseManager
{
    private static LiteDatabase _db = null!;
    private static bool _engineDead;

    private static ILiteCollection<KnownCrate> _knownCrates = null!;
    
    private static readonly ConcurrentQueue<Action> _transactionQueue = new();
    
    public static void Initialize(string path)
    {
        if (_db != null)
        {
            MelonLogger.Warning("CrateDatabaseManager is already initialized. Ignoring duplicate initialization.");
            return;
        }

        if (File.Exists(path))
        {
            // Create a backup of the existing database before opening it, in case it is corrupted and needs to be rebuilt.
            var backupPath = path + ".bak";
            try
            {
                File.Copy(path, backupPath, true);
                MelonLogger.Msg($"Created backup of existing database at {backupPath}");
            }
            catch (Exception e)
            {
                MelonLogger.Warning($"Failed to create backup of existing database: {e}");
            }
        }
        
        _db = new LiteDatabase(path);
        _knownCrates = _db.GetCollection<KnownCrate>("known_crates");
        try
        {
            // cheap validation read - surfaces corruption NOW, not mid-game
            _ = _knownCrates.Count();
        }
        catch (LiteException e) when (e.ErrorCode >= 900 || e.InnerException is IOException)
        {
            MelonLogger.Warning("DB file is damaged, rebuilding...");
            _db.Dispose();
            File.Copy(path, path + ".corrupt", overwrite: true);
            _db = new LiteDatabase(path);
            _db.Rebuild();
            _knownCrates = _db.GetCollection<KnownCrate>("known_crates");
        }

        _knownCrates.EnsureIndex(x => x.Barcode, true);
    }

    public static void Dispose()
    {
        if (_db == null) return;
        while (_transactionQueue.TryDequeue(out var action))
        {
            try { _db.BeginTrans(); action(); _db.Commit(); }
            catch { TryRollback(); }
        }
        _db.Dispose();
        _db = null!;
    }

    // Transaction runtime
    // Primarily needed to ensure transactions don't overflow the LiteDB transaction stack, which can happen if we try to insert a lot of known crates at once.
    // And to ensure they run in mono
    
    private static void Transaction(Action action)
    {
        _transactionQueue.Enqueue(action);   
    }
    
    private static void RunTransactionQueue()
    {
        if (_engineDead || _transactionQueue.IsEmpty)
            return;

        const int maxPerFrame = 10;
        var budget = maxPerFrame;

        while (budget-- > 0 && _transactionQueue.TryDequeue(out var action))
        {
            _db.BeginTrans();
            try
            {
                action();
                _db.Commit();
            }
            catch (Exception e)
            {
                MelonLogger.Error($"Error running transaction: {e}");
                TryRollback();
                if (e is IOException or LiteException { ErrorCode: >= 900 })
                {
                    _engineDead = true;
                    MelonLogger.Error("DB engine has shut down; it will not recover this session. " +
                                      "Back up the .db and -log.db, then rebuild (see below).");
                    return;
                }
            }
        }

        if (_transactionQueue.IsEmpty)
        {
            try { _db.Checkpoint(); }
            catch (Exception e) { MelonLogger.Error($"Checkpoint failed: {e}"); }
        }
    }
    
    private static void TryRollback()
    {
        try { _db.Rollback(); }
        catch (Exception e) { MelonLogger.Error($"Rollback failed: {e}"); }
    }
    
    public static void Update()
    {
        RunTransactionQueue();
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
        Transaction(() =>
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
        });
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
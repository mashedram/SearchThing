using Il2CppSLZ.Marrow.Forklift;
using Il2CppSLZ.Marrow.Warehouse;
using LabFusion.Downloading.ModIO;
using SearchThing.Downloading;
using SearchThing.Extensions;
using SearchThing.Extensions.Panel.Abstract;
using SearchThing.Extensions.Panel.Data;
using SearchThing.Extensions.Panel.Data.Extensions;
using SearchThing.Search.Data;
using SearchThing.Search.Database;
using SearchThing.Search.Database.Entity;
using SearchThing.Search.Interaction;
using SearchThing.Search.Search;
using SearchThing.Search.Sorting;
using SearchThing.Util;

namespace SearchThing.Downloading;

public class KnownCrateInfo : IRequiredItemInfo, ISearchEntry, ISelectableCrate
{
    private readonly KnownCrate _crate;
    
    public KnownCrateInfo(KnownCrate crate)
    {
        _crate = crate;
    }

    public Guid Id => _crate.Id;
    public string Name => _crate.Name;
    public bool Redacted => false;
    // TODO : Needs a migration on the db
    public DateTime DateAdded => new DateTime();
    public IEnumerable<IFuzzySearchable> SearchFields => new IFuzzySearchable[]
    {
        new SearchTag(Name),
    };
    public int Salt { get; } = Random.Shared.Next();
    
    public bool OnSelected(SpawnablePanelExtension extension, int idx)
    {
        var modIoFile = new ModIOFile((int)_crate.ModFile.ModId,(int)_crate.ModFile.FileId);
        ModIODownloader.EnqueueDownload(new ModTransaction()
        {
            ModFile = modIoFile,
            Temporary = false
        });
        
        return true;
    }
}

public class RemoteCratePage : BasicSearchPanel<KnownCrateInfo>
{
    public override string Name => "Remote Crates";
    public override string Description => "Search for crates that are available to download from the remote database.";

    public override ItemRenderInfo GetRenderDataForCrate(KnownCrateInfo crate)
    {
        return new ItemRenderInfo(crate, new IconExtension(crate));
    }
    
    protected override void Search(string query, ISearchOrder order, Action<ISearchResults<KnownCrateInfo>> callback)
    {
        CrateDatabaseManager.Search(query, order, callback);
    }
}
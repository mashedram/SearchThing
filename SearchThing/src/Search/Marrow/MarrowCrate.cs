using Il2CppSLZ.Marrow.Warehouse;
using SearchThing.Extensions;
using SearchThing.Patches;
using SearchThing.Search.CrateData;
using SearchThing.Search.Data;
using SearchThing.Search.Database;
using SearchThing.Search.Interaction;
using SearchThing.Search.Search;
using SearchThing.Util;

namespace SearchThing.Search.Marrow;

public class MarrowCrate :
    ISearchableItemInfo,
    ICrateTypeItemInfo,
    IDescriptiveItemInfo,
    ITaggedItemInfo,
    ICreatorItemInfo,
    ISelectableCrate,
    IConfirmableCrate,
    IBarcodedItemInfo,
    IEquatable<MarrowCrate>
{
    private readonly SearchTag _name;
    private readonly SearchTag _palletName;
    private readonly SearchTag _author;
    private readonly SearchTag[] _tags;

    public Guid Id { get; }
    public string Name => _name.Original;
    public string PalletName => _palletName.Original;
    public string Author => _author.Original;
    public IEnumerable<string> Tags => _tags.Select(t => t.Original);

    public string Description { get; }
    public bool Redacted { get; }
    public int Salt { get; } // Used for tie-breaking to ensure consistent ordering
    public CrateType CrateType { get; }
    public CrateSubType CrateSubType { get; }
    public DateTime DateAdded { get; }
    public MarrowBarcode Barcode { get; }

    public MarrowCrate(Crate spawnableCrate)
    {
        if (spawnableCrate == null)
            throw new ArgumentNullException(nameof(spawnableCrate));

        Id = Guid.NewGuid();
        _name = new SearchTag(spawnableCrate.name);
        Description = spawnableCrate._description;
        _palletName = new SearchTag(spawnableCrate._pallet.name);
        _author = new SearchTag(spawnableCrate._pallet._author);
        _tags = spawnableCrate._tags.ToArray().Select(t => new SearchTag(t)).ToArray();

        Redacted = spawnableCrate._redacted;

        Salt = spawnableCrate.name.GetSalt();
        
        CrateDatabaseManager.CreateKnownCrate(Id, spawnableCrate);

        if (!spawnableCrate._pallet.IsInMarrowGame() &&
            AssetWarehouse.Instance.TryGetPalletManifest(spawnableCrate._pallet._barcode, out var palletManifest))
        {
            DateAdded = long.TryParse(palletManifest.UpdatedDate, out var unixTimestampMs)
                ? DateTime.UnixEpoch.AddMilliseconds(unixTimestampMs)
                : DateTime.MinValue;
        }
        else
        {
            DateAdded = DateTime.MinValue; // Fallback to now if we can't find the pallet, shouldn't really happen
        }

        CrateType = spawnableCrate.GetCrateType();
        CrateSubType = spawnableCrate.GetCrateSubType(CrateType);

        Barcode = spawnableCrate.Barcode;
    }

    public MarrowCrate(Barcode barcode) : this(AssetWarehouse.Instance.TryGetCrate(barcode, out var crate)
        ? crate
        : throw new ArgumentException($"Crate with barcode {barcode} not found in warehouse", nameof(barcode)))
    {

    }
    public bool Equals(MarrowCrate? other)
    {
        if (other is null) return false;
        if (ReferenceEquals(this, other)) return true;
        return Barcode.Equals(other.Barcode);
    }

    public override bool Equals(object? obj)
    {
        if (obj is null) return false;
        if (ReferenceEquals(this, obj)) return true;
        if (obj.GetType() != GetType()) return false;
        return Equals((MarrowCrate)obj);
    }

    public override int GetHashCode()
    {
        return Barcode.GetHashCode();
    }

    public IEnumerable<IFuzzySearchable> SearchFields => new IFuzzySearchable[]
    {
        _name,
        _palletName,
        _author,
        new SearchTagGroup(_tags)
    };

    // Menu interaction

    public bool OnSelected(SpawnablePanelExtension extension, int idx)
    {
        if (!this.TryGetCrate(out var crate))
            return true;

        // On first select, assign it to the spawngun but don't do anything special yet.
        var spawnableCrate = crate.TryCast<SpawnableCrate>();
        if (spawnableCrate != null)
        {
            SpawnGunPatches.SelectCrate(spawnableCrate);
        }

        return true;
    }

    public void OnConfirmed(SpawnablePanelExtension extension, int idx)
    {
        if (!this.TryGetCrate(out var crate))
            return;

        // Figure out the pressed buttons world position
        var buttons = extension.PanelView.itemButtons;
        if (buttons == null || idx < 0 || idx >= buttons.Length)
            return;
        var position = buttons[idx]!.transform.position;
        
        SpawnUtils.Spawn(crate, position);
    }
}
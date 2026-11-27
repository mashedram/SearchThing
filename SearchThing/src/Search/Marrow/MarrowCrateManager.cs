using Il2CppSLZ.Marrow.Warehouse;
using SearchThing.Search.Containers;
using SearchThing.Util;

namespace SearchThing.Search.Marrow;

public static class MarrowCrateManager
{
    private static readonly SearchableCrateLookup<MarrowCrate> SearchableCrateCrates = new();

    public static ISearchableCrateList<MarrowCrate> GetCrates()
    {
        return SearchableCrateCrates;
    }

    public static void AddPallet(Pallet pallet)
    {
        SearchableCrateCrates.AddCrates(
            pallet._crates._items
                .Where(c => c != null)
                .Select(crate => new MarrowCrate(crate))
        );
    }
    
    public static MarrowCrate? GetCrate(MarrowBarcode barcode)
    {
        return SearchableCrateCrates.GetCrateByBarcode(barcode);
    }
}
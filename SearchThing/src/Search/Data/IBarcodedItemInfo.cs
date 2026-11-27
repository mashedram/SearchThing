using Il2CppSLZ.Marrow.Warehouse;
using SearchThing.Util;

namespace SearchThing.Search.Data;

public interface IBarcodedItemInfo : IRequiredItemInfo
{
    MarrowBarcode Barcode { get; }
}
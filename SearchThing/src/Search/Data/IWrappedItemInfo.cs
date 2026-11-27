using Il2CppSLZ.Marrow.Warehouse;

namespace SearchThing.Search.Data;

public interface IWrappedItemInfo : IRequiredItemInfo
{
    IRequiredItemInfo Parent { get; }
}
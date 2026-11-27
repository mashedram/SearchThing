using SearchThing.Extensions.Sort;
using SearchThing.Search.Data;
using SearchThing.Search.Sorting;

namespace SearchThing.Fusion;

public class IsBlockedFilter : ISelectableSearchOrder
{
    public string Name => "Blocked First";

    public int Order(ISearchOrderable orderable)
    {
        if (orderable.Source is not IBarcodedItemInfo barcodeHolder)
            return 0;

        var isBlocked = FusionBlacklistHelper.IsBlacklisted(barcodeHolder.Barcode);

        if (isBlocked)
        {
            return 10000 + orderable.Score;
        }

        return orderable.Score;
    }
}
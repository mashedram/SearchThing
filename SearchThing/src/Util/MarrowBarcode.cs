using Il2CppSLZ.Marrow.Warehouse;

namespace SearchThing.Util;

public sealed class MarrowBarcode : IEquatable<MarrowBarcode>
{
    private readonly string _barcode;
    private readonly int _hashCode;
    
    public MarrowBarcode(string barcode)
    {
        _barcode = barcode;
        _hashCode = barcode.GetHashCode();
    }

    // Allow cast to string
    public static implicit operator string(MarrowBarcode barcode)
    {
        return barcode._barcode;
    }
    
    public static implicit operator Barcode(MarrowBarcode barcode)
    {
        return new Barcode(barcode._barcode);
    }
    
    // Cast to
    public static implicit operator MarrowBarcode(string barcode)
    {
        return new MarrowBarcode(barcode);
    }
    
    public static implicit operator MarrowBarcode(Barcode barcode)
    {
        return new MarrowBarcode(barcode._id);
    }
    
    // Equal checks
    public bool Equals(MarrowBarcode? other)
    {
        if (other is null) return false;
        return _hashCode == other._hashCode;
    }
    
    public override bool Equals(object? obj)
    {
        return ReferenceEquals(this, obj) || obj is MarrowBarcode other && Equals(other);
    }
    
    public override int GetHashCode()
    {
        return _hashCode;
    }
}
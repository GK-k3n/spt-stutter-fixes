using System;

namespace GKken.LessModMemoryStutter;

/// <summary>Clears the garbage of the mods in small portions instead of rarely and all at once. No Unity types, so it can be tested outside the game.</summary>
public sealed class PortionCollector
{
    private long _baseline;
    private int _count = -1;
    public long Collections { get; private set; }

    /// <summary>Call once per frame. true = a collection was run.</summary>
    public bool Frame(long portion)
    {
        long allocated = GC.GetTotalAllocatedBytes(false);
        int count = GC.CollectionCount(0);
        if (count != _count) { _count = count; _baseline = allocated; return false; } // the runtime collected on its own: start counting again
        if (allocated - _baseline < portion) return false;
        GC.Collect(0, GCCollectionMode.Forced, true, false);
        _count = GC.CollectionCount(0);
        _baseline = GC.GetTotalAllocatedBytes(false);
        Collections++;
        return true;
    }

    /// <summary>Prevents an immediate collection when switched on.</summary>
    public void Reset() => _count = -1;
}

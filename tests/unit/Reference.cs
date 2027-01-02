using System.Collections.Generic;

// The hash formula WS.Hash has to agree with, written a second time: the one the integration mod uses for PbM_Hash.
// For the tests only.
static class Reference
{
    public static string Format<T>(string gridSize, int total, Dictionary<T, int> counts)
    {
        var sorted = new List<KeyValuePair<string, int>>(counts.Count);
        foreach (var kv in counts)
            sorted.Add(new KeyValuePair<string, int>(kv.Key.ToString(), kv.Value));
        sorted.Sort((a, b) => string.CompareOrdinal(a.Key, b.Key));
        uint hash = 2166136261;
        AddHash(ref hash, gridSize);
        AddHash(ref hash, "|");
        AddHash(ref hash, total.ToString());
        foreach (var kv in sorted)
        {
            AddHash(ref hash, "|");
            AddHash(ref hash, kv.Key);
            AddHash(ref hash, "=");
            AddHash(ref hash, kv.Value.ToString());
        }
        return hash.ToString("x8");
    }

    static void AddHash(ref uint hash, string value)
    {
        foreach (char c in value)
        {
            hash ^= c;
            hash *= 16777619;
        }
    }
}

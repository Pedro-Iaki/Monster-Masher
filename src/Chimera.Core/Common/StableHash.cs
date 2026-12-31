namespace Chimera.Core.Common;

/// <summary>Process-independent string hash (string.GetHashCode is randomised per process).</summary>
public static class StableHash
{
    public static long Of(string s)
    {
        unchecked
        {
            var h = (long)0xcbf29ce484222325;
            foreach (var c in s)
            {
                h ^= c;
                h *= 0x100000001b3;
            }
            return h;
        }
    }
}

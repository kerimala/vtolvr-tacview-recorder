using System.Globalization;
using System.Runtime.InteropServices;

namespace VTOLVRTacviewSPRecorder.Core;

/// <summary>
/// Incremental 64-bit FNV-1a hash over 32-bit words, used to fingerprint mesh
/// terrain geometry (local vertex positions and triangle indexes) while it is
/// already being read for the snapshot. It detects geometry changes for cache
/// invalidation; it is not a security hash. Local mesh coordinates do not
/// depend on the floating origin, so the result is stable across spawns.
/// </summary>
public sealed class TacviewGeometryHash
{
    private const ulong OffsetBasis = 14695981039346656037UL;
    private const ulong Prime = 1099511628211UL;

    private ulong _state = OffsetBasis;

    public ulong Value => _state;

    public void Add(int value)
    {
        unchecked
        {
            uint word = (uint)value;
            for (int shift = 0; shift < 32; shift += 8)
            {
                _state ^= (word >> shift) & 0xffU;
                _state *= Prime;
            }
        }
    }

    /// <summary>Hashes the exact IEEE-754 bit pattern of the value.</summary>
    public void Add(float value)
    {
        Add(new FloatBits { Float = value }.Int);
    }

    public string ToHex()
    {
        return _state.ToString("x16", CultureInfo.InvariantCulture);
    }

    // net472 has no BitConverter.SingleToInt32Bits; an explicit-layout union
    // reinterprets the bits without allocating.
    [StructLayout(LayoutKind.Explicit)]
    private struct FloatBits
    {
        [FieldOffset(0)]
        public float Float;

        [FieldOffset(0)]
        public int Int;
    }
}

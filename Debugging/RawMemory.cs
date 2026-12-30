using System;
using System.Collections.Generic;
using System.Text;
using ExileCore2.Shared.Interfaces;

namespace Prophecy.Debugging;

/// <summary>Prints game memory as hex, to find fields the HUD doesn't expose or reads from the wrong offset.</summary>
public static class RawMemory
{
    private const int MaxTarget = 0x200;

    public static string Hex(IMemory memory, long address, int size)
    {
        var bytes = memory.ReadBytes(address, size);
        var sb = new StringBuilder();
        for (var i = 0; i < (bytes?.Length ?? 0); i++)
        {
            if (i % 16 == 0)
                sb.AppendLine().Append("    ").Append(i.ToString("X3")).Append(':');
            sb.Append(' ').Append(bytes[i].ToString("X2"));
        }

        return sb.ToString();
    }

    /// <summary>The block, then what each vector (first, last, end) in it holds.</summary>
    public static string WithVectors(IMemory memory, long address, int size) =>
        WithTargets(memory, address, size, 3, v =>
            v[1] > v[0] && v[2] >= v[1] && v[1] - v[0] <= MaxTarget && IsPointer(v[0]) ? (v[0], (int)(v[1] - v[0])) : default);

    private static string WithTargets(IMemory memory, long address, int size, int width,
        Func<long[], (long Address, int Size)> target)
    {
        var sb = new StringBuilder(Hex(memory, address, size));
        var bytes = memory.ReadBytes(address, size) ?? Array.Empty<byte>();
        var seen = new HashSet<long>();
        for (var i = 0; i + width * 8 <= bytes.Length; i += 8)
        {
            var values = new long[width];
            for (var j = 0; j < width; j++)
                values[j] = BitConverter.ToInt64(bytes, i + j * 8);
            var (to, length) = target(values);
            if (length > 0 && seen.Add(to))
                sb.AppendLine().Append("    at ").Append(i.ToString("X3")).Append(" -> ").Append(to.ToString("X"))
                    .Append(Hex(memory, to, length));
        }

        return sb.ToString();
    }

    private static bool IsPointer(long value) => value is > 0x10000 and < 0x7FFFFFFFFFFF;
}

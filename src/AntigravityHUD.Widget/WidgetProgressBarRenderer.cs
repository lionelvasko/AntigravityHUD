using System.Collections.Concurrent;
using System.IO;
using System.IO.Compression;

namespace AntigravityHUD.WidgetProvider;

/// <summary>
/// Pure .NET 8 BCL PNG data-URI renderer (zero System.Drawing dependency) for
/// crisp anti-aliased progress bars, status dots, and guaranteed card-padding spacers
/// inside Windows 11 Widgets Board Adaptive Cards.
/// </summary>
internal static class WidgetProgressBarRenderer
{
    private static readonly ConcurrentDictionary<string, string> BarCache = new(StringComparer.Ordinal);
    private static readonly ConcurrentDictionary<string, string> RingCache = new(StringComparer.Ordinal);
    private static readonly ConcurrentDictionary<string, string> DotCache = new(StringComparer.Ordinal);
    private static readonly ConcurrentDictionary<int, string> SpacerCache = new();
    private static readonly uint[] CrcTable = BuildCrcTable();

    public static string GetProgressBarDataUri(int? percent)
    {
        string key = percent.HasValue ? Math.Clamp(percent.Value, 0, 100).ToString() : "null";
        return BarCache.GetOrAdd(key, _ => BuildProgressBarPngUri(percent));
    }

    public static string GetRadialGaugeDataUri(int? percent, string providerPreset = "accent")
    {
        int? clamped = percent.HasValue ? Math.Clamp(percent.Value, 0, 100) : null;
        string normPreset = string.IsNullOrWhiteSpace(providerPreset) ? "accent" : providerPreset.ToLowerInvariant();
        string key = $"{(clamped.HasValue ? clamped.Value.ToString() : "null")}|{normPreset}";
        return RingCache.GetOrAdd(key, _ => BuildRadialGaugePngUri(clamped, normPreset));
    }

    public static string GetDotDataUri(string preset)
    {
        return DotCache.GetOrAdd(preset, BuildDotPngUri);
    }

    public static string GetTransparentSpacerDataUri(int heightPx)
    {
        int h = Math.Clamp(heightPx, 1, 64);
        return SpacerCache.GetOrAdd(h, height =>
        {
            var pixels = new byte[1 * height * 4];
            return ToDataUri(EncodePngRgba(1, height, pixels));
        });
    }

    private static string BuildProgressBarPngUri(int? percent)
    {
        const int width = 240;
        const int height = 12;
        var pixels = new byte[width * height * 4];

        // Track color: translucent slate-gray (clean on both Dark & Light Win11 Widgets Board)
        const byte tr = 148, tg = 163, tb = 184, ta = 76;

        // Fill gradient endpoints
        byte r0, g0, b0, r1, g1, b1;
        double fillRatio;
        if (!percent.HasValue)
        {
            r0 = 0x60; g0 = 0xA5; b0 = 0xFA;
            r1 = 0x3B; g1 = 0x82; b1 = 0xF6;
            fillRatio = 0.0;
        }
        else if (percent.Value >= 50)
        {
            r0 = 0x34; g0 = 0xD3; b0 = 0x99; // Emerald-400
            r1 = 0x16; g1 = 0xA3; b1 = 0x4A; // Green-600
            fillRatio = Math.Clamp(percent.Value / 100.0, 0.0, 1.0);
        }
        else if (percent.Value >= 20)
        {
            r0 = 0xFB; g0 = 0xBF; b0 = 0x24; // Amber-400
            r1 = 0xD9; g1 = 0x77; b1 = 0x06; // Amber-600
            fillRatio = Math.Clamp(percent.Value / 100.0, 0.0, 1.0);
        }
        else
        {
            r0 = 0xF8; g0 = 0x71; b0 = 0x71; // Red-400
            r1 = 0xDC; g1 = 0x26; b1 = 0x26; // Red-600
            fillRatio = Math.Clamp(percent.Value / 100.0, 0.0, 1.0);
        }

        double fillWidth = 0.0;
        if (percent.HasValue && percent.Value > 0)
        {
            fillWidth = Math.Max(height, width * fillRatio);
        }

        const double radius = height / 2.0;

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                double trackCov = 0.0;
                double fillCov = 0.0;

                // 4x4 supersampling for smooth rounded pill ends
                for (int sy = 0; sy < 4; sy++)
                {
                    double py = y + (sy + 0.5) / 4.0;
                    for (int sx = 0; sx < 4; sx++)
                    {
                        double px = x + (sx + 0.5) / 4.0;
                        if (InsideRoundedRect(px, py, 0, 0, width, height, radius))
                        {
                            trackCov += 1.0;
                            if (fillWidth > 0.0 && InsideRoundedRect(px, py, 0, 0, fillWidth, height, radius))
                                fillCov += 1.0;
                        }
                    }
                }

                trackCov /= 16.0;
                fillCov /= 16.0;

                // Straight-alpha composite: fill over track
                double aT = (ta / 255.0) * trackCov;
                double aF = fillCov;

                double outA = aF + aT * (1.0 - aF);
                double outR = 0, outG = 0, outB = 0;
                if (outA > 0.0001)
                {
                    double t = fillWidth > 1.0 ? Math.Clamp(x / fillWidth, 0.0, 1.0) : 0.0;
                    double fr = r0 + (r1 - r0) * t;
                    double fg = g0 + (g1 - g0) * t;
                    double fb = b0 + (b1 - b0) * t;

                    outR = (fr * aF + tr * aT * (1.0 - aF)) / outA;
                    outG = (fg * aF + tg * aT * (1.0 - aF)) / outA;
                    outB = (fb * aF + tb * aT * (1.0 - aF)) / outA;
                }

                int idx = (y * width + x) * 4;
                pixels[idx + 0] = (byte)Math.Clamp(Math.Round(outR), 0, 255);
                pixels[idx + 1] = (byte)Math.Clamp(Math.Round(outG), 0, 255);
                pixels[idx + 2] = (byte)Math.Clamp(Math.Round(outB), 0, 255);
                pixels[idx + 3] = (byte)Math.Clamp(Math.Round(outA * 255.0), 0, 255);
            }
        }

        return ToDataUri(EncodePngRgba(width, height, pixels));
    }

    private static string BuildRadialGaugePngUri(int? percent, string providerPreset)
    {
        const int size = 96;
        const double center = 48.0;
        const double outerR = 42.0;
        const double innerR = 29.0;
        const double midR = 35.5;
        const double capR = 6.5;
        const double dotR = 11.5;
        const double capR2 = capR * capR;
        const double dotR2 = dotR * dotR;
        const double twoPi = Math.PI * 2.0;

        // Track ring: translucent neutral slate-gray (sharp on both Dark & Light Win11 Widgets Board)
        const double trR = 148.0, trG = 163.0, trB = 184.0, trA = 82.0 / 255.0;

        byte r0, g0, b0, r1, g1, b1;
        double fillRatio;
        if (!percent.HasValue)
        {
            r0 = 0x60; g0 = 0xA5; b0 = 0xFA;
            r1 = 0x3B; g1 = 0x82; b1 = 0xF6;
            fillRatio = 0.0;
        }
        else if (percent.Value >= 50)
        {
            r0 = 0x34; g0 = 0xD3; b0 = 0x99; // Emerald-400
            r1 = 0x16; g1 = 0xA3; b1 = 0x4A; // Green-600
            fillRatio = Math.Clamp(percent.Value / 100.0, 0.0, 1.0);
        }
        else if (percent.Value >= 20)
        {
            r0 = 0xFB; g0 = 0xBF; b0 = 0x24; // Amber-400
            r1 = 0xD9; g1 = 0x77; b1 = 0x06; // Amber-600
            fillRatio = Math.Clamp(percent.Value / 100.0, 0.0, 1.0);
        }
        else
        {
            r0 = 0xF8; g0 = 0x71; b0 = 0x71; // Red-400
            r1 = 0xDC; g1 = 0x26; b1 = 0x26; // Red-600
            fillRatio = Math.Clamp(percent.Value / 100.0, 0.0, 1.0);
        }

        bool hasArc = percent.HasValue && percent.Value > 0;
        bool isFull = percent.HasValue && percent.Value >= 100;
        double sweepRad = 0.0;
        if (hasArc)
        {
            sweepRad = isFull ? twoPi : Math.Max(0.04, fillRatio) * twoPi;
        }

        const double startAng = -Math.PI / 2.0;
        double endAng = startAng + sweepRad;
        double sx = center + midR * Math.Cos(startAng);
        double sy = center + midR * Math.Sin(startAng);
        double ex = center + midR * Math.Cos(endAng);
        double ey = center + midR * Math.Sin(endAng);

        (byte dR, byte dG, byte dB) = providerPreset switch
        {
            "gemini" => ((byte)0x38, (byte)0xBD, (byte)0xF8),
            "claude" => ((byte)0xF9, (byte)0x73, (byte)0x16),
            _ => ((byte)0x60, (byte)0xA5, (byte)0xFA)
        };

        var pixels = new byte[size * size * 4];
        const double invSamples = 1.0 / 16.0;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                double accR = 0.0, accG = 0.0, accB = 0.0, accA = 0.0;

                // 4x4 supersampling for razor-sharp anti-aliasing on HiDPI Widgets Board
                for (int syIdx = 0; syIdx < 4; syIdx++)
                {
                    double py = y + (syIdx + 0.5) / 4.0;
                    double dy = py - center;
                    for (int sxIdx = 0; sxIdx < 4; sxIdx++)
                    {
                        double px = x + (sxIdx + 0.5) / 4.0;
                        double dx = px - center;
                        double dist = Math.Sqrt(dx * dx + dy * dy);

                        double sr = 0.0, sg = 0.0, sb = 0.0, sa = 0.0;

                        if (dist >= innerR && dist <= outerR)
                        {
                            CompositeOver(ref sr, ref sg, ref sb, ref sa, trR, trG, trB, trA);
                        }

                        if (hasArc)
                        {
                            bool inArc = false;
                            double arcT = 0.0;

                            if (dist >= innerR && dist <= outerR)
                            {
                                double ang = Math.Atan2(dy, dx) + Math.PI / 2.0;
                                if (ang < 0.0) ang += twoPi;
                                if (isFull || ang <= sweepRad)
                                {
                                    inArc = true;
                                    // Smooth seamless gradient for full 360-degree rings (no 12 o'clock seam)
                                    arcT = isFull
                                        ? 0.5 * (1.0 - Math.Cos(ang))
                                        : (sweepRad > 0.0 ? Math.Clamp(ang / sweepRad, 0.0, 1.0) : 0.0);
                                }
                            }

                            if (!inArc && !isFull)
                            {
                                double dsx = px - sx, dsy = py - sy;
                                if (dsx * dsx + dsy * dsy <= capR2)
                                {
                                    inArc = true;
                                    arcT = 0.0;
                                }
                                else
                                {
                                    double dex = px - ex, dey = py - ey;
                                    if (dex * dex + dey * dey <= capR2)
                                    {
                                        inArc = true;
                                        arcT = 1.0;
                                    }
                                }
                            }

                            if (inArc)
                            {
                                double ar = r0 + (r1 - r0) * arcT;
                                double ag = g0 + (g1 - g0) * arcT;
                                double ab = b0 + (b1 - b0) * arcT;
                                CompositeOver(ref sr, ref sg, ref sb, ref sa, ar, ag, ab, 1.0);
                            }
                        }

                        if (dx * dx + dy * dy <= dotR2)
                        {
                            CompositeOver(ref sr, ref sg, ref sb, ref sa, dR, dG, dB, 0.90);
                        }

                        accA += sa;
                        accR += sr * sa;
                        accG += sg * sa;
                        accB += sb * sa;
                    }
                }

                double outA = accA * invSamples;
                if (outA > 0.0001)
                {
                    int idx = (y * size + x) * 4;
                    pixels[idx + 0] = (byte)Math.Clamp(Math.Round((accR * invSamples) / outA), 0, 255);
                    pixels[idx + 1] = (byte)Math.Clamp(Math.Round((accG * invSamples) / outA), 0, 255);
                    pixels[idx + 2] = (byte)Math.Clamp(Math.Round((accB * invSamples) / outA), 0, 255);
                    pixels[idx + 3] = (byte)Math.Clamp(Math.Round(outA * 255.0), 0, 255);
                }
            }
        }

        return ToDataUri(EncodePngRgba(size, size, pixels));
    }

    private static void CompositeOver(
        ref double dstR, ref double dstG, ref double dstB, ref double dstA,
        double srcR, double srcG, double srcB, double srcA)
    {
        double outA = srcA + dstA * (1.0 - srcA);
        if (outA <= 0.000001)
        {
            dstR = dstG = dstB = dstA = 0.0;
            return;
        }
        dstR = (srcR * srcA + dstR * dstA * (1.0 - srcA)) / outA;
        dstG = (srcG * srcA + dstG * dstA * (1.0 - srcA)) / outA;
        dstB = (srcB * srcA + dstB * dstA * (1.0 - srcA)) / outA;
        dstA = outA;
    }

    private static string BuildDotPngUri(string preset)
    {
        (byte r, byte g, byte b) = preset.ToLowerInvariant() switch
        {
            "gemini" => ((byte)0x38, (byte)0xBD, (byte)0xF8),
            "claude" => ((byte)0xF9, (byte)0x73, (byte)0x16),
            "good" => ((byte)0x22, (byte)0xC5, (byte)0x5E),
            "warn" => ((byte)0xF5, (byte)0x9E, (byte)0x0B),
            "danger" => ((byte)0xEF, (byte)0x44, (byte)0x44),
            _ => ((byte)0x60, (byte)0xA5, (byte)0xFA)
        };

        const int size = 16;
        const double center = size / 2.0;
        const double radius = 6.5;
        var pixels = new byte[size * size * 4];

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                double cov = 0.0;
                for (int sy = 0; sy < 4; sy++)
                {
                    double dy = (y + (sy + 0.5) / 4.0) - center;
                    for (int sx = 0; sx < 4; sx++)
                    {
                        double dx = (x + (sx + 0.5) / 4.0) - center;
                        if (dx * dx + dy * dy <= radius * radius)
                            cov += 1.0;
                    }
                }
                cov /= 16.0;

                int idx = (y * size + x) * 4;
                pixels[idx + 0] = r;
                pixels[idx + 1] = g;
                pixels[idx + 2] = b;
                pixels[idx + 3] = (byte)Math.Clamp(Math.Round(cov * 255.0), 0, 255);
            }
        }

        return ToDataUri(EncodePngRgba(size, size, pixels));
    }

    private static bool InsideRoundedRect(double px, double py, double x, double y, double w, double h, double r)
    {
        if (px < x || py < y || px > x + w || py > y + h)
            return false;

        double rad = Math.Min(r, Math.Min(w, h) / 2.0);
        double cx = Math.Clamp(px, x + rad, x + w - rad);
        double cy = Math.Clamp(py, y + rad, y + h - rad);
        double dx = px - cx;
        double dy = py - cy;
        return dx * dx + dy * dy <= rad * rad;
    }

    private static string ToDataUri(byte[] pngBytes) =>
        "data:image/png;base64," + Convert.ToBase64String(pngBytes);

    private static byte[] EncodePngRgba(int width, int height, byte[] rgba)
    {
        using var ms = new MemoryStream();
        // PNG signature
        ms.Write(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A });

        // IHDR
        Span<byte> ihdr = stackalloc byte[13];
        WriteInt32BigEndian(ihdr[..4], width);
        WriteInt32BigEndian(ihdr[4..8], height);
        ihdr[8] = 8;  // bit depth
        ihdr[9] = 6;  // RGBA
        ihdr[10] = 0; // compression
        ihdr[11] = 0; // filter
        ihdr[12] = 0; // interlace
        WriteChunk(ms, "IHDR", ihdr);

        // Scanlines with filter byte 0 per row
        int stride = width * 4;
        var raw = new byte[height * (stride + 1)];
        for (int y = 0; y < height; y++)
        {
            int dstRow = y * (stride + 1);
            raw[dstRow] = 0;
            Buffer.BlockCopy(rgba, y * stride, raw, dstRow + 1, stride);
        }

        byte[] compressed;
        using (var compMs = new MemoryStream())
        {
            using (var zlib = new ZLibStream(compMs, CompressionLevel.Fastest, leaveOpen: true))
            {
                zlib.Write(raw, 0, raw.Length);
            }
            compressed = compMs.ToArray();
        }
        WriteChunk(ms, "IDAT", compressed);

        // IEND
        WriteChunk(ms, "IEND", ReadOnlySpan<byte>.Empty);
        return ms.ToArray();
    }

    private static void WriteChunk(Stream stream, string type, ReadOnlySpan<byte> data)
    {
        Span<byte> lenBytes = stackalloc byte[4];
        WriteInt32BigEndian(lenBytes, data.Length);
        stream.Write(lenBytes);

        Span<byte> typeBytes = stackalloc byte[4];
        for (int i = 0; i < 4; i++) typeBytes[i] = (byte)type[i];
        stream.Write(typeBytes);

        if (!data.IsEmpty)
            stream.Write(data);

        uint crc = ComputeCrc32(typeBytes, data);
        Span<byte> crcBytes = stackalloc byte[4];
        WriteInt32BigEndian(crcBytes, unchecked((int)crc));
        stream.Write(crcBytes);
    }

    private static void WriteInt32BigEndian(Span<byte> dst, int value)
    {
        dst[0] = (byte)((value >> 24) & 0xFF);
        dst[1] = (byte)((value >> 16) & 0xFF);
        dst[2] = (byte)((value >> 8) & 0xFF);
        dst[3] = (byte)(value & 0xFF);
    }

    private static uint[] BuildCrcTable()
    {
        var table = new uint[256];
        for (uint n = 0; n < 256; n++)
        {
            uint c = n;
            for (int k = 0; k < 8; k++)
            {
                c = (c & 1) != 0 ? 0xEDB88320u ^ (c >> 1) : c >> 1;
            }
            table[n] = c;
        }
        return table;
    }

    private static uint ComputeCrc32(ReadOnlySpan<byte> typeBytes, ReadOnlySpan<byte> data)
    {
        uint c = 0xFFFFFFFFu;
        foreach (byte b in typeBytes)
            c = CrcTable[(c ^ b) & 0xFF] ^ (c >> 8);
        foreach (byte b in data)
            c = CrcTable[(c ^ b) & 0xFF] ^ (c >> 8);
        return c ^ 0xFFFFFFFFu;
    }
}

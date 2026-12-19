using System;
using System.Collections.Generic;
using System.IO;

namespace Tide.Tests
{
    /// <summary>
    /// Reads which characters a TrueType/OpenType font file really contains, from its own 'cmap' table.
    /// Unity's Font.HasCharacter cannot be used for this: it also answers yes for characters that a system
    /// fallback font would draw.
    /// </summary>
    static class TrueTypeCmap
    {
        public static HashSet<int> Characters(string fontPath)
        {
            var b = File.ReadAllBytes(fontPath);
            int numTables = U16(b, 4);
            int cmap = -1;
            for (int t = 0; t < numTables; t++)
            {
                int rec = 12 + t * 16;
                if (b[rec] == 'c' && b[rec + 1] == 'm' && b[rec + 2] == 'a' && b[rec + 3] == 'p') { cmap = (int)U32(b, rec + 8); break; }
            }
            if (cmap < 0) throw new InvalidDataException("no cmap table in " + fontPath);

            // the best Unicode subtable: full repertoire (format 12) if there is one, else the BMP one (format 4)
            int best = -1, bestFormat = 0;
            int count = U16(b, cmap + 2);
            for (int e = 0; e < count; e++)
            {
                int rec = cmap + 4 + e * 8;
                int platform = U16(b, rec), encoding = U16(b, rec + 2);
                bool unicode = platform == 0 || (platform == 3 && (encoding == 1 || encoding == 10));
                if (!unicode) continue;
                int sub = cmap + (int)U32(b, rec + 4);
                int format = U16(b, sub);
                if ((format == 12 && bestFormat != 12) || (format == 4 && bestFormat == 0)) { best = sub; bestFormat = format; }
            }
            if (best < 0) throw new InvalidDataException("no Unicode cmap in " + fontPath);

            var chars = new HashSet<int>();
            if (bestFormat == 4)
            {
                int segX2 = U16(b, best + 6);
                int ends = best + 14, starts = ends + segX2 + 2, deltas = starts + segX2, ranges = deltas + segX2;
                for (int s = 0; s < segX2 / 2; s++)
                {
                    int end = U16(b, ends + s * 2), start = U16(b, starts + s * 2);
                    int delta = (short)U16(b, deltas + s * 2), rangeAt = ranges + s * 2, range = U16(b, rangeAt);
                    for (int c = start; c <= end && c != 0xFFFF; c++)
                    {
                        int glyph;
                        if (range == 0) glyph = (c + delta) & 0xFFFF;
                        else
                        {
                            glyph = U16(b, rangeAt + range + (c - start) * 2);
                            if (glyph != 0) glyph = (glyph + delta) & 0xFFFF;
                        }
                        if (glyph != 0) chars.Add(c);
                    }
                }
            }
            else
            {
                long groups = U32(b, best + 12);
                for (long g = 0; g < groups; g++)
                {
                    int rec = best + 16 + (int)g * 12;
                    long start = U32(b, rec), end = U32(b, rec + 4), glyph = U32(b, rec + 8);
                    for (long c = start; c <= end; c++, glyph++) if (glyph != 0) chars.Add((int)c);
                }
            }
            return chars;
        }

        static int U16(byte[] b, int at) => (b[at] << 8) | b[at + 1];
        static long U32(byte[] b, int at) => ((long)b[at] << 24) | ((long)b[at + 1] << 16) | ((long)b[at + 2] << 8) | b[at + 3];
    }
}

using System;
using System.Globalization;
using System.IO;

namespace FTRHelper
{
    public sealed class SpriteFontFile
    {
        public struct FontHeader
        {
            public uint Version; // expected 5
            public uint GlyphsCount;
            public uint SymbolCount;
            public uint Unk1; // might be textute id or base line
            public uint Unk2;
            public uint Unk3;
            public uint Unk4; // same as Unk1
        }

        public struct Glyph
        {
            public ushort X;         
            public ushort Y;
            public ushort Right;
            public ushort Bottom;       
            public ushort Reserved0;   // unused in game
            public short XOffset;     // stored separately as float
            public short XAdvance;    // stored separately as float
            public ushort Reserved1;   // unused in game

            public ushort Width => (ushort)(Right - X);
            public ushort Height => (ushort)(Bottom - Y);

        }

        public FontHeader Header { get; private set; }
        public ushort[] SymbolTable { get; private set; } // index = codepoint, value = glyphIndex
        public Glyph[] Glyphs { get; private set; }

        public static SpriteFontFile Read(string path)
        {
            using var br = new BinaryReader(File.OpenRead(path));

            var header = new FontHeader
            {
                Version = br.ReadUInt32(),
                GlyphsCount = br.ReadUInt32(),
                SymbolCount = br.ReadUInt32(),
                Unk1 = br.ReadUInt32(),
                Unk2 = br.ReadUInt32(),
                Unk3 = br.ReadUInt32(),
                Unk4 = br.ReadUInt32()
            };

            if (header.Version != 5)
                throw new InvalidDataException($"Unexpected font version: {header.Version}");

            var symbols = new ushort[header.SymbolCount];
            for (int i = 0; i < symbols.Length; i++)
                symbols[i] = br.ReadUInt16();

            var glyphs = new Glyph[header.GlyphsCount];
            for (int i = 0; i < glyphs.Length; i++)
            {
                Glyph g;
                g.X = br.ReadUInt16();
                g.Y = br.ReadUInt16();
                g.Right = br.ReadUInt16();
                g.Bottom = br.ReadUInt16();
                g.Reserved0 = br.ReadUInt16();
                g.XOffset = br.ReadInt16();
                g.XAdvance = br.ReadInt16();
                g.Reserved1 = br.ReadUInt16();
                glyphs[i] = g;
            }

            return new SpriteFontFile
            {
                Header = header,
                SymbolTable = symbols,
                Glyphs = glyphs
            };
        }

        public bool TryGetGlyph(char ch, out Glyph glyph)
        {
            ushort cp = ch;
            if (cp >= SymbolTable.Length)
            {
                glyph = default;
                return false;
            }

            ushort glyphIndex = SymbolTable[cp];

            if (glyphIndex >= Glyphs.Length)
            {
                glyph = default;
                return false;
            }

            glyph = Glyphs[glyphIndex];
            return true;
        }

        public static void BuildFromBmFont(string bmFontTxtPath, FontHeader origHeader, string outFontPath)
        {
            var chars = ParseBmFontTxt(bmFontTxtPath);
            if (chars.Count == 0)
            {
                throw new InvalidDataException("No char entries in BMFont.");
            }

            var byId = new Dictionary<int, BmFontChar>();
            foreach (var ch in chars)
            {
                if (ch.Id < 0 || ch.Id > 0xFFFF || (ch.Width == 0 && ch.Height == 0))
                {
                    continue;
                }
                byId[ch.Id] = ch;
            }

            var orderedGlyphChars = byId.Values.OrderBy(c => c.Id).ToList();
            int glyphCount = orderedGlyphChars.Count;

            int maxId = 0;
            if (byId.Keys.Count > 0)
            {
                maxId = byId.Keys.Max();
            }

            int symbolCount = maxId + 1;

            var symbols = new ushort[symbolCount];
            var glyphs = new Glyph[glyphCount];

            for (int i = 0; i < glyphCount; i++)
            {
                var ch = orderedGlyphChars[i];
                symbols[ch.Id] = (ushort)(i + 1);

                glyphs[i] = new Glyph
                {
                    X = (ushort)ch.X,
                    Y = (ushort)ch.Y,
                    Right = (ushort)(ch.X + ch.Width),
                    Bottom = (ushort)(ch.Y + ch.Height),
                    Reserved0 = 0,
                    XOffset = (short)(ch.XAdvance - ch.XOffset),
                    XAdvance = (short)ch.XAdvance,
                    Reserved1 = 0
                };

                Console.WriteLine($"Symbol '{(char)ch.Id}' ({ch.Id}) -> Glyph Index {i + 1}");
            }

            // create new font
            using var bw = new BinaryWriter(File.Create(outFontPath));
         
            bw.Write((uint)5);
            bw.Write((uint)glyphCount);
            bw.Write((uint)symbolCount);
            bw.Write((uint)origHeader.Unk1);
            bw.Write((uint)origHeader.Unk2);
            bw.Write((uint)origHeader.Unk3);
            bw.Write((uint)origHeader.Unk4);

            for (int i = 0; i < symbols.Length; i++)
            {
                bw.Write(symbols[i]);
            }

            for (int i = 0; i < glyphs.Length; i++)
            {
                var g = glyphs[i];
                bw.Write(g.X);
                bw.Write(g.Y);
                bw.Write(g.Right);
                bw.Write(g.Bottom);
                bw.Write(g.Reserved0); 
                bw.Write(g.XOffset);
                bw.Write(g.XAdvance);   
                bw.Write(g.Reserved1);
            }
        }

        private static List<BmFontChar> ParseBmFontTxt(string path)
        {
            var list = new List<BmFontChar>();
            foreach (var rawLine in File.ReadLines(path))
            {
                var line = rawLine.Trim();
                if (!line.StartsWith("char ", StringComparison.Ordinal))
                    continue;

                var ch = new BmFontChar();
                var parts = line.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                foreach (var part in parts)
                {
                    var kv = part.Split('=');
                    if (kv.Length != 2)
                        continue;
                    var key = kv[0];
                    var val = kv[1];

                    int iv = int.Parse(val, CultureInfo.InvariantCulture);

                    switch (key)
                    {
                        case "id": ch.Id = iv;
                            break;
                        case "x": ch.X = iv;
                            break;
                        case "y": ch.Y = iv;
                            break;
                        case "width": ch.Width = iv;
                            break;
                        case "height": ch.Height = iv;
                            break;
                        case "xoffset": ch.XOffset = iv;
                            break;
                        case "yoffset": ch.YOffset = iv;
                            break;
                        case "xadvance": ch.XAdvance = iv;
                            break;
                    }
                }

                if (ch.Width >= 0 && ch.Height >= 0)
                {
                    list.Add(ch);
                }
            }
            return list;
        }

        public static void Write(string path, SpriteFontFile font)
        {
            using var bw = new BinaryWriter(File.OpenWrite(path));
            bw.Write(font.Header.Version);
            bw.Write(font.Glyphs.Length);
            bw.Write(font.SymbolTable.Length);
            bw.Write(font.Header.Unk1);
            bw.Write(font.Header.Unk2);
            bw.Write(font.Header.Unk3);
            bw.Write(font.Header.Unk4);
            foreach (var symbol in font.SymbolTable)
            {
                bw.Write(symbol);
            }
            foreach (var glyph in font.Glyphs)
            {
                bw.Write(glyph.X);
                bw.Write(glyph.Y);
                bw.Write(glyph.Right);
                bw.Write(glyph.Bottom);
                bw.Write(glyph.Reserved0);
                bw.Write(glyph.XOffset);
                bw.Write(glyph.XAdvance);
                bw.Write(glyph.Reserved1);
            }
        }
    }

}

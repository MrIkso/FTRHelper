using System.Drawing.Imaging;
using System.IO.Compression;
using System.Text;

namespace FTRHelper
{
    public class DOTTFont
    {
        public static void BuildFtx1FromTga(string tgaPath, string outPath)
        {
            var tga = new TargaImage(tgaPath);
            ushort width = (ushort)tga.Header.Width;
            ushort height = (ushort)tga.Header.Height;
            byte[] pixelData = tga.PixelData;

            WriteFtx1(pixelData, height, width, outPath);
        }

        private static void WriteFtx1(byte[] pixelData, ushort height, ushort width, string outPath)
        {
            byte[] compressed;
            using (var ms = new MemoryStream())
            {
                using (var gz = new GZipStream(ms, CompressionLevel.Optimal, leaveOpen: true))
                    gz.Write(pixelData, 0, pixelData.Length);
                compressed = ms.ToArray();
            }

            using var bw = new BinaryWriter(File.Create(outPath));
            bw.Write(Encoding.ASCII.GetBytes("FTX1"));        // magic
            bw.Write(width);                                  // u16
            bw.Write(height);                                 // u16
            bw.Write((uint)pixelData.Length);                 // uncompressedSize
            bw.Write((uint)compressed.Length);                // compressedSize
            bw.Write(compressed);
        }


        public static void FtxToTga(string ftxPath)
        {
            using var fs = File.OpenRead(ftxPath);
            using var br = new BinaryReader(fs);
            var magic = br.ReadBytes(4);

            if (Encoding.ASCII.GetString(magic) != "FTX1")
                throw new InvalidDataException("Not a valid FTX1 file.");

            ushort width = br.ReadUInt16();
            ushort height = br.ReadUInt16();
            uint uncompressedSize = br.ReadUInt32();
            uint compressedSize = br.ReadUInt32();

            var compressedData = br.ReadBytes((int)compressedSize);
            byte[] pixelData = new byte[uncompressedSize];

            using (var ms = new MemoryStream(compressedData))
            {
                using var gz = new GZipStream(ms, CompressionMode.Decompress);
                using var decompressedStream = new MemoryStream();
                gz.CopyTo(decompressedStream);
                if (decompressedStream.Length != uncompressedSize)
                    throw new InvalidDataException("Decompressed size does not match expected size.");
                pixelData = decompressedStream.ToArray();
            }

            var tga = new TargaImage();

            tga.Header.SetHeight((short)height);
            tga.Header.SetWidth((short)width);
            tga.Header.SetImageType(ImageType.UNCOMPRESSED_BLACK_AND_WHITE);
            tga.Header.SetColorMapType(ColorMapType.NO_COLOR_MAP);
            tga.Header.SetPixelDepth(8);
            tga.PixelData = pixelData;

            tga.CreateTgaImage(Path.ChangeExtension(ftxPath, ".tga"));
        }
    }
}

using System.IO.Compression;
using System.Text;

namespace FTRHelper
{
    public class DXT
    {

        public static void UnpackDXT(string path)
        {
            using var fs = File.OpenRead(path);
            using var br = new BinaryReader(fs);
            var magic = br.ReadBytes(4);

            if (Encoding.ASCII.GetString(magic) != "DXT5")
                throw new InvalidDataException("Not a valid DXT5 file.");

            uint width = br.ReadUInt32();
            uint height = br.ReadUInt32();

            byte[] compressedData = br.ReadBytes((int)(fs.Length - fs.Position));

            uint decompressedSize = width * height;
            byte[] pixelData = new byte[decompressedSize];

            UncompressDeflate(compressedData, pixelData);
            DDSUtils.CreateDds((int)width, (int)height, pixelData).SaveDds(Path.ChangeExtension(path, ".dds"));
        }


        private static void UncompressDeflate(byte[] compressedData, byte[] outputBuffer)
        {
            using var compressedStream = new MemoryStream(compressedData);
            using var decompressor = new DeflateStream(compressedStream, CompressionMode.Decompress);

            int totalBytesRead = 0;
            while (totalBytesRead < outputBuffer.Length)
            {
                int bytesRead = decompressor.Read(outputBuffer, totalBytesRead, outputBuffer.Length - totalBytesRead);
                if (bytesRead == 0)
                {
                    break;
                }
                totalBytesRead += bytesRead;
            }

            if (totalBytesRead != outputBuffer.Length)
            {
                throw new InvalidDataException($"Decompressed size mismatch. Expected {outputBuffer.Length}, but got {totalBytesRead}.");
            }

            if (decompressor.ReadByte() != -1)
            {
                throw new InvalidDataException("Decompressed data is larger than the provided output buffer.");
            }
        }


        public static void PackDXT(string inputPath, string outputPath=null)
        {
            var ddsFile = DDSUtils.LoadDds(inputPath);
            byte[] pixelData = ddsFile.GetPixelData();
            byte[] compressedData;
            using (var ms = new MemoryStream())
            {
                using (var deflate = new DeflateStream(ms, CompressionLevel.Optimal, leaveOpen: true))
                {
                    deflate.Write(pixelData, 0, pixelData.Length);
                }
                compressedData = ms.ToArray();
            }

            if (string.IsNullOrEmpty(outputPath))
            {
                outputPath = Path.ChangeExtension(inputPath, ".dxt");
            }
            using var bw = new BinaryWriter(File.Create(outputPath));
            bw.Write(Encoding.ASCII.GetBytes("DXT5"));        // magic
            bw.Write((uint)ddsFile.Faces[0].MipMaps[0].Width);   // width
            bw.Write((uint)ddsFile.Faces[0].MipMaps[0].Height);  // height
            bw.Write(compressedData);
        }

    }
}

using BCnEncoder.Shared.ImageFiles;

namespace FTRHelper
{
    public static class DDSUtils
    {
        public static void SaveDds(this DdsFile ddsFile, string outputPath)
        {
            using (var fs = new FileStream(outputPath, FileMode.Create))
            {
                ddsFile.Write(fs);
            }
        }

        public static DdsFile CreateDds(int width, int height, byte[] pixelData)
        {
            var (dxt10, header) = DdsHeader.InitializeCompressed(width, height, DxgiFormat.DxgiFormatBc3Unorm, false);
            var ddsFile = new DdsFile(dxt10, header);

            var face = new DdsFace((uint)width, (uint)height, (uint)pixelData.Length, 1);
            var surface = new DdsMipMap(pixelData, (uint)width, (uint)height);

            face.MipMaps[0] = surface;
            ddsFile.Faces.Add(face);

            return ddsFile;
        }

        public static DdsFile LoadDds(string inputPath)
        {
            var fs = File.OpenRead(inputPath);
            return DdsFile.Load(fs);
        }

        public static byte[] GetPixelData(this DdsFile ddsFile)
        {
            if (ddsFile.Faces.Count == 0 || ddsFile.Faces[0].MipMaps.Length == 0)
                throw new InvalidOperationException("DDS file does not contain any pixel data.");
            return ddsFile.Faces[0].MipMaps[0].Data;
        }
    }
}

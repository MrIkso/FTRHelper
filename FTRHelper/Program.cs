namespace FTRHelper
{
    public class Program
    {
        public static void Main(string[] args)
        {
            Console.WriteLine("Full Throttle Remastered Font/Textute Helper");

            string mode = string.Empty;
            if (args.Length > 0)
            {
                mode = args[0].ToLowerInvariant();
            }

            switch (mode)
            {
                case "fnt2font":
                    if (args.Length < 3)
                    {
                        Console.WriteLine("Usage: FTRHelper fnttofont <path_to_fnt> <path_to_original_font>");
                        return;
                    }
                    Console.WriteLine("Converting BMFont .fnt to .ftx and .font...");
                    FntToFont(args[1], args[2]);
                    Console.WriteLine("Converting completed.");
                    break;
                case "ftx2tga":
                    if (args.Length < 2)
                    {
                        Console.WriteLine("Usage: FTRHelper txt2tga <path_to_fxt>");
                        return;
                    }
                    Console.WriteLine("Converting .ftx font texture to .tga...");
                    DOTTFont.FtxToTga(args[1]);
                    Console.WriteLine("Converting completed.");
                    break;
                case "dxtunpack":
                    if (args.Length < 2)
                    {
                        Console.WriteLine("Usage: FTRHelper dxtunpack <path_to_dxt>");
                        return;
                    }
                    Console.WriteLine("Unpacking .dxt texture...");
                    DXT.UnpackDXT(args[1]);
                    Console.WriteLine("Unpacking completed.");
                    break;
                case "dxtpack":
                    if (args.Length < 2)
                    {
                        Console.WriteLine("Usage: FTRHelper dxtpack <input_path>");
                        return;
                    }
                    Console.WriteLine("Packing .dds texture to .dxt...");
                    DXT.PackDXT(args[1]);
                    Console.WriteLine("Packing completed.");
                    break;
                case "help":
                    Console.WriteLine("Info about commands:");
                    Console.WriteLine("  fnt2font <path_to_fnt> <path_to_original_font> - Convert BMFont .fnt and associated .tga to Full Throttle Remastered .ftx and .font files.");
                    Console.WriteLine("  ftx2tga <path_to_fxt> - Convert Full Throttle Remastered .ftx font texture to .tga image.");
                    Console.WriteLine("  dxtunpack <path_to_dxt> - Unpack a .dxt compressed texture file.");
                    Console.WriteLine("  dxtpack <input_path> - Pack a .dds texture file into .dxt format.");
                    break;
                default:
                    Console.WriteLine("No valid mode specified. Available modes: help, fnt2font, ftx2tga, dxtunpack, dxtpack");
                    break;
            }
        }

        private static void FntToFont(string fntPath, string originalFontPath)
        {
            var font = SpriteFontFile.Read(originalFontPath);
            SpriteFontFile.BuildFromBmFont(fntPath, font.Header, originalFontPath);
            DOTTFont.BuildFtx1FromTga(fntPath.Replace(".fnt", "_0.tga"),
                Path.ChangeExtension(originalFontPath, ".ftx"));
        }
    }
}
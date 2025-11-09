/*
// https://github.com/bgbennyboy/DoubleFine-Explorer/blob/b06e04366e304e65d7c8ae8f8fe24e62a7c9910d/uDFExplorer_Base.pas#L352
{
  DOTT FTX format is similar to DOTT '.tex' textures
  4 bytes FTX1 or FXT2
  2 bytes width
  2 bytes height
  4 bytes uncompressed texture size
  4 bytes unknown
  x bytes Gzipped texture

  Texture isn't DXT -
    For FXT1 its 8bpp greyscale or RGB233 (unsure which, probably greyscale as its fonts)
    For FXT2 its 16bpp
}
*/

struct DOTTFont {
    u32 magic;
    u16 width;
    u16 height;
    u32 uncompressedSize;
    u32 compresedSize;
    // gzip commpressed data
    u8 texture[compresedSize];
};

DOTTFont font @0x0;
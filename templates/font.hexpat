//.font file from game Full Throttle Remastered

struct FontHeader {
    u32 version;
    u32 glyphsCount;
    u32 symbolCount;
    u32 unk1;
    u32 unk2;
    u32 unk3;
    u32 unk4;
};

struct SymbolTable {
    u16 glyphIndex;
};

// 16 bytes size
struct GlyphsTable {
    u16 x;        // left
    u16 y;        // top
    u16 x2;       // right  (x + width)
    u16 y2;       // bottom (y + height)
    u16 reserved0;
    s16 xOffset;   
    s16 xAdvance; 
    u16 reserved1; 
};

struct FontFile {
    FontHeader header;
    SymbolTable symbols[header.symbolCount];
    GlyphsTable glyps[header.glyphsCount];
};

FontFile font @ 0x0;
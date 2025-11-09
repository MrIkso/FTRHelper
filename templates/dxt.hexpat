// .dxt file from Full Throttle Remastered game
import std.mem;

struct DXT {
    u32 magic;
    u32 width;
    u32 height;
    
    // zlib deflate commpressed data
    u8 texture[while(!std::mem::eof())];
};

DXT dxt @0x0;
// Compile-time stand-ins: the real xTile is on the phone already. Only the members the mods read are listed,
// and they are properties there too.
namespace xTile.Dimensions
{
    public struct Rectangle
    {
        public int X { get; set; }
        public int Y { get; set; }
        public int Width { get; set; }
        public int Height { get; set; }
    }
}

namespace xTile.Dimensions
{
    public struct Location
    {
        public int X;
        public int Y;
        public Location(int x, int y) { X = x; Y = y; }
    }
}

namespace xTile
{
    public class Map
    {
        public int DisplayWidth => 0;
        public int DisplayHeight => 0;
    }
}

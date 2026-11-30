// Compile-time reference only. At runtime the real SMAPI assembly is used.
namespace StardewModdingAPI;

public interface IManifest
{
    string UniqueID { get; }
}

using System;
using System.Collections.Generic;

namespace FarmBlueprints;

/// <summary>What the screens ask the mod to do, so they don't need to know about each other.</summary>
internal class Hub
{
    public Func<List<Blueprint>> List = () => new();
    public Action StartDesign = () => { };
    public Action<Blueprint> Show = _ => { };
    public Action HideGhost = () => { };
    public Func<Blueprint?> Active = () => null;
    public Func<int> Done = () => 0;
    public Action<Blueprint> Delete = _ => { };
    public Action<Blueprint> OpenMaterials = _ => { };
    public Action<string, int> Give = (_, _) => { };
    public Action<string> PlaceBuilding = _ => { };
    public Action<string, bool> SaveAndLeave = (_, _) => { };
    public Func<bool> FingerDown = () => false;
    public Func<int> DesignPieces = () => 0;
}

using GdUnit4;
using Godot;

namespace ComponentTests.Board;

/// <summary>Every zone scene shows what can be clicked in the same colours (ZoneLook.tres), changed in one place.</summary>
[TestSuite]
[RequireGodotRuntime]
public sealed class ZoneLookTests : ComponentTestBase
{
    const string Zones = "res://Games/Shared/Board/Zones/";

    [TestCase]
    public void EveryZoneSceneHasTheSharedLook()
    {
        string[] scenes = [ Zones + "CardSlot.tscn", Zones + "CardBox.tscn", Zones + "StackZone.tscn", Zones + "ZoneView.tscn", "res://Games/Vanguard/Board/Zones/UnitCircleZone.tscn" ];
        var shared = GD.Load<ZoneLook>(Zones + "ZoneLook.tres");
        foreach(var path in scenes)
        {
            var zone = GD.Load<PackedScene>(path).Instantiate();
            Check(ReferenceEquals(shared, zone.Get("Look").As<ZoneLook>()), $"{path} doesn't use ZoneLook.tres");
            zone.Free();
        }
    }
}

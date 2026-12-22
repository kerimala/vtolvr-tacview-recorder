using UnityEngine;
using VTOLVRTacviewSPRecorder.Main;
using Xunit;

namespace VTOLVRTacviewSPRecorder.Lifecycle.Tests;

public sealed class AkutanHierarchyTests
{
    [Theory]
    [InlineData("Platoons/akutan2/AutoGridPlatoon (46, 102)/multiRes_terrain.004")]
    [InlineData("Platoons/akutan2/AutoGridPlatoon (69, 69)/multiRes_terrain.029/multiRes_terrain.037")]
    public void RecognizesInstalledAkutanHierarchy(string path)
    {
        Assert.True(VtolAkutanHierarchy.Matches(Leaf(path)));
    }

    [Theory]
    [InlineData("akutan2/Platoons/AutoGridPlatoon (46, 102)/multiRes_terrain.004")]
    [InlineData("Platoons/other/akutan2/AutoGridPlatoon (46, 102)/multiRes_terrain.004")]
    [InlineData("Platoons/akutan2 (Clone)/multiRes_terrain.004")]
    [InlineData("platoons/akutan2/multiRes_terrain.004")]
    [InlineData("akutan2/multiRes_terrain.004")]
    [InlineData("Platoons/multiRes_terrain.004")]
    public void RejectsUnverifiedAncestors(string path)
    {
        Assert.False(VtolAkutanHierarchy.Matches(Leaf(path)));
    }

    private static Transform Leaf(string path)
    {
        Transform parent = null;
        foreach (string name in path.Split('/'))
        {
            parent = new Transform { name = name, parent = parent };
        }
        return parent;
    }
}

using Atlas.Core;
using NUnit.Framework;
using UnityEngine;

public class GlobeMappingTests
{
    // A unit quad in the XY plane whose UVs equal its XY coordinates.
    private static readonly Vector3[] Vertices = { new(0, 0, 0), new(1, 0, 0), new(1, 1, 0), new(0, 1, 0) };
    private static readonly Vector2[] Uvs = { new(0, 0), new(1, 0), new(1, 1), new(0, 1) };
    private static readonly int[] Triangles = { 0, 1, 2, 0, 2, 3 };

    [Test]
    public void LatLonToUv_MapsCornersAndCenter()
    {
        Assert.AreEqual(new Vector2(0.5f, 0.5f), GlobeMapping.LatLonToUv(0f, 0f));
        Assert.AreEqual(new Vector2(0f, 0f), GlobeMapping.LatLonToUv(90f, -180f));
        Assert.AreEqual(new Vector2(1f, 1f), GlobeMapping.LatLonToUv(-90f, 180f));
    }

    [Test]
    public void TryFindPointAtUv_InterpolatesInsideEitherTriangle()
    {
        Assert.IsTrue(GlobeMapping.TryFindPointAtUv(Vertices, Uvs, Triangles, new Vector2(0.75f, 0.25f), out var lower));
        Assert.That(Vector3.Distance(lower, new Vector3(0.75f, 0.25f, 0f)), Is.LessThan(1e-5f));
        Assert.IsTrue(GlobeMapping.TryFindPointAtUv(Vertices, Uvs, Triangles, new Vector2(0.25f, 0.75f), out var upper));
        Assert.That(Vector3.Distance(upper, new Vector3(0.25f, 0.75f, 0f)), Is.LessThan(1e-5f));
    }

    [Test]
    public void TryFindPointAtUv_FailsOutsideTheMesh()
    {
        Assert.IsFalse(GlobeMapping.TryFindPointAtUv(Vertices, Uvs, Triangles, new Vector2(1.5f, 0.5f), out _));
    }
}

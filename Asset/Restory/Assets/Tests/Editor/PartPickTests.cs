using System.Collections.Generic;
using NUnit.Framework;
using Restory;
using UnityEngine;

public class PartPickTests
{
    [Test]
    public void mesh_pick_uses_the_nearest_real_surface_not_a_bounding_sphere()
    {
        // A large part whose bounding centre is close to the cursor but whose
        // actual surface is farther away.
        var far = new PartPickMesh
        {
            partId = "far_big",
            vertices = new[]
            {
                new Vector3(-0.6f, -0.5f, -0.6f),
                new Vector3(0.6f, -0.5f, -0.6f),
                new Vector3(0f, -0.5f, 0.6f)
            },
            triangles = new[] { 0, 1, 2 },
            localToWorld = Matrix4x4.identity,
            bounds = new Bounds(new Vector3(0f, -0.5f, -0.2f), new Vector3(1.2f, 0.01f, 1.2f))
        };
        // A small part sitting closer to the camera under the same ray.
        var near = new PartPickMesh
        {
            partId = "near_small",
            vertices = new[]
            {
                new Vector3(-0.15f, 0.4f, -0.15f),
                new Vector3(0.15f, 0.4f, -0.15f),
                new Vector3(0f, 0.4f, 0.15f)
            },
            triangles = new[] { 0, 1, 2 },
            localToWorld = Matrix4x4.identity,
            bounds = new Bounds(new Vector3(0f, 0.4f, -0.05f), new Vector3(0.3f, 0.01f, 0.3f))
        };

        var ray = new Ray(new Vector3(0f, 1f, 0f), Vector3.down);
        float distance;
        string hit = PartPickResolver.PickNearest(ray, new List<PartPickMesh> { far, near }, out distance);
        Assert.AreEqual("near_small", hit);
        Assert.AreEqual(0.6f, distance, 0.001f);
    }

    [Test]
    public void mesh_pick_handles_oblique_rays_and_renderer_transforms()
    {
        var mesh = new PartPickMesh
        {
            partId = "tilted",
            vertices = new[]
            {
                new Vector3(-0.2f, 0f, -0.2f),
                new Vector3(0.2f, 0f, -0.2f),
                new Vector3(0f, 0f, 0.2f)
            },
            triangles = new[] { 0, 1, 2 },
            localToWorld = Matrix4x4.TRS(new Vector3(1f, 0.5f, 1f), Quaternion.Euler(25f, 40f, 10f), Vector3.one * 0.5f),
            bounds = new Bounds(new Vector3(1f, 0.5f, 1f), Vector3.one)
        };
        Vector3 surface = mesh.localToWorld.MultiplyPoint3x4(Vector3.zero);
        Vector3 origin = surface + new Vector3(0.5f, 0.7f, -0.4f);
        var ray = new Ray(origin, (surface - origin).normalized);

        float distance;
        string hit = PartPickResolver.PickNearest(ray, new List<PartPickMesh> { mesh }, out distance);
        Assert.AreEqual("tilted", hit);
        Assert.Greater(distance, 0f);
    }

    [Test]
    public void mesh_pick_misses_when_triangle_does_not_cover_the_ray()
    {
        var mesh = new PartPickMesh
        {
            partId = "offset",
            vertices = new[]
            {
                new Vector3(5f, 0f, 5f),
                new Vector3(6f, 0f, 5f),
                new Vector3(5f, 0f, 6f)
            },
            triangles = new[] { 0, 1, 2 },
            localToWorld = Matrix4x4.identity,
            bounds = new Bounds(new Vector3(5.3f, 0f, 5.3f), Vector3.one)
        };
        float distance;
        string hit = PartPickResolver.PickNearest(new Ray(new Vector3(0f, 1f, 0f), Vector3.down),
            new List<PartPickMesh> { mesh }, out distance);
        Assert.IsNull(hit);
    }
}

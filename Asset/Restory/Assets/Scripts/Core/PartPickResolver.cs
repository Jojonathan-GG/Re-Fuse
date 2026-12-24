using System.Collections.Generic;
using UnityEngine;

namespace Restory
{
    /// <summary>One renderer surface cached for triangle-accurate part picking.</summary>
    public class PartPickMesh
    {
        public string partId;
        public Bounds bounds;
        public Matrix4x4 localToWorld = Matrix4x4.identity;
        public Vector3[] vertices;
        public int[] triangles;
        public Renderer renderer;
    }

    /// <summary>
    /// Picks parts by their real mesh triangles instead of fat sphere proxies,
    /// so an oblique camera cannot select a neighbouring part.
    /// </summary>
    public static class PartPickResolver
    {
        public static string PickNearest(Ray ray, IList<PartPickMesh> meshes, out float distance)
        {
            string bestId = null;
            distance = float.MaxValue;
            if (meshes == null) return null;
            for (int i = 0; i < meshes.Count; i++)
            {
                var mesh = meshes[i];
                if (mesh == null) continue;
                float hit;
                if (!TryHitMesh(ray, mesh, out hit)) continue;
                if (hit < distance)
                {
                    distance = hit;
                    bestId = mesh.partId;
                }
            }
            return bestId;
        }

        public static bool TryHitMesh(Ray ray, PartPickMesh mesh, out float distance)
        {
            distance = float.MaxValue;
            if (mesh == null || mesh.vertices == null || mesh.triangles == null) return false;
            if (mesh.bounds.size.sqrMagnitude > 1e-12f && !mesh.bounds.IntersectRay(ray)) return false;

            Matrix4x4 inv = mesh.localToWorld.inverse;
            var localRay = new Ray(inv.MultiplyPoint3x4(ray.origin), inv.MultiplyVector(ray.direction));
            float best = float.MaxValue;
            var verts = mesh.vertices;
            var tris = mesh.triangles;
            for (int i = 0; i + 2 < tris.Length; i += 3)
            {
                int ia = tris[i], ib = tris[i + 1], ic = tris[i + 2];
                if (ia < 0 || ib < 0 || ic < 0 ||
                    ia >= verts.Length || ib >= verts.Length || ic >= verts.Length) continue;
                float t;
                if (RayTriangle(localRay, verts[ia], verts[ib], verts[ic], out t) && t < best)
                    best = t;
            }
            if (best == float.MaxValue) return false;
            distance = best;
            return true;
        }

        /// <summary>Two-sided Möller–Trumbore test; thin part shells must hit from either face.</summary>
        public static bool RayTriangle(Ray ray, Vector3 a, Vector3 b, Vector3 c, out float distance)
        {
            distance = 0f;
            Vector3 e1 = b - a;
            Vector3 e2 = c - a;
            Vector3 p = Vector3.Cross(ray.direction, e2);
            float det = Vector3.Dot(e1, p);
            if (Mathf.Abs(det) < 1e-9f) return false;
            float inv = 1f / det;
            Vector3 s = ray.origin - a;
            float u = Vector3.Dot(s, p) * inv;
            if (u < -1e-5f || u > 1f + 1e-5f) return false;
            Vector3 q = Vector3.Cross(s, e1);
            float v = Vector3.Dot(ray.direction, q) * inv;
            if (v < -1e-5f || u + v > 1f + 1e-5f) return false;
            float t = Vector3.Dot(e2, q) * inv;
            if (t <= 1e-5f) return false;
            distance = t;
            return true;
        }
    }
}

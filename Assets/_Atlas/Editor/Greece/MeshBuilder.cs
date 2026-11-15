using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Atlas.EditorTools.Greece
{
    /// <summary>
    /// Accumulates flat-shaded convex primitives into one mesh, with one submesh per material slot.
    /// Every face is given with the centroid of its (convex) solid, so the winding is fixed automatically.
    /// Vertex colors are written too (white by default); the vegetation shader reads them as albedo + wind weight.
    /// </summary>
    internal sealed class MeshBuilder
    {
        private readonly List<Vector3> vertices = new List<Vector3>();
        private readonly List<Vector3> normals = new List<Vector3>();
        private readonly List<Vector2> uvs = new List<Vector2>();
        private readonly List<Color> colors = new List<Color>();
        private readonly List<List<int>> triangles = new List<List<int>>();
        private readonly Stack<Matrix4x4> stack = new Stack<Matrix4x4>();
        private Matrix4x4 matrix = Matrix4x4.identity;

        /// <summary>Color written to the next vertices. Alpha is the wind weight for the vegetation shader.</summary>
        public Color color = Color.white;

        public int VertexCount => vertices.Count;

        public void Push(Vector3 position, Quaternion rotation) => Push(position, rotation, Vector3.one);

        public void Push(Vector3 position, Quaternion rotation, Vector3 scale)
        {
            stack.Push(matrix);
            matrix *= Matrix4x4.TRS(position, rotation, scale);
        }

        public void Pop() => matrix = stack.Pop();

        /// <summary>Convex planar polygon in local space. The normal is flipped to point away from <paramref name="solidCentroid"/>.</summary>
        public void Face(int slot, Vector3 solidCentroid, params Vector3[] points)
        {
            int n = points.Length;
            var world = new Vector3[n];
            Vector3 faceCenter = Vector3.zero;
            for (int i = 0; i < n; i++)
            {
                world[i] = matrix.MultiplyPoint3x4(points[i]);
                faceCenter += world[i];
            }
            faceCenter /= n;
            Vector3 normal = Vector3.zero;
            for (int i = 1; i < n - 1 && normal.sqrMagnitude < 1e-10f; i++)
                normal = Vector3.Cross(world[i] - world[0], world[i + 1] - world[0]);
            if (normal.sqrMagnitude < 1e-10f) return; // degenerate
            normal.Normalize();
            Vector3 outward = faceCenter - matrix.MultiplyPoint3x4(solidCentroid);
            if (Vector3.Dot(normal, outward) < 0f)
            {
                System.Array.Reverse(world);
                normal = -normal;
            }

            var list = Slot(slot);
            int start = vertices.Count;
            for (int i = 0; i < n; i++)
            {
                vertices.Add(world[i]);
                normals.Add(normal);
                colors.Add(color);
                uvs.Add(PlanarUv(world[i], normal));
            }
            for (int i = 1; i < n - 1; i++)
            {
                list.Add(start);
                list.Add(start + i);
                list.Add(start + i + 1);
            }
        }

        public void Box(Vector3 center, Vector3 size, int slot) => Box(center, size, Quaternion.identity, slot);

        public void Box(Vector3 center, Vector3 size, Quaternion rotation, int slot)
        {
            Vector3 h = size * 0.5f;
            var c = new Vector3[8];
            for (int i = 0; i < 8; i++)
            {
                var local = new Vector3((i & 1) == 0 ? -h.x : h.x, (i & 2) == 0 ? -h.y : h.y, (i & 4) == 0 ? -h.z : h.z);
                c[i] = center + rotation * local;
            }
            Face(slot, center, c[2], c[3], c[7], c[6]); // top
            Face(slot, center, c[0], c[1], c[5], c[4]); // bottom
            Face(slot, center, c[0], c[2], c[6], c[4]); // -x
            Face(slot, center, c[1], c[3], c[7], c[5]); // +x
            Face(slot, center, c[0], c[1], c[3], c[2]); // -z
            Face(slot, center, c[4], c[5], c[7], c[6]); // +z
        }

        /// <summary>Box whose bottom sits on <paramref name="baseCenter"/>.</summary>
        public void Block(Vector3 baseCenter, Vector3 size, int slot) =>
            Box(baseCenter + Vector3.up * (size.y * 0.5f), size, slot);

        /// <summary>Faceted (frustum) cylinder standing on <paramref name="baseCenter"/>.</summary>
        public void Cylinder(Vector3 baseCenter, float radiusBottom, float radiusTop, float height, int segments, int slot, bool caps = true)
        {
            Vector3 centroid = baseCenter + Vector3.up * (height * 0.5f);
            var bottom = new Vector3[segments];
            var top = new Vector3[segments];
            for (int i = 0; i < segments; i++)
            {
                float a = i * Mathf.PI * 2f / segments;
                var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                bottom[i] = baseCenter + dir * radiusBottom;
                top[i] = baseCenter + dir * radiusTop + Vector3.up * height;
            }
            for (int i = 0; i < segments; i++)
            {
                int j = (i + 1) % segments;
                if (radiusTop <= 0.0001f) Face(slot, centroid, bottom[i], bottom[j], top[i]);
                else Face(slot, centroid, bottom[i], bottom[j], top[j], top[i]);
            }
            if (!caps) return;
            Face(slot, centroid, bottom);
            if (radiusTop > 0.0001f) Face(slot, centroid, top);
        }

        /// <summary>Triangular prism (gable): base width along X, ridge along Z, apex <paramref name="height"/> above the base.</summary>
        public void Gable(Vector3 baseCenter, float width, float length, float height, int slot)
        {
            float w = width * 0.5f, l = length * 0.5f;
            Vector3 b = baseCenter;
            var p0 = b + new Vector3(-w, 0f, -l);
            var p1 = b + new Vector3(w, 0f, -l);
            var p2 = b + new Vector3(0f, height, -l);
            var p3 = b + new Vector3(-w, 0f, l);
            var p4 = b + new Vector3(w, 0f, l);
            var p5 = b + new Vector3(0f, height, l);
            Vector3 centroid = b + new Vector3(0f, height / 3f, 0f);
            Face(slot, centroid, p0, p1, p2);
            Face(slot, centroid, p3, p4, p5);
            Face(slot, centroid, p0, p2, p5, p3);
            Face(slot, centroid, p1, p2, p5, p4);
            Face(slot, centroid, p0, p1, p4, p3);
        }

        /// <summary>Single-slope roof slab: low edge at -Z, high edge at +Z.</summary>
        public void Shed(Vector3 baseCenter, float width, float length, float lowHeight, float highHeight, float thickness, int slot)
        {
            float w = width * 0.5f, l = length * 0.5f;
            var c = new[]
            {
                baseCenter + new Vector3(-w, lowHeight, -l), baseCenter + new Vector3(w, lowHeight, -l),
                baseCenter + new Vector3(-w, highHeight, l), baseCenter + new Vector3(w, highHeight, l),
                baseCenter + new Vector3(-w, lowHeight + thickness, -l), baseCenter + new Vector3(w, lowHeight + thickness, -l),
                baseCenter + new Vector3(-w, highHeight + thickness, l), baseCenter + new Vector3(w, highHeight + thickness, l),
            };
            Vector3 centroid = Vector3.zero;
            foreach (var p in c) centroid += p;
            centroid /= c.Length;
            Face(slot, centroid, c[4], c[5], c[7], c[6]);
            Face(slot, centroid, c[0], c[1], c[3], c[2]);
            Face(slot, centroid, c[0], c[1], c[5], c[4]);
            Face(slot, centroid, c[2], c[3], c[7], c[6]);
            Face(slot, centroid, c[0], c[2], c[6], c[4]);
            Face(slot, centroid, c[1], c[3], c[7], c[5]);
        }

        /// <summary>Solid ring sector (theater rows, round walls). Angles in degrees, measured from +X towards +Z.</summary>
        public void RingSector(Vector3 center, float innerRadius, float outerRadius, float bottom, float top,
            float startDeg, float endDeg, int segments, int slot, bool endCaps = true)
        {
            float a0 = startDeg * Mathf.Deg2Rad, a1 = endDeg * Mathf.Deg2Rad;
            for (int i = 0; i < segments; i++)
            {
                float t0 = a0 + (a1 - a0) * i / segments;
                float t1 = a0 + (a1 - a0) * (i + 1) / segments;
                var d0 = new Vector3(Mathf.Cos(t0), 0f, Mathf.Sin(t0));
                var d1 = new Vector3(Mathf.Cos(t1), 0f, Mathf.Sin(t1));
                Vector3 ib0 = center + d0 * innerRadius + Vector3.up * bottom, ib1 = center + d1 * innerRadius + Vector3.up * bottom;
                Vector3 ob0 = center + d0 * outerRadius + Vector3.up * bottom, ob1 = center + d1 * outerRadius + Vector3.up * bottom;
                Vector3 up = Vector3.up * (top - bottom);
                Vector3 it0 = ib0 + up, it1 = ib1 + up, ot0 = ob0 + up, ot1 = ob1 + up;
                Vector3 centroid = (ib0 + ib1 + ob0 + ob1) * 0.25f + up * 0.5f;
                Face(slot, centroid, it0, it1, ot1, ot0);
                Face(slot, centroid, ib0, ib1, it1, it0);
                Face(slot, centroid, ob0, ob1, ot1, ot0);
                if (endCaps && i == 0) Face(slot, centroid, ib0, ob0, ot0, it0);
                if (endCaps && i == segments - 1) Face(slot, centroid, ib1, ob1, ot1, it1);
            }
        }

        /// <summary>Faceted, jittered ellipsoid (tree canopies, bushes, rocks). Deterministic for a given seed.</summary>
        public void Blob(Vector3 center, Vector3 radii, float jitter, int seed, int slot, int rings = 4, int sides = 7)
        {
            var rng = new System.Random(seed);
            var points = new Vector3[rings + 1, sides];
            for (int r = 0; r <= rings; r++)
            {
                float v = Mathf.PI * r / rings;
                for (int s = 0; s < sides; s++)
                {
                    float u = Mathf.PI * 2f * (s + (r % 2) * 0.5f) / sides;
                    var dir = new Vector3(Mathf.Sin(v) * Mathf.Cos(u), Mathf.Cos(v), Mathf.Sin(v) * Mathf.Sin(u));
                    float k = (r == 0 || r == rings) ? 1f : 1f + ((float)rng.NextDouble() * 2f - 1f) * jitter;
                    points[r, s] = center + Vector3.Scale(dir, radii) * k;
                }
            }
            for (int r = 0; r < rings; r++)
            {
                for (int s = 0; s < sides; s++)
                {
                    int sn = (s + 1) % sides;
                    if (r == 0) Face(slot, center, points[0, 0], points[1, s], points[1, sn]);
                    else if (r == rings - 1) Face(slot, center, points[r, s], points[r, sn], points[rings, 0]);
                    else
                    {
                        // Two triangles keep jittered quads planar.
                        Face(slot, center, points[r, s], points[r, sn], points[r + 1, sn]);
                        Face(slot, center, points[r, s], points[r + 1, sn], points[r + 1, s]);
                    }
                }
            }
        }

        /// <summary>Builds the mesh. Empty slots are dropped; <paramref name="usedSlots"/> maps each submesh to its slot.</summary>
        public Mesh ToMesh(string name, out int[] usedSlots)
        {
            var mesh = new Mesh { name = name };
            if (vertices.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetColors(colors);
            var used = new List<int>();
            for (int i = 0; i < triangles.Count; i++)
                if (triangles[i].Count > 0) used.Add(i);
            mesh.subMeshCount = Mathf.Max(1, used.Count);
            for (int i = 0; i < used.Count; i++) mesh.SetTriangles(triangles[used[i]], i, false);
            mesh.RecalculateBounds();
            mesh.RecalculateTangents();
            usedSlots = used.ToArray();
            return mesh;
        }

        private List<int> Slot(int slot)
        {
            while (triangles.Count <= slot) triangles.Add(new List<int>());
            return triangles[slot];
        }

        // World-meter UVs projected on the face's dominant axis, so tiling textures can be dropped in later.
        private static Vector2 PlanarUv(Vector3 p, Vector3 n)
        {
            float ax = Mathf.Abs(n.x), ay = Mathf.Abs(n.y), az = Mathf.Abs(n.z);
            if (ay >= ax && ay >= az) return new Vector2(p.x, p.z);
            if (ax >= az) return new Vector2(p.z, p.y);
            return new Vector2(p.x, p.y);
        }
    }
}

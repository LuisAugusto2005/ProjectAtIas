using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Random = System.Random;

namespace Atlas.EditorTools.Mesopotamia
{
    /// <summary>
    /// Monta meshes low poly com faces chapadas. Ordem dos quads: horário visto de fora
    /// (baixo-esquerda, cima-esquerda, cima-direita, baixo-direita). O ALFA da cor é o peso do vento
    /// usado pelo shader "Vertex Color Lit (Wind)". UV = metros / UvTile (box mapping), para os tijolos.
    /// </summary>
    internal sealed class MeshBuilder
    {
        private readonly List<Vector3> vertices = new List<Vector3>();
        private readonly List<Vector3> normals = new List<Vector3>();
        private readonly List<Color> colors = new List<Color>();
        private readonly List<Vector2> uvs = new List<Vector2>();
        private readonly List<int> triangles = new List<int>();

        public float UvTile = 2f;

        private static readonly bool Linear = PlayerSettings.colorSpace == ColorSpace.Linear;

        // Cores do mesh não passam por conversão de espaço de cor, então convertemos aqui
        public static Color Col(float r, float g, float b, float sway = 0f)
        {
            var c = new Color(r, g, b);
            if (Linear) c = c.linear;
            c.a = sway;
            return c;
        }

        public static Color WithSway(Color c, float sway)
        {
            c.a = sway;
            return c;
        }

        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color color) => Quad(a, b, c, d, color, color, color, color);

        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color ca, Color cb, Color cc, Color cd)
        {
            Vector3 n = Vector3.Cross(b - a, c - a);
            if (n.sqrMagnitude < 1e-12f) n = Vector3.Cross(c - a, d - a);
            if (n.sqrMagnitude < 1e-12f) return;
            n.Normalize();
            Vector3 right = d - a;
            if (right.sqrMagnitude < 1e-10f) right = c - b;
            right.Normalize();
            Vector3 up = Vector3.Cross(right, n);

            int i = vertices.Count;
            AddVertex(a, n, ca, right, up);
            AddVertex(b, n, cb, right, up);
            AddVertex(c, n, cc, right, up);
            AddVertex(d, n, cd, right, up);
            triangles.Add(i); triangles.Add(i + 1); triangles.Add(i + 2);
            triangles.Add(i); triangles.Add(i + 2); triangles.Add(i + 3);
        }

        /// <summary>Quad que vira a frente para o lado de "outward" (útil em tubos e tornos)</summary>
        public void QuadFacing(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 outward, Color ca, Color cb, Color cc, Color cd)
        {
            if (Vector3.Dot(Vector3.Cross(b - a, c - a), outward) >= 0f) Quad(a, b, c, d, ca, cb, cc, cd);
            else Quad(a, d, c, b, ca, cd, cc, cb);
        }

        public void Tri(Vector3 a, Vector3 b, Vector3 c, Color color)
        {
            Vector3 n = Vector3.Cross(b - a, c - a);
            if (n.sqrMagnitude < 1e-12f) return;
            n.Normalize();
            Vector3 right = (c - a).normalized;
            Vector3 up = Vector3.Cross(right, n);
            int i = vertices.Count;
            AddVertex(a, n, color, right, up);
            AddVertex(b, n, color, right, up);
            AddVertex(c, n, color, right, up);
            triangles.Add(i); triangles.Add(i + 1); triangles.Add(i + 2);
        }

        public void Box(Vector3 center, Vector3 size, Quaternion rotation, Color color)
        {
            Vector3 h = size * 0.5f;
            AddFace(Vector3.right, Vector3.up);
            AddFace(Vector3.left, Vector3.up);
            AddFace(Vector3.forward, Vector3.up);
            AddFace(Vector3.back, Vector3.up);
            AddFace(Vector3.up, Vector3.forward);
            AddFace(Vector3.down, Vector3.forward);

            void AddFace(Vector3 n, Vector3 u)
            {
                Vector3 r = Vector3.Cross(n, u);
                float hn = Mathf.Abs(Vector3.Dot(h, n)), hr = Mathf.Abs(Vector3.Dot(h, r)), hu = Mathf.Abs(Vector3.Dot(h, u));
                Vector3 P(float sr, float su) => center + rotation * (n * hn + r * (sr * hr) + u * (su * hu));
                Quad(P(-1, -1), P(-1, 1), P(1, 1), P(1, -1), color);
            }
        }

        public void Box(Vector3 center, Vector3 size, Color color) => Box(center, size, Quaternion.identity, color);

        /// <summary>Caixa com as paredes inclinadas para dentro (como os andares do zigurate)</summary>
        public void Frustum(Vector3 baseCenter, float width, float depth, float height, float inset, Color color) =>
            Frustum(baseCenter, width, depth, height, inset, inset, color);

        public void Frustum(Vector3 baseCenter, float width, float depth, float height, float insetX, float insetZ, Color color)
        {
            float w = width * 0.5f, d = depth * 0.5f, tw = w - insetX, td = d - insetZ;
            Vector3 b0 = baseCenter + new Vector3(-w, 0, -d), b1 = baseCenter + new Vector3(w, 0, -d);
            Vector3 b2 = baseCenter + new Vector3(w, 0, d), b3 = baseCenter + new Vector3(-w, 0, d);
            Vector3 t0 = baseCenter + new Vector3(-tw, height, -td), t1 = baseCenter + new Vector3(tw, height, -td);
            Vector3 t2 = baseCenter + new Vector3(tw, height, td), t3 = baseCenter + new Vector3(-tw, height, td);
            Quad(b0, t0, t1, b1, color);
            Quad(b1, t1, t2, b2, color);
            Quad(b2, t2, t3, b3, color);
            Quad(b3, t3, t0, b0, color);
            Quad(t0, t3, t2, t1, color);
        }

        /// <summary>Tubo de faces chapadas passando pelos pontos (troncos, pilares de junco...)</summary>
        public void Tube(IList<Vector3> points, IList<float> radii, IList<Color> ringColors, int sides)
        {
            int count = points.Count;
            var rings = new Vector3[count][];
            Vector3 reference = Vector3.forward;
            for (int i = 0; i < count; i++)
            {
                Vector3 tangent = (i < count - 1 ? points[i + 1] - points[i] : points[i] - points[i - 1]).normalized;
                if (Mathf.Abs(Vector3.Dot(tangent, reference)) > 0.95f) reference = Vector3.right;
                Vector3 x = Vector3.Cross(tangent, reference).normalized;
                Vector3 y = Vector3.Cross(tangent, x);
                rings[i] = new Vector3[sides];
                for (int j = 0; j < sides; j++)
                {
                    float angle = j * Mathf.PI * 2f / sides;
                    rings[i][j] = points[i] + (x * Mathf.Cos(angle) + y * Mathf.Sin(angle)) * radii[i];
                }
            }

            for (int i = 0; i < count - 1; i++)
            for (int j = 0; j < sides; j++)
            {
                int k = (j + 1) % sides;
                Vector3 mid = (rings[i][j] + rings[i][k] + rings[i + 1][j] + rings[i + 1][k]) * 0.25f;
                Vector3 axis = (points[i] + points[i + 1]) * 0.5f;
                QuadFacing(rings[i][j], rings[i + 1][j], rings[i + 1][k], rings[i][k], mid - axis,
                    ringColors[i], ringColors[i + 1], ringColors[i + 1], ringColors[i]);
            }
        }

        /// <summary>Superfície de revolução em torno do eixo Y (potes, barco redondo...). profile = (raio, altura)</summary>
        public void Lathe(Vector3 center, IList<Vector2> profile, IList<Color> profileColors, int segments)
        {
            for (int k = 0; k < profile.Count - 1; k++)
            for (int j = 0; j < segments; j++)
            {
                float a0 = j * Mathf.PI * 2f / segments, a1 = (j + 1) * Mathf.PI * 2f / segments;
                Vector3 P(Vector2 p, float a) => center + new Vector3(Mathf.Cos(a) * p.x, p.y, Mathf.Sin(a) * p.x);
                Vector3 outward = new Vector3(Mathf.Cos((a0 + a1) * 0.5f), 0f, Mathf.Sin((a0 + a1) * 0.5f));
                QuadFacing(P(profile[k], a0), P(profile[k + 1], a0), P(profile[k + 1], a1), P(profile[k], a1), outward,
                    profileColors[k], profileColors[k + 1], profileColors[k + 1], profileColors[k]);
            }
        }

        public void Octahedron(Vector3 center, float radius, Color color)
        {
            Vector3 top = center + Vector3.up * radius, bottom = center - Vector3.up * radius;
            Vector3[] ring = { center + Vector3.right * radius, center + Vector3.forward * radius, center + Vector3.left * radius, center + Vector3.back * radius };
            for (int i = 0; i < 4; i++)
            {
                Vector3 a = ring[i], b = ring[(i + 1) % 4];
                Tri(top, b, a, color);
                Tri(bottom, a, b, color);
            }
        }

        /// <summary>Coluna redonda com UV enrolado em volta (u = metros ao redor, v = metros de altura)</summary>
        public void Cylinder(Vector3 baseCenter, float radius, float height, int sides, Color color)
        {
            for (int j = 0; j < sides; j++)
            {
                float a0 = j * Mathf.PI * 2f / sides, a1 = (j + 1) * Mathf.PI * 2f / sides;
                Vector3 r0 = new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0)) * radius, r1 = new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1)) * radius;
                Vector3 b0 = baseCenter + r0, b1 = baseCenter + r1, t0 = b0 + Vector3.up * height, t1 = b1 + Vector3.up * height;
                float u0 = a0 * radius / UvTile, u1 = a1 * radius / UvTile, v1 = height / UvTile;
                // ordem horária vista de fora: base(a1), topo(a1), topo(a0), base(a0)
                Vector3 n = ((r0 + r1) * 0.5f).normalized;
                int i = vertices.Count;
                void V(Vector3 p, float u, float v) { vertices.Add(p); normals.Add(n); colors.Add(color); uvs.Add(new Vector2(u, v)); }
                V(b1, u1, 0f); V(t1, u1, v1); V(t0, u0, v1); V(b0, u0, 0f);
                if (Vector3.Dot(Vector3.Cross(t1 - b1, t0 - b1), n) >= 0f) triangles.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
                else triangles.AddRange(new[] { i, i + 2, i + 1, i, i + 3, i + 2 });
            }
        }

        /// <summary>Copies another builder's faces in, moved through <paramref name="transform"/>.</summary>
        public void Append(MeshBuilder other, Matrix4x4 transform)
        {
            int start = vertices.Count;
            for (int i = 0; i < other.vertices.Count; i++)
            {
                vertices.Add(transform.MultiplyPoint3x4(other.vertices[i]));
                normals.Add(transform.MultiplyVector(other.normals[i]).normalized);
                colors.Add(other.colors[i]);
                uvs.Add(other.uvs[i]);
            }
            foreach (int t in other.triangles) triangles.Add(start + t);
        }

        public Mesh ToMesh(string name, bool tangents = false)
        {
            var mesh = new Mesh { name = name };
            mesh.indexFormat = vertices.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetColors(colors);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            if (tangents) mesh.RecalculateTangents();
            return mesh;
        }

        private void AddVertex(Vector3 p, Vector3 n, Color c, Vector3 right, Vector3 up)
        {
            vertices.Add(p);
            normals.Add(n);
            colors.Add(c);
            uvs.Add(new Vector2(Vector3.Dot(p, right), Vector3.Dot(p, up)) / UvTile);
        }
    }

    /// <summary>Geradores dos modelos que não existem nos pacotes de assets</summary>
    internal static class MesopotamiaMeshes
    {
        private static float Range(Random rng, float min, float max) => min + (float)rng.NextDouble() * (max - min);

        private static Color Vary(Random rng, Color c, float amount)
        {
            float k = 1f + Range(rng, -amount, amount);
            return new Color(c.r * k, c.g * k, c.b * k, c.a);
        }

        // ---------------------------------------------------------------- Tamareira

        public static Mesh DatePalm(int seed, float height)
        {
            var rng = new Random(seed);
            var mb = new MeshBuilder();

            // Tronco levemente curvado, com anéis claros/escuros (as cicatrizes das folhas antigas)
            const int segments = 10;
            float yaw = Range(rng, 0f, Mathf.PI * 2f);
            Vector3 leanDir = new Vector3(Mathf.Cos(yaw), 0f, Mathf.Sin(yaw));
            float lean = Range(rng, 0.3f, 1.4f);
            var points = new List<Vector3>();
            var radii = new List<float>();
            var ringColors = new List<Color>();
            Color barkA = MeshBuilder.Col(0.43f, 0.34f, 0.24f), barkB = MeshBuilder.Col(0.32f, 0.25f, 0.18f);
            for (int i = 0; i <= segments; i++)
            {
                float s = (float)i / segments;
                points.Add(Vector3.up * (height * s) + leanDir * (lean * s * s));
                radii.Add(s < 0.06f ? 0.36f : Mathf.Lerp(0.27f, 0.17f, s));
                ringColors.Add(MeshBuilder.WithSway(i % 2 == 0 ? barkA : barkB, s * s * 0.25f));
            }
            mb.Tube(points, radii, ringColors, 7);
            Vector3 top = points[segments];

            // Folhas (palmas) arqueadas, com borda serrilhada imitando os folíolos
            int fronds = rng.Next(16, 21);
            for (int f = 0; f < fronds; f++)
            {
                float angle = f * Mathf.PI * 2f / fronds + Range(rng, -0.12f, 0.12f);
                float pitch = Range(rng, 0.25f, 1.1f);
                float length = Range(rng, 2.6f, 3.7f);
                float droop = Range(rng, 0.17f, 0.3f);
                Color baseColor = Vary(rng, MeshBuilder.Col(0.24f, 0.4f, 0.15f), 0.12f);
                Color tipColor = Vary(rng, MeshBuilder.Col(0.4f, 0.52f, 0.22f), 0.1f);
                Frond(mb, top, angle, pitch, length, droop, 0.55f, baseColor, tipColor, 0.55f);
            }

            // Folhas secas penduradas embaixo da coroa
            for (int f = 0; f < 6; f++)
            {
                float angle = Range(rng, 0f, Mathf.PI * 2f);
                Color dead = Vary(rng, MeshBuilder.Col(0.48f, 0.38f, 0.23f), 0.1f);
                Frond(mb, top - Vector3.up * 0.25f, angle, Range(rng, -1.2f, -0.8f), Range(rng, 1.5f, 2.1f), 0.05f, 0.35f, dead, dead, 0.35f);
            }

            // Cachos de tâmaras
            Color date = MeshBuilder.Col(0.72f, 0.38f, 0.1f, 0.35f);
            for (int c = 0; c < 3; c++)
            {
                float angle = c * 2.1f + Range(rng, 0f, 0.6f);
                Vector3 clusterCenter = top + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * 0.4f - Vector3.up * 0.45f;
                for (int d = 0; d < 9; d++)
                {
                    Vector3 offset = new Vector3(Range(rng, -0.13f, 0.13f), Range(rng, -0.25f, 0.1f), Range(rng, -0.13f, 0.13f));
                    mb.Octahedron(clusterCenter + offset, 0.06f, date);
                }
            }
            return mb.ToMesh("Date Palm " + seed);
        }

        private static void Frond(MeshBuilder mb, Vector3 origin, float angle, float pitch, float length, float droop, float maxWidth,
            Color baseColor, Color tipColor, float baseSway)
        {
            const int steps = 8;
            Vector3 dir = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
            Vector3 side = Vector3.Cross(Vector3.up, dir).normalized;
            var spine = new Vector3[steps + 1];
            var left = new Vector3[steps + 1];
            var right = new Vector3[steps + 1];
            var cols = new Color[steps + 1];
            for (int k = 0; k <= steps; k++)
            {
                float s = (float)k / steps;
                float along = length * s;
                spine[k] = origin + dir * (along * Mathf.Cos(pitch)) + Vector3.up * (along * Mathf.Sin(pitch) - droop * along * along);
                float width = maxWidth * Mathf.Sin(Mathf.PI * Mathf.Min(1f, s * 1.08f)) * (k % 2 == 0 ? 1f : 0.6f);
                left[k] = spine[k] + side * width - Vector3.up * (width * 0.3f);
                right[k] = spine[k] - side * width - Vector3.up * (width * 0.3f);
                cols[k] = MeshBuilder.WithSway(Color.Lerp(baseColor, tipColor, s), baseSway + (1f - baseSway) * s);
            }
            for (int k = 0; k < steps; k++)
            {
                mb.Quad(spine[k], spine[k + 1], left[k + 1], left[k], cols[k], cols[k + 1], cols[k + 1], cols[k]);
                mb.Quad(spine[k], right[k], right[k + 1], spine[k + 1], cols[k], cols[k], cols[k + 1], cols[k + 1]);
            }
        }

        // ---------------------------------------------------------------- Junco

        public static Mesh ReedClump(int seed)
        {
            var rng = new Random(seed);
            var mb = new MeshBuilder();
            int blades = rng.Next(20, 30);
            Color low = MeshBuilder.Col(0.33f, 0.41f, 0.19f), high = MeshBuilder.Col(0.62f, 0.6f, 0.37f);
            Color plume = MeshBuilder.Col(0.52f, 0.42f, 0.3f, 1f);
            for (int b = 0; b < blades; b++)
            {
                float r = Range(rng, 0f, 0.45f), a = Range(rng, 0f, Mathf.PI * 2f);
                Vector3 basePos = new Vector3(Mathf.Cos(a) * r, -0.15f, Mathf.Sin(a) * r);
                float height = Range(rng, 1.3f, 2.6f);
                Vector3 lean = new Vector3(Range(rng, -0.35f, 0.35f), 0f, Range(rng, -0.35f, 0.35f));
                float facing = Range(rng, 0f, Mathf.PI);
                Vector3 side = new Vector3(Mathf.Cos(facing), 0f, Mathf.Sin(facing)) * 0.03f;

                Vector3 prev = basePos;
                for (int s = 1; s <= 3; s++)
                {
                    float t0 = (s - 1) / 3f, t1 = s / 3f;
                    Vector3 next = basePos + Vector3.up * (height * t1) + lean * (t1 * t1);
                    float w0 = 1f - t0 * 0.8f, w1 = 1f - t1 * 0.8f;
                    Color c0 = MeshBuilder.WithSway(Color.Lerp(low, high, t0), Mathf.Pow(t0, 1.5f)), c1 = MeshBuilder.WithSway(Color.Lerp(low, high, t1), Mathf.Pow(t1, 1.5f));
                    mb.Quad(prev - side * w0, next - side * w1, next + side * w1, prev + side * w0, c0, c1, c1, c0);
                    prev = next;
                }

                if (rng.NextDouble() < 0.35)
                {
                    Vector3 tip = prev + lean * 0.15f + Vector3.up * 0.35f;
                    mb.Quad(prev - side * 2.5f, tip - side, tip + side, prev + side * 2.5f, plume);
                }
            }
            return mb.ToMesh("Reed Clump " + seed);
        }

        // ---------------------------------------------------------------- Campo de cevada

        /// <summary>Um mesh por campo com fileiras de tufos. groundY(x, z) devolve a altura do terreno no mundo.</summary>
        public static Mesh BarleyField(Rect area, Vector3 origin, bool ripe, int seed, Func<float, float, float> groundY)
        {
            var rng = new Random(seed);
            var mb = new MeshBuilder();
            bool rowsAlongZ = area.height >= area.width;
            float rowSpacing = 0.55f, tuftSpacing = 0.32f, margin = 0.4f;
            float across = rowsAlongZ ? area.width : area.height, along = rowsAlongZ ? area.height : area.width;

            Color stem = ripe ? MeshBuilder.Col(0.74f, 0.63f, 0.33f) : MeshBuilder.Col(0.38f, 0.52f, 0.2f);
            Color tip = ripe ? MeshBuilder.Col(0.86f, 0.75f, 0.42f) : MeshBuilder.Col(0.52f, 0.62f, 0.27f);
            Color ear = ripe ? MeshBuilder.Col(0.7f, 0.55f, 0.27f, 0.7f) : MeshBuilder.Col(0.45f, 0.57f, 0.24f, 0.7f);

            for (float r = margin; r <= across - margin; r += rowSpacing)
            for (float l = margin; l <= along - margin; l += tuftSpacing)
            {
                float jr = r + Range(rng, -0.08f, 0.08f), jl = l + Range(rng, -0.08f, 0.08f);
                float x = area.xMin + (rowsAlongZ ? jr : jl), z = area.yMin + (rowsAlongZ ? jl : jr);
                Vector3 basePos = new Vector3(x, groundY(x, z) - 0.05f, z) - origin;
                float patch = Mathf.PerlinNoise(x * 0.15f + seed, z * 0.15f);
                for (int b = 0; b < 3; b++)
                {
                    float height = Range(rng, 0.6f, 0.95f) * (0.8f + 0.35f * patch);
                    float facing = b * 1.05f + Range(rng, -0.3f, 0.3f);
                    Vector3 side = new Vector3(Mathf.Cos(facing), 0f, Mathf.Sin(facing)) * 0.03f;
                    Vector3 lean = new Vector3(Range(rng, -0.12f, 0.12f), 0f, Range(rng, -0.12f, 0.12f));
                    Vector3 mid = basePos + Vector3.up * (height * 0.65f) + lean * 0.4f;
                    Vector3 top = basePos + Vector3.up * height + lean;
                    Color c0 = MeshBuilder.WithSway(Vary(rng, stem, 0.08f), 0f), c1 = MeshBuilder.WithSway(tip, 0.4f);
                    mb.Quad(basePos - side, mid - side * 0.7f, mid + side * 0.7f, basePos + side, c0, c1, c1, c0);
                    mb.Quad(mid - side * 1.4f, top - side * 0.6f, top + side * 0.6f, mid + side * 1.4f, ear); // espiga
                }
            }
            return mb.ToMesh("Barley Field " + seed);
        }

        // ---------------------------------------------------------------- Barcos

        /// <summary>Quffa: barco redondo de junco trançado vedado com betume</summary>
        public static Mesh Quffa()
        {
            var mb = new MeshBuilder();
            Color bitumen = MeshBuilder.Col(0.13f, 0.1f, 0.08f), rim = MeshBuilder.Col(0.66f, 0.56f, 0.36f), floor = MeshBuilder.Col(0.5f, 0.42f, 0.28f);
            Vector2[] profile =
            {
                new Vector2(0f, 0.02f), new Vector2(0.9f, 0.02f), new Vector2(1.25f, 0.12f), new Vector2(1.45f, 0.35f), new Vector2(1.5f, 0.6f),
                new Vector2(1.5f, 0.66f), new Vector2(1.38f, 0.66f), new Vector2(1.36f, 0.6f), new Vector2(1.32f, 0.35f), new Vector2(1.12f, 0.16f), new Vector2(0f, 0.12f)
            };
            Color[] cols = { bitumen, bitumen, bitumen, bitumen, bitumen, rim, rim, bitumen, bitumen, floor, floor };
            mb.Lathe(Vector3.zero, profile, cols, 20);
            Color sack = MeshBuilder.Col(0.78f, 0.72f, 0.58f);
            mb.Box(new Vector3(0.3f, 0.32f, 0.1f), new Vector3(0.6f, 0.4f, 0.45f), Quaternion.Euler(0f, 20f, 0f), sack);
            mb.Box(new Vector3(-0.35f, 0.3f, -0.2f), new Vector3(0.5f, 0.35f, 0.4f), Quaternion.Euler(0f, -35f, 8f), sack);
            return mb.ToMesh("Quffa");
        }

        /// <summary>Barco comprido de junco com as pontas viradas para cima, comprimento no eixo Z</summary>
        public static Mesh ReedBoat()
        {
            var mb = new MeshBuilder();
            Color hull = MeshBuilder.Col(0.15f, 0.12f, 0.09f), inner = MeshBuilder.Col(0.42f, 0.35f, 0.24f);
            const int sections = 14;
            const float length = 6.5f;
            Vector3[] Section(float s)
            {
                float body = Mathf.Sin(Mathf.PI * s);
                float halfWidth = 0.5f * Mathf.Pow(body, 0.7f);
                float depth = 0.38f * Mathf.Pow(body, 0.5f);
                float rise = 0.75f * Mathf.Pow(Mathf.Abs(2f * s - 1f), 3f);
                float z = (s - 0.5f) * length;
                float gunwale = rise + 0.38f;
                float keel = gunwale - depth;
                return new[]
                {
                    new Vector3(-halfWidth, gunwale, z), new Vector3(-halfWidth * 0.75f, keel + depth * 0.25f, z), new Vector3(0f, keel, z),
                    new Vector3(halfWidth * 0.75f, keel + depth * 0.25f, z), new Vector3(halfWidth, gunwale, z)
                };
            }
            for (int i = 0; i < sections; i++)
            {
                Vector3[] a = Section((float)i / sections), b = Section((float)(i + 1) / sections);
                for (int j = 0; j < 4; j++)
                {
                    Vector3 mid = (a[j] + a[j + 1]) * 0.5f;
                    mb.QuadFacing(a[j], b[j], b[j + 1], a[j + 1], new Vector3(mid.x, -0.3f, 0f), hull, hull, hull, hull);
                }
            }
            mb.Box(new Vector3(0.15f, 0.3f, 0.2f), new Vector3(0.06f, 0.06f, 4.2f), Quaternion.Euler(4f, 0f, 0f), inner); // vara
            return mb.ToMesh("Reed Boat");
        }

        // ---------------------------------------------------------------- Casa de junco (mudhif)

        /// <summary>Túnel de arcos de junco com fachada em treliça; a porta fica em -Z</summary>
        public static Mesh Mudhif()
        {
            var mb = new MeshBuilder();
            const float width = 6f, length = 13f, height = 5f;
            const int slices = 26, archPoints = 16;
            Color straw = MeshBuilder.Col(0.78f, 0.68f, 0.45f), rib = MeshBuilder.Col(0.6f, 0.5f, 0.32f), lattice = MeshBuilder.Col(0.52f, 0.43f, 0.28f);

            float ArchY(float x) => height * Mathf.Pow(Mathf.Max(0f, 1f - Mathf.Pow(x / (width * 0.5f), 2f)), 0.6f);

            Vector3 ArchPoint(int k, int slice)
            {
                float x = -width * 0.5f + width * k / archPoints;
                float bulge = slice % 2 == 0 ? 1.04f : 1f; // feixes (costelas) um pouco saltados
                return new Vector3(x * bulge, ArchY(x) * bulge, -length * 0.5f + length * slice / slices);
            }

            for (int s = 0; s < slices; s++)
            for (int k = 0; k < archPoints; k++)
            {
                Color c = s % 2 == 0 ? rib : straw;
                Vector3 a = ArchPoint(k, s), b = ArchPoint(k, s + 1), cc = ArchPoint(k + 1, s + 1), d = ArchPoint(k + 1, s);
                Vector3 mid = (a + cc) * 0.5f;
                mb.QuadFacing(a, b, cc, d, new Vector3(mid.x, mid.y + 0.5f, 0f), c, c, c, c);
            }

            // Fachadas em treliça (a da frente com porta)
            const float cell = 0.25f;
            for (int face = 0; face < 2; face++)
            {
                float z = face == 0 ? -length * 0.5f : length * 0.5f;
                for (float x = -width * 0.5f; x < width * 0.5f; x += cell)
                for (float y = 0f; y < height; y += cell)
                {
                    float cx = x + cell * 0.5f, cy = y + cell * 0.5f;
                    if (cy > ArchY(cx)) continue;
                    if (face == 0 && Mathf.Abs(cx) < 0.8f && cy < 2.4f) continue;
                    bool dark = (Mathf.FloorToInt((x + 10f) / cell) + Mathf.FloorToInt(y / cell)) % 2 == 0;
                    Color c = dark ? lattice : straw;
                    Vector3 p0 = new Vector3(x, y, z), p1 = new Vector3(x, y + cell, z), p2 = new Vector3(x + cell, y + cell, z), p3 = new Vector3(x + cell, y, z);
                    if (face == 0) mb.Quad(p0, p1, p2, p3, c);
                    else mb.Quad(p3, p2, p1, p0, c);
                }
            }

            // Os dois pilares de junco da entrada
            for (int side = -1; side <= 1; side += 2)
            {
                var pts = new List<Vector3>();
                var radii = new List<float>();
                var cols = new List<Color>();
                for (int i = 0; i <= 8; i++)
                {
                    float t = i / 8f;
                    pts.Add(new Vector3(side * (width * 0.5f + 0.35f), height * 1.25f * t, -length * 0.5f - 0.2f));
                    radii.Add(Mathf.Lerp(0.55f, 0.12f, t * t));
                    cols.Add(i % 2 == 0 ? rib : straw);
                }
                mb.Tube(pts, radii, cols, 8);
            }
            return mb.ToMesh("Mudhif");
        }

        // ---------------------------------------------------------------- Objetos menores

        public static Mesh Jar(int variant)
        {
            var mb = new MeshBuilder();
            Color clay = variant == 0 ? MeshBuilder.Col(0.7f, 0.42f, 0.26f) : MeshBuilder.Col(0.76f, 0.6f, 0.42f);
            Vector2[] profile = variant == 0
                ? new[] { new Vector2(0f, 0f), new Vector2(0.15f, 0f), new Vector2(0.24f, 0.12f), new Vector2(0.27f, 0.32f), new Vector2(0.2f, 0.52f), new Vector2(0.1f, 0.6f), new Vector2(0.12f, 0.68f), new Vector2(0.09f, 0.68f), new Vector2(0f, 0.3f) }
                : new[] { new Vector2(0f, 0f), new Vector2(0.2f, 0f), new Vector2(0.32f, 0.1f), new Vector2(0.34f, 0.22f), new Vector2(0.24f, 0.34f), new Vector2(0.2f, 0.38f), new Vector2(0.17f, 0.38f), new Vector2(0f, 0.15f) };
            var cols = new Color[profile.Length];
            for (int i = 0; i < cols.Length; i++) cols[i] = clay;
            mb.Lathe(Vector3.zero, profile, cols, 12);
            return mb.ToMesh("Jar " + variant);
        }

        /// <summary>Banco e mesa baixa do escriba, com tábuas de argila</summary>
        /// <summary>
        /// A mesa do Escriba. Era de 1,6 m e sumia ao lado do NPC: a linha A começa nela, e o jogador
        /// precisa reconhecê-la de longe como o lugar onde a argila é entregue. Agora tem 2,4 m de
        /// frente e 1,1 m de profundidade, com as tábuas espalhadas pelo tampo inteiro.
        /// </summary>
        public static Mesh ScribeDesk(int seed)
        {
            var rng = new Random(seed);
            var mb = new MeshBuilder();
            Color wood = MeshBuilder.Col(0.5f, 0.38f, 0.25f), clay = MeshBuilder.Col(0.67f, 0.56f, 0.41f), wetClay = MeshBuilder.Col(0.5f, 0.41f, 0.3f);
            mb.Box(new Vector3(0f, 0.24f, -0.78f), new Vector3(2.4f, 0.48f, 0.6f), wood);
            mb.Box(new Vector3(0f, 0.22f, 0.2f), new Vector3(2f, 0.44f, 1.1f), wood);
            for (int i = 0; i < 14; i++)
            {
                Vector3 p = new Vector3(Range(rng, -0.85f, 0.85f), 0.455f + (i % 3) * 0.027f, Range(rng, -0.25f, 0.62f));
                mb.Box(p, new Vector3(0.1f, 0.025f, 0.14f), Quaternion.Euler(0f, Range(rng, -40f, 40f), 0f), i == 0 ? wetClay : clay);
            }
            // pilha de tábuas no chão, encostada na quina
            for (int i = 0; i < 6; i++)
                mb.Box(new Vector3(1.3f, 0.0125f + i * 0.026f, 0.7f), new Vector3(0.11f, 0.025f, 0.15f), Quaternion.Euler(0f, Range(rng, -15f, 15f), 0f), clay);
            return mb.ToMesh("Scribe Desk");
        }

        /// <summary>Shaduf: postes, viga basculante, balde e contrapeso. A ponta com o balde aponta para +Z</summary>
        public static Mesh Shaduf()
        {
            var mb = new MeshBuilder();
            Color wood = MeshBuilder.Col(0.47f, 0.36f, 0.24f), mud = MeshBuilder.Col(0.45f, 0.37f, 0.27f), rope = MeshBuilder.Col(0.62f, 0.54f, 0.38f);
            mb.Box(new Vector3(-0.4f, 1.3f, 0f), new Vector3(0.16f, 2.7f, 0.16f), wood);
            mb.Box(new Vector3(0.4f, 1.3f, 0f), new Vector3(0.16f, 2.7f, 0.16f), wood);
            mb.Box(new Vector3(0f, 2.55f, 0f), new Vector3(1f, 0.14f, 0.14f), wood);

            Vector3 pivot = new Vector3(0f, 2.68f, 0f);
            Quaternion tilt = Quaternion.Euler(18f, 0f, 0f); // ponta do balde mais baixa
            Vector3 longEnd = pivot + tilt * Vector3.forward * 3.6f;
            Vector3 shortEnd = pivot + tilt * Vector3.back * 1.6f;
            mb.Box((longEnd + shortEnd) * 0.5f, new Vector3(0.12f, 0.12f, 5.2f), tilt, wood);
            mb.Box(shortEnd + Vector3.down * 0.1f, new Vector3(0.5f, 0.42f, 0.5f), Quaternion.Euler(0f, 20f, 0f), mud); // contrapeso de barro
            mb.Box(longEnd + Vector3.down * 0.8f, new Vector3(0.03f, 1.6f, 0.03f), rope);
            Vector2[] bucket = { new Vector2(0f, 0f), new Vector2(0.16f, 0f), new Vector2(0.2f, 0.3f), new Vector2(0.17f, 0.3f), new Vector2(0f, 0.05f) };
            mb.Lathe(longEnd + Vector3.down * 1.9f, bucket, new[] { rope, rope, rope, rope, rope }, 8);
            return mb.ToMesh("Shaduf");
        }

        /// <summary>Plataforma de tábuas sobre postes. Comprimento em +Z a partir da origem; postes descem até postDepth</summary>
        public static Mesh Planks(int seed, float length, float width, float postDepth, bool rails)
        {
            var rng = new Random(seed);
            var mb = new MeshBuilder();
            Color wood = MeshBuilder.Col(0.46f, 0.36f, 0.26f), post = MeshBuilder.Col(0.33f, 0.26f, 0.19f);
            for (float z = 0.14f; z < length; z += 0.29f)
                mb.Box(new Vector3(Range(rng, -0.04f, 0.04f), -0.05f, z), new Vector3(width, 0.08f, 0.26f), Quaternion.Euler(0f, Range(rng, -1.5f, 1.5f), 0f), Vary(rng, wood, 0.12f));
            mb.Box(new Vector3(-width * 0.4f, -0.15f, length * 0.5f), new Vector3(0.14f, 0.12f, length), post);
            mb.Box(new Vector3(width * 0.4f, -0.15f, length * 0.5f), new Vector3(0.14f, 0.12f, length), post);
            for (float z = 0.3f; z < length; z += 2f)
            for (int side = -1; side <= 1; side += 2)
            {
                float top = rails ? 1f : 0f;
                mb.Box(new Vector3(side * (width * 0.5f + 0.05f), (top - postDepth) * 0.5f, z), new Vector3(0.16f, postDepth + top, 0.16f), post);
            }
            if (rails)
                for (int side = -1; side <= 1; side += 2)
                    mb.Box(new Vector3(side * (width * 0.5f + 0.05f), 0.95f, length * 0.5f), new Vector3(0.1f, 0.08f, length), wood);
            return mb.ToMesh("Planks " + seed);
        }

        /// <summary>Barraca de feira: postes, cobertura de tecido e mesa com mercadorias. A frente (mesa) fica em +Z</summary>
        public static Mesh MarketStall(int seed)
        {
            var rng = new Random(seed);
            var mb = new MeshBuilder();
            Color wood = MeshBuilder.Col(0.45f, 0.34f, 0.23f);
            Color[] fabrics = { MeshBuilder.Col(0.62f, 0.22f, 0.16f), MeshBuilder.Col(0.8f, 0.6f, 0.25f), MeshBuilder.Col(0.85f, 0.8f, 0.68f), MeshBuilder.Col(0.33f, 0.36f, 0.48f) };
            Color fabric = fabrics[seed % fabrics.Length];

            const float halfW = 1.3f, front = 0.9f, back = -0.9f, frontH = 2.3f, backH = 1.9f;
            foreach (var p in new[] { new Vector3(-halfW, 0, front), new Vector3(halfW, 0, front), new Vector3(-halfW, 0, back), new Vector3(halfW, 0, back) })
            {
                float h = p.z > 0 ? frontH : backH;
                mb.Box(p + Vector3.up * (h * 0.5f), new Vector3(0.09f, h, 0.09f), wood);
            }

            // Cobertura inclinada com a borda da frente recortada em pontas
            Vector3 fl = new Vector3(-halfW - 0.15f, frontH, front + 0.2f), fr = new Vector3(halfW + 0.15f, frontH, front + 0.2f);
            Vector3 bl = new Vector3(-halfW - 0.15f, backH, back - 0.15f), br = new Vector3(halfW + 0.15f, backH, back - 0.15f);
            Color clothSway = MeshBuilder.WithSway(fabric, 0.12f);
            mb.Quad(bl, fl, fr, br, clothSway);
            const int flaps = 6;
            for (int i = 0; i < flaps; i++)
            {
                Vector3 a = Vector3.Lerp(fl, fr, (float)i / flaps), b = Vector3.Lerp(fl, fr, (i + 1f) / flaps);
                mb.Tri(a, b, (a + b) * 0.5f + Vector3.down * 0.25f, MeshBuilder.WithSway(fabric, 0.3f));
            }

            // Mesa e mercadorias
            mb.Box(new Vector3(0f, 0.42f, front - 0.25f), new Vector3(2.3f, 0.08f, 0.75f), wood);
            mb.Box(new Vector3(0f, 0.2f, front - 0.25f), new Vector3(2.1f, 0.4f, 0.6f), MeshBuilder.Col(0.38f, 0.29f, 0.2f));
            Color[] goods = { MeshBuilder.Col(0.7f, 0.42f, 0.26f), MeshBuilder.Col(0.72f, 0.38f, 0.1f), MeshBuilder.Col(0.8f, 0.7f, 0.5f), fabrics[(seed + 1) % fabrics.Length] };
            for (int i = 0; i < 10; i++)
            {
                Vector3 p = new Vector3(Range(rng, -1f, 1f), 0.5f, front - 0.25f + Range(rng, -0.25f, 0.25f));
                int kind = rng.Next(0, 4);
                if (kind == 0)
                {
                    Vector2[] jar = { new Vector2(0f, 0f), new Vector2(0.09f, 0f), new Vector2(0.12f, 0.12f), new Vector2(0.07f, 0.24f), new Vector2(0.08f, 0.28f), new Vector2(0f, 0.2f) };
                    mb.Lathe(p - Vector3.up * 0.04f, jar, new[] { goods[0], goods[0], goods[0], goods[0], goods[0], goods[0] }, 8);
                }
                else if (kind == 1) mb.Octahedron(p + Vector3.up * 0.03f, 0.08f, goods[1]);              // tâmaras / pão
                else if (kind == 2) mb.Box(p + Vector3.up * 0.04f, new Vector3(0.22f, 0.08f, 0.16f), Quaternion.Euler(0f, Range(rng, -30f, 30f), 0f), goods[2]);
                else mb.Box(p + Vector3.up * 0.06f, new Vector3(0.45f, 0.12f, 0.12f), Quaternion.Euler(0f, Range(rng, -20f, 20f), 0f), goods[3]); // rolo de tecido
            }
            return mb.ToMesh("Market Stall " + seed);
        }

        /// <summary>
        /// Casa de tijolo de barro com telhado plano, como as de Uruk: paredes grossas, porta pequena, parapeito no telhado.
        /// As maiores têm pátio interno com cômodos em volta. Monta em "mb" (posição relativa à origem do pedaço do bairro).
        /// doorSide gira a casa em passos de 90 graus (0 = porta em -Z). Devolve o centro do pátio, se tiver.
        /// </summary>
        public static Vector3? CourtyardHouse(MeshBuilder mb, Vector3 center, float width, float depth, float height, int doorSide, Random rng)
        {
            Quaternion rot = Quaternion.Euler(0f, doorSide * 90f, 0f);
            Color c = Color.white;
            void B(float x, float y, float z, float sx, float sy, float sz) => mb.Box(center + rot * new Vector3(x, y, z), new Vector3(sx, sy, sz), rot, c);

            const float t = 0.5f, doorW = 1.3f, doorH = 2.3f;
            float w = width * 0.5f, d = depth * 0.5f;
            float doorX = Range(rng, -w + 1.6f, w - 1.6f);

            B(0f, height * 0.5f, d - t * 0.5f, width, height, t);                    // fundo
            B(-w + t * 0.5f, height * 0.5f, 0f, t, height, depth);                    // lados
            B(w - t * 0.5f, height * 0.5f, 0f, t, height, depth);
            float leftLen = doorX - doorW * 0.5f + w, rightLen = w - (doorX + doorW * 0.5f);   // frente com porta
            B(-w + leftLen * 0.5f, height * 0.5f, -d + t * 0.5f, leftLen, height, t);
            B(w - rightLen * 0.5f, height * 0.5f, -d + t * 0.5f, rightLen, height, t);
            B(doorX, (doorH + height) * 0.5f, -d + t * 0.5f, doorW, height - doorH, t);

            Vector3? courtyard = null;
            const float room = 2.8f;
            if (width >= 8.5f && depth >= 8.5f)
            {
                float cw = width * 0.5f - room, cd = depth * 0.5f - room;
                float innerDoor = Mathf.Clamp(doorX, -cw + 0.8f, cw - 0.8f);
                const float it = 0.35f;
                B(0f, height * 0.5f, cd, cw * 2f, height, it);
                B(-cw, height * 0.5f, 0f, it, height, cd * 2f);
                B(cw, height * 0.5f, 0f, it, height, cd * 2f);
                float l = innerDoor - 0.55f + cw, r = cw - (innerDoor + 0.55f);
                B(-cw + l * 0.5f, height * 0.5f, -cd, l, height, it);
                B(cw - r * 0.5f, height * 0.5f, -cd, r, height, it);
                // telhado só sobre os cômodos, o meio fica aberto
                B(0f, height - 0.125f, -(d + cd) * 0.5f, width, 0.25f, d - cd);
                B(0f, height - 0.125f, (d + cd) * 0.5f, width, 0.25f, d - cd);
                B(-(w + cw) * 0.5f, height - 0.125f, 0f, w - cw, 0.25f, cd * 2f);
                B((w + cw) * 0.5f, height - 0.125f, 0f, w - cw, 0.25f, cd * 2f);
                courtyard = center;
                if (rng.NextDouble() < 0.3) B(0f, height + 1.4f, (d + cd) * 0.5f, width * 0.6f, 2.8f, d - cd); // segundo andar no fundo
            }
            else
            {
                B(0f, height - 0.125f, 0f, width, 0.25f, depth);
                if (rng.NextDouble() < 0.3) B(Range(rng, -w * 0.3f, w * 0.3f), height + 1.4f, d * 0.4f, width * 0.55f, 2.8f, depth * 0.45f);
            }

            // parapeito em volta do telhado
            B(0f, height + 0.22f, -d + 0.15f, width, 0.45f, 0.3f);
            B(0f, height + 0.22f, d - 0.15f, width, 0.45f, 0.3f);
            B(-w + 0.15f, height + 0.22f, 0f, 0.3f, 0.45f, depth);
            B(w - 0.15f, height + 0.22f, 0f, 0.3f, 0.45f, depth);
            return courtyard;
        }

        /// <summary>Braseiro de bronze sobre tripé (o fogo é um objeto separado, com material que brilha)</summary>
        public static Mesh Brazier()
        {
            var mb = new MeshBuilder();
            Color bronze = MeshBuilder.Col(0.42f, 0.27f, 0.13f), coal = MeshBuilder.Col(0.35f, 0.08f, 0.03f);
            for (int i = 0; i < 3; i++)
            {
                float a = i * Mathf.PI * 2f / 3f;
                Vector3 foot = new Vector3(Mathf.Cos(a) * 0.55f, 0f, Mathf.Sin(a) * 0.55f);
                Vector3 top = new Vector3(Mathf.Cos(a) * 0.32f, 1.05f, Mathf.Sin(a) * 0.32f);
                mb.Box((foot + top) * 0.5f, new Vector3(0.07f, (top - foot).magnitude, 0.07f), Quaternion.FromToRotation(Vector3.up, top - foot), bronze);
            }
            Vector2[] bowl = { new Vector2(0f, 0.95f), new Vector2(0.25f, 0.97f), new Vector2(0.5f, 1.12f), new Vector2(0.58f, 1.3f), new Vector2(0.52f, 1.3f), new Vector2(0.44f, 1.16f), new Vector2(0f, 1.12f) };
            mb.Lathe(Vector3.zero, bowl, new[] { bronze, bronze, bronze, bronze, bronze, bronze, bronze }, 14);
            for (int i = 0; i < 9; i++) mb.Octahedron(new Vector3(Mathf.Cos(i * 2.4f) * 0.25f, 1.2f, Mathf.Sin(i * 2.4f) * 0.25f), 0.12f, coal);
            return mb.ToMesh("Brazier");
        }

        /// <summary>Chama simples: octaedros esticados, para o material "brilhante" do fogo</summary>
        public static Mesh Flame()
        {
            var mb = new MeshBuilder();
            mb.Box(new Vector3(0f, 0.35f, 0f), new Vector3(0.45f, 0.7f, 0.45f), Quaternion.Euler(0f, 45f, 0f), Color.white);
            mb.Box(new Vector3(0.05f, 0.6f, 0f), new Vector3(0.25f, 0.6f, 0.25f), Quaternion.Euler(8f, 20f, 5f), Color.white);
            return mb.ToMesh("Flame");
        }

        /// <summary>Pilhas de tijolos de barro secando ao sol + tijolos espalhados no chão</summary>
        public static Mesh BrickYard(int seed)
        {
            var rng = new Random(seed);
            var mb = new MeshBuilder();
            Color brick = MeshBuilder.Col(0.74f, 0.62f, 0.45f), wet = MeshBuilder.Col(0.55f, 0.46f, 0.34f);
            Vector3 size = new Vector3(0.32f, 0.08f, 0.32f);
            for (int stack = 0; stack < 3; stack++)
            {
                Vector3 origin = new Vector3(-3f + stack * 1.8f, 0f, 2.2f);
                for (int y = 0; y < 6 - stack; y++)
                for (int x = 0; x < 3; x++)
                for (int z = 0; z < 3; z++)
                    mb.Box(origin + new Vector3(x * 0.36f, 0.04f + y * 0.085f, z * 0.36f), size, Quaternion.Euler(0f, Range(rng, -3f, 3f), 0f), Vary(rng, brick, 0.08f));
            }
            for (int x = 0; x < 14; x++)
            for (int z = 0; z < 5; z++)
                mb.Box(new Vector3(-3f + x * 0.42f, 0.04f, -1.5f + z * 0.42f), size, Quaternion.Euler(0f, Range(rng, -6f, 6f), 0f), Vary(rng, wet, 0.1f));
            return mb.ToMesh("Brick Yard");
        }
    }
}

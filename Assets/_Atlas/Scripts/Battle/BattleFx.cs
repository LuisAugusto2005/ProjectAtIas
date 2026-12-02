using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Atlas.Battle
{
    /// <summary>
    /// Materials, shapes and meshes for the boss attacks, all built in code. The shaders live in
    /// <c>Resources/BattleFx</c> (only code uses them, so a build would strip them anywhere else).
    /// Colours go to the shaders as linear HDR vectors (<see cref="Linear"/>).
    /// </summary>
    public static class BattleFx
    {
        public enum Mark { Cracks = 0, Rune = 1, Ripples = 2, Pool = 3, Shock = 4, Machine = 5 }

        private const float PackRange = 8f; // Particle.shader _Boost

        private static Texture2D noise, beam, flare, leaf;
        private static Mesh quad, dome, sphere, cube, cylinder, rock, crystal, spear, arc, serpentSkull, serpentJaw;

        /// <summary>sRGB hue times an intensity, as the linear HDR vector the battle shaders read.</summary>
        public static Vector4 Linear(Color c, float intensity = 1f)
        {
            Color l = c.linear;
            return new Vector4(l.r * intensity, l.g * intensity, l.b * intensity, 1f);
        }

        /// <summary>
        /// An HDR colour in a particle's Color32: the hue in rgb, the brightness in alpha. Emitted colours are clamped
        /// to 0..1, which is why HDR sparks never reached the bloom before.
        /// </summary>
        public static Color Pack(Color hdr)
        {
            float m = Mathf.Max(hdr.r, Mathf.Max(hdr.g, hdr.b));
            if (m <= 1e-4f) return Color.clear;
            return new Color(hdr.r / m, hdr.g / m, hdr.b / m, Mathf.Clamp01(m * Mathf.Max(hdr.a, 0f) / PackRange));
        }

        /// <summary>The screen can be bent only when the pipeline keeps a copy of it (PC yes, Mobile no).</summary>
        public static bool CanDistort =>
            GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp && urp.supportsCameraOpaqueTexture;

        /// <summary>Builds the noise now (about a tenth of a second), while the screen is black.</summary>
        public static void Warm()
        {
            _ = Noise;
            _ = Flare;
            _ = Beam;
        }

        // ---------- materials ----------

        private static Material Make(string name)
        {
            var shader = Resources.Load<Shader>("BattleFx/" + name);
            if (shader == null)
            {
                Debug.LogError($"[Battle] Shader Resources/BattleFx/{name} is missing.");
                shader = Shader.Find("Sprites/Default");
            }
            var m = new Material(shader) { name = "Battle " + name };
            if (m.HasProperty("_Noise")) m.SetTexture("_Noise", Noise);
            return m;
        }

        public static Material Energy(Vector4 core, Vector4 edge, float cut = 0.3f, float opacity = 0f)
        {
            var m = Make("Energy");
            m.SetVector("_Core", core);
            m.SetVector("_Edge", edge);
            m.SetFloat("_Cut", cut);
            m.SetFloat("_Opacity", opacity);
            return m;
        }

        public static Material Glow(Texture shape)
        {
            var m = Make("Particle");
            m.SetTexture("_BaseMap", shape);
            m.SetFloat("_Boost", PackRange);
            return m;
        }

        public static Material Smoke(Vector4 innerGlow)
        {
            var m = Make("Particle");
            m.SetTexture("_BaseMap", BattleInk.SoftDot);
            m.SetFloat("_Smoke", 1f);
            m.SetVector("_Glow", innerGlow);
            m.SetFloat("_Soft", 0.8f);
            return m;
        }

        public static Material Distortion(bool ring, float strength)
        {
            var m = Make("Distortion");
            m.SetFloat("_Ring", ring ? 1f : 0f);
            m.SetFloat("_Strength", strength);
            return m;
        }

        public static Material GroundMark(Mark mode, Vector4 light, float dark)
        {
            var m = Make("GroundMark");
            m.SetFloat("_Mode", (float)mode);
            m.SetVector("_Color", light);
            m.SetFloat("_Dark", dark);
            m.SetFloat("_Seed", UnityEngine.Random.value * 5f);
            return m;
        }

        public static Material Spectre(Color body, Vector4 rim, Vector4 veins, float scales = 0f, bool faceted = true)
        {
            var m = Make("Spectre");
            m.SetVector("_Body", Linear(body));
            m.SetVector("_RimColor", rim);
            m.SetVector("_Veins", veins);
            m.SetFloat("_Scales", scales);
            m.SetFloat("_Flat", faceted ? 1f : 0f);
            return m;
        }

        public static Material Curtain() => Make("Curtain");

        public static Material Wave(Color deep, Color shallow)
        {
            var m = Make("Wave");
            m.SetVector("_Deep", Linear(deep));
            m.SetVector("_Shallow", Linear(shallow, 1.4f));
            return m;
        }

        /// <summary>The colour a material shows on average: its base colour times its texture boiled down to one pixel.</summary>
        public static Color AverageColor(Material material)
        {
            Color tint = material.HasProperty("_BaseColor") ? material.GetColor("_BaseColor") : Color.white;
            var texture = material.HasProperty("_BaseMap") ? material.GetTexture("_BaseMap") : null;
            if (texture == null) return tint;
            // Halving down to 1 x 1 averages everything; one big step would only sample four texels.
            var from = RenderTexture.GetTemporary(64, 64, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Graphics.Blit(texture, from);
            for (int size = 32; size >= 1; size /= 2)
            {
                var to = RenderTexture.GetTemporary(size, size, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                Graphics.Blit(from, to);
                RenderTexture.ReleaseTemporary(from);
                from = to;
            }
            var previous = RenderTexture.active;
            RenderTexture.active = from;
            var pixel = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            pixel.ReadPixels(new Rect(0f, 0f, 1f, 1f), 0, 0);
            Color average = pixel.GetPixel(0, 0);
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(from);
            UnityEngine.Object.Destroy(pixel);
            return average * tint;
        }

        // ---------- shapes ----------

        /// <summary>White with alpha: a soft bar across V (lightning, beams, ribbons).</summary>
        public static Texture2D Beam => beam != null ? beam : beam = Shape("beam", 8, 64, (u, v) => Mathf.Exp(-Mathf.Pow((v - 0.5f) * 2f, 2f) * 7f) * Mathf.Clamp01((0.5f - Mathf.Abs(v - 0.5f)) * 12f));

        /// <summary>A hot dot with four thin rays.</summary>
        public static Texture2D Flare => flare != null ? flare : flare = Shape("flare", 128, 128, (u, v) =>
        {
            float x = Mathf.Abs(u - 0.5f) * 2f, y = Mathf.Abs(v - 0.5f) * 2f, r = Mathf.Sqrt(x * x + y * y);
            float rays = Mathf.Exp(-y * 46f) * Mathf.Pow(Mathf.Clamp01(1f - x), 2f) + Mathf.Exp(-x * 46f) * Mathf.Pow(Mathf.Clamp01(1f - y), 2f);
            return (Mathf.Exp(-r * r * 22f) + rays * 0.55f + Mathf.Exp(-r * 5f) * 0.25f) * Mathf.Clamp01((1f - r) * 4f);
        });

        public static Texture2D Leaf => leaf != null ? leaf : leaf = Shape("leaf", 64, 64, (u, v) =>
        {
            float along = u, half = 0.24f * Mathf.Sin(Mathf.Clamp01(along) * Mathf.PI) * (1.15f - 0.5f * along);
            return Mathf.Clamp01((half - Mathf.Abs(v - 0.5f)) * 40f);
        });

        private static Texture2D Shape(string name, int width, int height, Func<float, float, float> alpha)
        {
            var t = new Texture2D(width, height, TextureFormat.RGBA32, true, true) { name = "Battle " + name, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear };
            var pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
                pixels[y * width + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(Mathf.Clamp01(alpha((x + 0.5f) / width, (y + 0.5f) / height)) * 255f));
            t.SetPixels32(pixels);
            t.Apply(true, true);
            return t;
        }

        // ---------- noise ----------

        /// <summary>Tiling noise: r clouds, g cells, b distance to the nearest cell border, a fine ridges.</summary>
        public static Texture2D Noise
        {
            get
            {
                if (noise != null) return noise;
                const int size = 256, cells = 9;
                var points = new Vector2[cells * cells];
                var random = new System.Random(7);
                for (int i = 0; i < points.Length; i++) points[i] = new Vector2((float)random.NextDouble(), (float)random.NextDouble());
                var clouds = new float[size * size];
                var ridges = new float[size * size];
                float lowC = 9f, highC = -9f, lowR = 9f, highR = -9f;
                for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)size, v = y / (float)size;
                    float c = 0f, r = 0f, amp = 0.5f;
                    for (int o = 0, period = 4; o < 4; o++, period *= 2, amp *= 0.5f)
                    {
                        c += amp * Gradient(u * period, v * period, period, o);
                        r += amp * (1f - 2f * Mathf.Abs(Gradient(u * period * 2, v * period * 2, period * 2, o + 11)));
                    }
                    int k = y * size + x;
                    clouds[k] = c;
                    ridges[k] = r;
                    lowC = Mathf.Min(lowC, c); highC = Mathf.Max(highC, c);
                    lowR = Mathf.Min(lowR, r); highR = Mathf.Max(highR, r);
                }
                var pixels = new Color32[size * size];
                for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float px = x / (float)size * cells, py = y / (float)size * cells;
                    int cx = (int)px, cy = (int)py;
                    float f1 = 9f, f2 = 9f;
                    for (int j = -1; j <= 1; j++)
                    for (int i = -1; i <= 1; i++)
                    {
                        int gx = cx + i, gy = cy + j;
                        Vector2 p = points[(gy + cells) % cells * cells + (gx + cells) % cells];
                        float dx = gx + p.x - px, dy = gy + p.y - py, d = Mathf.Sqrt(dx * dx + dy * dy);
                        if (d < f1) { f2 = f1; f1 = d; }
                        else if (d < f2) f2 = d;
                    }
                    int k = y * size + x;
                    pixels[k] = new Color32(
                        Byte((clouds[k] - lowC) / (highC - lowC)), Byte(1f - f1), Byte(f2 - f1), Byte((ridges[k] - lowR) / (highR - lowR)));
                }
                noise = new Texture2D(size, size, TextureFormat.RGBA32, true, true) { name = "Battle Noise", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear };
                noise.SetPixels32(pixels);
                noise.Apply(true, true);
                return noise;
            }
        }

        private static byte Byte(float v) => (byte)Mathf.RoundToInt(Mathf.Clamp01(v) * 255f);

        private static float Gradient(float x, float y, int period, int seed)
        {
            int ix = Mathf.FloorToInt(x), iy = Mathf.FloorToInt(y);
            float fx = x - ix, fy = y - iy;
            float sx = fx * fx * fx * (fx * (fx * 6f - 15f) + 10f), sy = fy * fy * fy * (fy * (fy * 6f - 15f) + 10f);
            float a = Dot(ix, iy, fx, fy, period, seed), b = Dot(ix + 1, iy, fx - 1f, fy, period, seed);
            float c = Dot(ix, iy + 1, fx, fy - 1f, period, seed), d = Dot(ix + 1, iy + 1, fx - 1f, fy - 1f, period, seed);
            return Mathf.Lerp(Mathf.Lerp(a, b, sx), Mathf.Lerp(c, d, sx), sy);
        }

        private static float Dot(int ix, int iy, float dx, float dy, int period, int seed)
        {
            unchecked
            {
                uint h = (uint)((ix % period + period) % period * 374761393 + (iy % period + period) % period * 668265263 + seed * 974634777);
                h = (h ^ (h >> 13)) * 1274126177u;
                float angle = (h ^ (h >> 16)) % 1024u / 1024f * Mathf.PI * 2f;
                return Mathf.Cos(angle) * dx + Mathf.Sin(angle) * dy;
            }
        }

        // ---------- meshes ----------

        public static Mesh Cube => cube != null ? cube : cube = Resources.GetBuiltinResource<Mesh>("Cube.fbx");

        public static Mesh Quad => quad != null ? quad : quad = Grid("quad", 1, 1, (u, v) => new Vector3(u - 0.5f, v - 0.5f, 0f));

        /// <summary>Half a unit sphere standing on the ground. v: 0 at the rim, 1 at the top.</summary>
        public static Mesh Dome => dome != null ? dome : dome = Grid("dome", 40, 12, (u, v) =>
        {
            float a = u * Mathf.PI * 2f, e = v * Mathf.PI * 0.5f;
            return new Vector3(Mathf.Cos(a) * Mathf.Cos(e), Mathf.Sin(e), Mathf.Sin(a) * Mathf.Cos(e));
        });

        public static Mesh Sphere => sphere != null ? sphere : sphere = Grid("sphere", 32, 18, (u, v) =>
        {
            float a = u * Mathf.PI * 2f, e = (v - 0.5f) * Mathf.PI;
            return new Vector3(Mathf.Cos(a) * Mathf.Cos(e), Mathf.Sin(e), Mathf.Sin(a) * Mathf.Cos(e));
        });

        /// <summary>An open tube, radius 1, height 1 from the ground up.</summary>
        public static Mesh Cylinder => cylinder != null ? cylinder : cylinder = Funnel(1f, 1f, 1f);

        /// <summary>An open tube whose radius goes from <paramref name="bottom"/> to <paramref name="top"/> (a tornado layer). The caller destroys it.</summary>
        public static Mesh Funnel(float bottom, float top, float power) => Grid("funnel", 36, 14, (u, v) =>
        {
            float a = u * Mathf.PI * 2f, r = Mathf.Lerp(bottom, top, Mathf.Pow(v, power));
            return new Vector3(Mathf.Cos(a) * r, v, Mathf.Sin(a) * r);
        });

        /// <summary>A flat blade of wind lying in XZ, its edge toward +Z. v: 0 on the trailing side, 1 on the edge.</summary>
        public static Mesh Arc => arc != null ? arc : arc = Grid("arc", 28, 4, (u, v) =>
        {
            float a = Mathf.Lerp(-1.15f, 1.15f, u), thick = 0.42f * Mathf.Cos(a * 1.25f);
            float r = 1f - thick * (1f - v);
            return new Vector3(Mathf.Sin(a) * r, 0f, Mathf.Cos(a) * r - 0.6f);
        });

        private static Vector2 Curve(Vector2 a, Vector2 b, Vector2 c, Vector2 d, float t)
        {
            float i = 1f - t;
            return i * i * i * a + 3f * i * i * t * b + 3f * i * t * t * c + t * t * t * d;
        }

        /// <summary>
        /// A breaking wave: 1 wide (x), rolling toward +Z, about 1 tall: a hollow face, a lip thrown forward (v = 0.6) and a
        /// long back. The caller destroys it.
        /// </summary>
        public static Mesh WaveWall() => Grid("wave", 44, 24, (u, v) =>
        {
            float side = u - 0.5f, low = 1f - 1.5f * side * side, ragged = 1f + 0.07f * Mathf.Sin(u * 21f) + 0.05f * Mathf.Sin(u * 47f + 1f);
            // (z, y): the face up to the lip, then over the top and down the back.
            Vector2 q = v < 0.6f
                ? Curve(new Vector2(0.42f, -0.02f), new Vector2(-0.42f, 0.02f), new Vector2(-0.34f, 1.02f), new Vector2(0.34f, 0.84f * ragged), v / 0.6f)
                : Curve(new Vector2(0.34f, 0.84f * ragged), new Vector2(0.2f, 1.12f), new Vector2(-0.5f, 1.05f), new Vector2(-1.5f, -0.02f), (v - 0.6f) / 0.4f);
            return new Vector3(side, q.y * low, q.x * low - side * side * 1.1f);
        });

        /// <summary>A low-poly chunk of stone, about 1 across, flat shaded.</summary>
        public static Mesh Rock
        {
            get
            {
                if (rock != null) return rock;
                float t = (1f + Mathf.Sqrt(5f)) / 2f;
                var v = new[]
                {
                    new Vector3(-1, t, 0), new Vector3(1, t, 0), new Vector3(-1, -t, 0), new Vector3(1, -t, 0), new Vector3(0, -1, t), new Vector3(0, 1, t),
                    new Vector3(0, -1, -t), new Vector3(0, 1, -t), new Vector3(t, 0, -1), new Vector3(t, 0, 1), new Vector3(-t, 0, -1), new Vector3(-t, 0, 1),
                };
                var random = new System.Random(3);
                for (int i = 0; i < v.Length; i++) v[i] = v[i].normalized * (0.34f + 0.22f * (float)random.NextDouble());
                int[] f = { 0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8, 3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1 };
                return rock = Faceted("rock", v, f);
            }
        }

        /// <summary>A six-sided crystal, 1 tall from its root.</summary>
        public static Mesh Crystal
        {
            get
            {
                if (crystal != null) return crystal;
                var v = new Vector3[14];
                for (int i = 0; i < 6; i++)
                {
                    float a = i / 6f * Mathf.PI * 2f;
                    v[i] = new Vector3(Mathf.Cos(a) * 0.11f, 0f, Mathf.Sin(a) * 0.11f);
                    v[6 + i] = new Vector3(Mathf.Cos(a) * 0.16f, 0.68f + 0.04f * (i % 2), Mathf.Sin(a) * 0.16f);
                }
                v[12] = new Vector3(0.02f, 1f, 0f);
                v[13] = Vector3.zero;
                var f = new System.Collections.Generic.List<int>();
                for (int i = 0; i < 6; i++)
                {
                    int n = (i + 1) % 6;
                    f.AddRange(new[] { i, 6 + i, 6 + n, i, 6 + n, n, 6 + i, 12, 6 + n });
                }
                return crystal = Faceted("crystal", v, f.ToArray());
            }
        }

        /// <summary>Zeus's thunderbolt: a flat zigzag blade along Z, 2 long, its point at +Z.</summary>
        public static Mesh Spear
        {
            get
            {
                if (spear != null) return spear;
                // Centre line of the zigzag and its half width, from tail to point; extruded as a diamond section.
                Vector2[] line = { new Vector2(0f, -1f), new Vector2(0.13f, -0.42f), new Vector2(-0.1f, -0.3f), new Vector2(0.1f, 0.22f), new Vector2(-0.09f, 0.34f), new Vector2(0f, 1f) };
                float[] half = { 0.005f, 0.07f, 0.09f, 0.1f, 0.08f, 0.002f };
                var v = new Vector3[line.Length * 4];
                for (int i = 0; i < line.Length; i++)
                {
                    v[i * 4] = new Vector3(line[i].x - half[i], 0f, line[i].y);
                    v[i * 4 + 1] = new Vector3(line[i].x, half[i] * 0.6f, line[i].y);
                    v[i * 4 + 2] = new Vector3(line[i].x + half[i], 0f, line[i].y);
                    v[i * 4 + 3] = new Vector3(line[i].x, -half[i] * 0.6f, line[i].y);
                }
                var f = new System.Collections.Generic.List<int>();
                for (int i = 0; i < line.Length - 1; i++)
                for (int s = 0; s < 4; s++)
                {
                    int a = i * 4 + s, b = i * 4 + (s + 1) % 4;
                    f.AddRange(new[] { a, a + 4, b + 4, a, b + 4, b });
                }
                return spear = Faceted("spear", v, f.ToArray());
            }
        }

        /// <summary>The upper half of a serpent's head: snout toward +Z, brow ridges, two swept horns. About 1 long.</summary>
        public static Mesh SerpentSkull
        {
            get
            {
                if (serpentSkull != null) return serpentSkull;
                var b = new Builder();
                b.Wedge(new Vector3(0f, 0.06f, -0.12f), new Vector3(0.5f, 0.36f, 0.5f), new Vector3(0.42f, 0.26f, 1f));
                b.Wedge(new Vector3(0f, 0.03f, 0.42f), new Vector3(0.4f, 0.24f, 0.6f), new Vector3(0.17f, 0.1f, 1f));
                foreach (int s in new[] { -1, 1 })
                {
                    b.Wedge(new Vector3(0.17f * s, 0.25f, 0.04f), new Vector3(0.12f, 0.1f, 0.34f), new Vector3(0.06f, 0.04f, 1f));
                    b.Spike(new Vector3(0.17f * s, 0.2f, -0.28f), new Vector3(0.36f * s, 0.62f, -0.95f), 0.085f);
                    b.Spike(new Vector3(0.24f * s, 0.02f, -0.28f), new Vector3(0.56f * s, 0.06f, -0.72f), 0.07f);
                    b.Spike(new Vector3(0.1f * s, -0.06f, 0.58f), new Vector3(0.08f * s, -0.3f, 0.62f), 0.032f);
                    b.Spike(new Vector3(0.14f * s, -0.06f, 0.34f), new Vector3(0.12f * s, -0.22f, 0.37f), 0.026f);
                }
                return serpentSkull = b.Build("serpent skull");
            }
        }

        /// <summary>The lower jaw, hinged at its origin.</summary>
        public static Mesh SerpentJaw
        {
            get
            {
                if (serpentJaw != null) return serpentJaw;
                var b = new Builder();
                b.Wedge(new Vector3(0f, -0.06f, 0.42f), new Vector3(0.36f, 0.13f, 0.86f), new Vector3(0.14f, 0.06f, 1f));
                foreach (int s in new[] { -1, 1 }) b.Spike(new Vector3(0.07f * s, 0f, 0.74f), new Vector3(0.065f * s, 0.19f, 0.76f), 0.026f);
                return serpentJaw = b.Build("serpent jaw");
            }
        }

        /// <summary>A stretch of mud-brick rampart: rows of staggered bricks with a stepped top, 1.8 wide. The caller destroys it.</summary>
        public static Mesh Rampart(int rows, int seed)
        {
            var b = new Builder();
            var random = new System.Random(seed);
            float R(float spread) => ((float)random.NextDouble() - 0.5f) * 2f * spread;
            const float w = 0.45f, h = 0.24f;
            for (int row = 0; row < rows; row++)
            for (int col = -2; col < 2; col++)
            {
                if (row == rows - 1 && (col & 1) == 0) continue; // battlements
                float shade = 0.82f + 0.3f * (float)random.NextDouble();
                b.Tint = new Color(shade, shade * 0.97f, shade * 0.92f);
                var size = new Vector3(w * 0.95f, h * 0.92f, 0.55f + R(0.05f));
                b.Wedge(new Vector3((col + 0.5f) * w + (row % 2) * w * 0.25f, (row + 0.5f) * h, R(0.05f)), size, new Vector3(size.x, size.y, 1f));
            }
            return b.Build("rampart");
        }

        private static Mesh Grid(string name, int columns, int rows, Func<float, float, Vector3> at)
        {
            var v = new Vector3[(columns + 1) * (rows + 1)];
            var uv = new Vector2[v.Length];
            var t = new int[columns * rows * 6];
            for (int y = 0; y <= rows; y++)
            for (int x = 0; x <= columns; x++)
            {
                int k = y * (columns + 1) + x;
                uv[k] = new Vector2(x / (float)columns, y / (float)rows);
                v[k] = at(uv[k].x, uv[k].y);
            }
            for (int y = 0, i = 0; y < rows; y++)
            for (int x = 0; x < columns; x++)
            {
                int k = y * (columns + 1) + x;
                t[i++] = k; t[i++] = k + columns + 1; t[i++] = k + 1;
                t[i++] = k + 1; t[i++] = k + columns + 1; t[i++] = k + columns + 2;
            }
            return Finish(name, v, uv, null, t);
        }

        private static Mesh Faceted(string name, Vector3[] points, int[] faces)
        {
            var v = new Vector3[faces.Length];
            var uv = new Vector2[faces.Length];
            var t = new int[faces.Length];
            for (int i = 0; i < faces.Length; i++)
            {
                v[i] = points[faces[i]];
                uv[i] = new Vector2(v[i].x + 0.5f, v[i].y + v[i].z);
                t[i] = i;
            }
            return Finish(name, v, uv, null, t);
        }

        private static Mesh Finish(string name, Vector3[] v, Vector2[] uv, Color[] colors, int[] t)
        {
            var white = colors;
            if (white == null)
            {
                white = new Color[v.Length];
                for (int i = 0; i < white.Length; i++) white[i] = Color.white;
            }
            // Bytes, not floats: a particle system that draws this mesh reads the colour as Color32.
            var mesh = new Mesh { name = "Battle " + name, vertices = v, uv = uv, colors32 = Array.ConvertAll(white, c => (Color32)c), triangles = t };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>Boxes that taper and spikes, gathered into one flat-shaded mesh.</summary>
        private sealed class Builder
        {
            private readonly System.Collections.Generic.List<Vector3> v = new System.Collections.Generic.List<Vector3>();
            private readonly System.Collections.Generic.List<Color> c = new System.Collections.Generic.List<Color>();
            public Color Tint = Color.white;

            private void Face(Vector3 a, Vector3 b, Vector3 d)
            {
                v.Add(a); v.Add(b); v.Add(d);
                c.Add(Tint); c.Add(Tint); c.Add(Tint);
            }

            private void Face(Vector3 a, Vector3 b, Vector3 d, Vector3 e) { Face(a, b, d); Face(a, d, e); }

            /// <summary>A box of <paramref name="back"/> size whose front (+Z) face shrinks to front.x by front.y.</summary>
            public void Wedge(Vector3 center, Vector3 back, Vector3 front)
            {
                float z = back.z * 0.5f;
                Vector3 P(float sx, float sy, float sz) => center + (sz < 0f
                    ? new Vector3(sx * back.x * 0.5f, sy * back.y * 0.5f, -z)
                    : new Vector3(sx * front.x * 0.5f, sy * front.y * 0.5f, z));
                Face(P(-1, -1, -1), P(-1, 1, -1), P(1, 1, -1), P(1, -1, -1));
                Face(P(-1, -1, 1), P(1, -1, 1), P(1, 1, 1), P(-1, 1, 1));
                Face(P(-1, 1, -1), P(-1, 1, 1), P(1, 1, 1), P(1, 1, -1));
                Face(P(-1, -1, -1), P(1, -1, -1), P(1, -1, 1), P(-1, -1, 1));
                Face(P(-1, -1, -1), P(-1, -1, 1), P(-1, 1, 1), P(-1, 1, -1));
                Face(P(1, -1, -1), P(1, 1, -1), P(1, 1, 1), P(1, -1, 1));
            }

            public void Spike(Vector3 root, Vector3 tip, float radius)
            {
                Vector3 axis = (tip - root).normalized, side = Vector3.Cross(axis, Mathf.Abs(axis.y) < 0.9f ? Vector3.up : Vector3.right).normalized, up = Vector3.Cross(axis, side);
                for (int i = 0; i < 5; i++)
                {
                    float a = i / 5f * Mathf.PI * 2f, b = (i + 1) / 5f * Mathf.PI * 2f;
                    Face(root + (side * Mathf.Cos(a) + up * Mathf.Sin(a)) * radius, root + (side * Mathf.Cos(b) + up * Mathf.Sin(b)) * radius, tip);
                }
            }

            public Mesh Build(string name)
            {
                var uv = new Vector2[v.Count];
                var t = new int[v.Count];
                for (int i = 0; i < t.Length; i++)
                {
                    uv[i] = new Vector2(v[i].x, v[i].z);
                    t[i] = i;
                }
                return Finish(name, v.ToArray(), uv, c.ToArray(), t);
            }
        }
    }
}

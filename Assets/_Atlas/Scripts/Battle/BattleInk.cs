using System;
using System.Collections.Generic;
using UnityEngine;

namespace Atlas.Battle
{
    /// <summary>
    /// Painted-ink shapes for the battle HUD and effects, generated once at runtime (no texture assets):
    /// dry-brush strokes behind the commands, frayed patches behind panels, diamonds, rings and glows.
    /// All are white with alpha, tinted by the Image or material color.
    /// </summary>
    public static class BattleInk
    {
        private static readonly Dictionary<string, Texture2D> Textures = new Dictionary<string, Texture2D>();
        private static readonly Dictionary<string, Sprite> Sprites = new Dictionary<string, Sprite>();

        public static Sprite Stroke(int seed) => SpriteOf("stroke" + seed, () => Make(512, 128, (u, v) => StrokeAlpha(u, v, seed)));
        public static Sprite Patch(int seed) => SpriteOf("patch" + seed, () => Make(256, 256, (u, v) => PatchAlpha(u, v, seed)));
        public static Sprite Diamond => SpriteOf("diamond", () => Make(128, 128, (u, v) => DiamondAlpha(u, v, 0f, 128)));
        public static Sprite DiamondFrame => SpriteOf("diamondFrame", () => Make(128, 128, (u, v) => DiamondAlpha(u, v, 0.07f, 128)));
        public static Sprite Ring => SpriteOf("ring", () => Make(128, 128, (u, v) => RingAlpha(u, v, 0.075f, 128)));
        public static Sprite Disc => SpriteOf("disc", () => Make(64, 64, (u, v) => RingAlpha(u, v, 1f, 64)));
        public static Sprite Line => SpriteOf("line", () => Make(256, 8, (u, v) => Fade(u) * (1f - Mathf.Abs(v * 2f - 1f))));
        public static Sprite White => SpriteOf("white", () => Make(4, 4, (u, v) => 1f));
        /// <summary>Dark on the left, clear on the right (behind the quiz column).</summary>
        public static Sprite SideShade => SpriteOf("sideShade", () => Make(256, 4, (u, v) => 1f - Smooth(0.38f, 0.82f, u)));
        public static Texture2D Vignette => TextureOf("vignette", () => Make(256, 256, VignetteAlpha));
        public static Texture2D SoftDot => TextureOf("softDot", () => Make(64, 64, (u, v) => Mathf.Exp(-Dist2(u, v) * 18f)));
        public static Texture2D Crescent => TextureOf("crescent", () => Make(256, 256, CrescentAlpha));
        public static Texture2D GroundRing => TextureOf("groundRing", () => Make(256, 256, GroundRingAlpha));

        private static Sprite SpriteOf(string key, Func<Texture2D> make)
        {
            if (Sprites.TryGetValue(key, out var sprite) && sprite != null) return sprite;
            var texture = TextureOf(key, make);
            sprite = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
            sprite.name = key;
            Sprites[key] = sprite;
            return sprite;
        }

        private static Texture2D TextureOf(string key, Func<Texture2D> make)
        {
            if (Textures.TryGetValue(key, out var texture) && texture != null) return texture;
            texture = make();
            texture.name = "Battle Ink " + key;
            Textures[key] = texture;
            return texture;
        }

        private static Texture2D Make(int width, int height, Func<float, float, float> alpha)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear };
            var pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                float a = Mathf.Clamp01(alpha((x + 0.5f) / width, (y + 0.5f) / height));
                pixels[y * width + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
            }
            texture.SetPixels32(pixels);
            texture.Apply(true, true);
            return texture;
        }

        private static float Smooth(float a, float b, float x) => Mathf.SmoothStep(0f, 1f, (x - a) / (b - a));
        private static float Noise(float x, float y) => Mathf.PerlinNoise(x, y);
        private static float Dist2(float u, float v) => (u - 0.5f) * (u - 0.5f) + (v - 0.5f) * (v - 0.5f);
        private static float Fade(float u) => Smooth(0f, 0.25f, u) * (1f - Smooth(0.75f, 1f, u));

        /// <summary>Dry-brush stroke: blunt start on the left, tapering bristle streaks and flecks toward the right.</summary>
        private static float StrokeAlpha(float u, float v, int seed)
        {
            float s = seed * 13.37f;
            float center = 0.5f + (Noise(u * 2.1f + s, s * 0.7f) - 0.5f) * 0.14f;
            float head = Smooth(0f, 0.05f, u);
            float tail = 1f - Smooth(0.55f, 1f, u);
            float thickness = 0.4f * head * Mathf.Lerp(0.5f, 1f, tail) * (0.9f + 0.2f * Noise(u * 4f + s, 3.1f));
            float rough = (Noise(u * 40f + s, v * 7f) - 0.5f) * 0.22f;
            float d = Mathf.Abs(v - center) / Mathf.Max(thickness, 1e-3f) + rough;
            float body = 1f - Smooth(0.8f, 1f, d);

            float streak = Noise(u * 2.6f + s * 0.5f, v * 60f + s);
            float bristle = Smooth(0.28f, 0.52f, streak);
            float dry = Mathf.Clamp01(Smooth(0.42f, 1f, u) + Smooth(0.5f, 1f, d) * 0.7f);
            float a = body * Mathf.Lerp(0.96f + 0.04f * streak, bristle, dry);

            // Flecks thrown off the end of the stroke.
            float fleck = Noise(u * 90f + s, v * 90f - s);
            if (u > 0.55f && d > 0.9f && d < 1.7f && fleck > 0.78f) a = Mathf.Max(a, Smooth(0.78f, 0.86f, fleck) * 0.8f * tail);
            return a;
        }

        /// <summary>Frayed rectangle of ink with horizontal brush texture (behind text panels).</summary>
        private static float PatchAlpha(float u, float v, int seed)
        {
            float s = seed * 7.77f;
            float fray = (Noise(u * 9f + s, v * 9f) - 0.5f) * 0.18f + (Noise(u * 33f, v * 33f + s) - 0.5f) * 0.08f;
            float dx = Mathf.Abs(u - 0.5f) / 0.47f, dy = Mathf.Abs(v - 0.5f) / 0.42f;
            float d = Mathf.Pow(Mathf.Pow(dx, 5f) + Mathf.Pow(dy, 5f), 0.2f) + fray;
            float body = 1f - Smooth(0.82f, 1f, d);
            float streak = Noise(u * 3f + s, v * 40f);
            return body * Mathf.Lerp(0.82f, 1f, streak) * Mathf.Lerp(1f, Smooth(0.25f, 0.5f, streak), Smooth(0.7f, 1f, d));
        }

        private static float DiamondAlpha(float u, float v, float border, int size)
        {
            float d = Mathf.Abs(u - 0.5f) + Mathf.Abs(v - 0.5f);
            float aa = 1.5f / size;
            float outer = 1f - Smooth(0.5f - aa * 2f, 0.5f - aa * 0.5f, d);
            if (border <= 0f) return outer;
            return outer * Smooth(0.5f - border - aa, 0.5f - border + aa, d);
        }

        private static float RingAlpha(float u, float v, float thickness, int size)
        {
            float r = Mathf.Sqrt(Dist2(u, v)) * 2f;
            float aa = 2f / size;
            float outer = 1f - Smooth(1f - aa * 2f, 1f - aa * 0.5f, r);
            return thickness >= 1f ? outer : outer * Smooth(1f - thickness * 2f - aa, 1f - thickness * 2f + aa, r);
        }

        private static float VignetteAlpha(float u, float v)
        {
            float r = Mathf.Sqrt(Dist2(u, v)) * 2f;
            return Mathf.Pow(Smooth(0.35f, 1.25f, r), 1.6f);
        }

        /// <summary>Slash: a crescent bright on its outer edge, thinning to points at both ends.</summary>
        private static float CrescentAlpha(float u, float v)
        {
            float x = u - 0.5f, y = v - 0.5f;
            float outer = Mathf.Sqrt(x * x + y * y);
            float inner = Mathf.Sqrt((x + 0.09f) * (x + 0.09f) + y * y);
            float band = (1f - Smooth(0.44f, 0.48f, outer)) * Smooth(0.4f, 0.47f, inner);
            float ends = Smooth(-0.05f, 0.25f, x + 0.15f);
            return band * ends * Mathf.Lerp(0.6f, 1f, Smooth(0.42f, 0.47f, outer));
        }

        private static float GroundRingAlpha(float u, float v)
        {
            float r = Mathf.Sqrt(Dist2(u, v)) * 2f;
            return Smooth(0.78f, 0.94f, r) * (1f - Smooth(0.95f, 1f, r)); // thin bright edge, clear inside
        }
    }
}

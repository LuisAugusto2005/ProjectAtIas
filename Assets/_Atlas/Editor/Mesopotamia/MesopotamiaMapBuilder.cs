using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;
using Random = System.Random;

namespace Atlas.EditorTools.Mesopotamia
{
    /// <summary>
    /// Constrói Uruk na cena aberta: o Eufrates contornando a cidade, canais (dentro e fora da muralha),
    /// muralha com portões e torres, o santuário do Eanna com o zigurate (arena do chefe), o Templo Branco,
    /// bairros densos de casas de tijolo, porto, campos, palmeiras, NPCs e Pontos de Interesse.
    ///
    /// Tudo vai para dentro de "Mesopotamia (Gerado)"; os objetos que já estavam na cena não são mexidos,
    /// e rodar de novo substitui só o que foi gerado. Ctrl+Z desfaz tudo de uma vez.
    /// O terreno da cena é copiado para um asset próprio (o original, usado pela cena de backup, fica intacto)
    /// e é refeito do zero a cada "Build Map".
    /// </summary>
    public static partial class MesopotamiaMapBuilder
    {
        private const string RootName = "Mesopotamia (Gerado)";
        private const string Folder = "Assets/_Atlas/Environment/Mesopotamia";
        private const string TerrainCopyPath = Folder + "/Mesopotamia Terrain.asset";

        // ---------------------------------------------------------------- Terreno e água (X/Z do mundo, em metros)

        private const float TerrainRaise = 6f;        // folga embaixo do chão para cavar o leito do rio
        private const float WaterBelowGround = 0.6f;  // nível da água em relação ao chão
        private static readonly Vector2 GroundReference = new Vector2(-8f, 60f);  // um ponto dentro da cidade que nunca é cavado
        private static readonly Vector2 TerrainCenter = new Vector2(-15f, 120f);  // o terreno é centralizado aqui
        private static readonly Rect SettledArea = Rect.MinMaxRect(-260f, -170f, 260f, 400f); // fora daqui surgem dunas

        private static readonly Vector2[] RiverControl =
        {
            new Vector2(-520f, 600f), new Vector2(-380f, 470f), new Vector2(-250f, 330f), new Vector2(-196f, 230f), new Vector2(-182f, 140f),
            new Vector2(-170f, 60f), new Vector2(-135f, 2f), new Vector2(-70f, -28f), new Vector2(5f, -34f), new Vector2(80f, -27f),
            new Vector2(150f, 5f), new Vector2(215f, 60f), new Vector2(290f, 120f), new Vector2(400f, 160f), new Vector2(520f, 190f)
        };

        // Canal que atravessa a cidade (margens de tijolo) — começa e termina dentro do rio
        private static readonly Vector2[] CityCanalControl =
        {
            new Vector2(-182f, 205f), new Vector2(-150f, 203f), new Vector2(-120f, 200f), new Vector2(-85f, 198f), new Vector2(-55f, 213f),
            new Vector2(-20f, 225f), new Vector2(25f, 227f), new Vector2(58f, 210f), new Vector2(78f, 172f), new Vector2(81f, 130f),
            new Vector2(72f, 95f), new Vector2(60f, 70f), new Vector2(68f, 40f), new Vector2(85f, 5f), new Vector2(95f, -22f)
        };

        // Canal de irrigação que contorna a cidade por fora, a leste e ao norte
        private static readonly Vector2[] FarmCanalControl =
        {
            new Vector2(150f, 6f), new Vector2(141f, 40f), new Vector2(138f, 120f), new Vector2(135f, 200f), new Vector2(120f, 262f),
            new Vector2(60f, 292f), new Vector2(-40f, 302f), new Vector2(-130f, 288f), new Vector2(-222f, 282f)
        };

        private sealed class WaterLine
        {
            public string Name;
            public List<Vector2> Points;
            public float HalfWidth, Bank, Depth;
            public bool IsRiver, Urban;
            public LineIndex Index;
            public float Reach => HalfWidth + Bank;
        }

        /// <summary>Acelera "distância até a linha": cada célula da grade guarda só os segmentos que passam perto</summary>
        private sealed class LineIndex
        {
            private readonly List<Vector2> points;
            private readonly float cell;
            private readonly Dictionary<long, List<int>> buckets = new Dictionary<long, List<int>>();

            public LineIndex(List<Vector2> points, float reach, float cell = 16f)
            {
                this.points = points;
                this.cell = cell;
                for (int i = 0; i < points.Count - 1; i++)
                {
                    Vector2 a = points[i], b = points[i + 1];
                    int x0 = Mathf.FloorToInt((Mathf.Min(a.x, b.x) - reach) / cell), x1 = Mathf.FloorToInt((Mathf.Max(a.x, b.x) + reach) / cell);
                    int z0 = Mathf.FloorToInt((Mathf.Min(a.y, b.y) - reach) / cell), z1 = Mathf.FloorToInt((Mathf.Max(a.y, b.y) + reach) / cell);
                    for (int x = x0; x <= x1; x++)
                    for (int z = z0; z <= z1; z++)
                    {
                        long key = Key(x, z);
                        if (!buckets.TryGetValue(key, out var list)) buckets[key] = list = new List<int>();
                        list.Add(i);
                    }
                }
            }

            /// <summary>Distância exata se estiver dentro do alcance usado na criação; senão float.MaxValue</summary>
            public float Distance(Vector2 p)
            {
                if (!buckets.TryGetValue(Key(Mathf.FloorToInt(p.x / cell), Mathf.FloorToInt(p.y / cell)), out var list)) return float.MaxValue;
                float best = float.MaxValue;
                foreach (int i in list) best = Mathf.Min(best, DistanceSq(p, points[i], points[i + 1]));
                return Mathf.Sqrt(best);
            }

            private static long Key(int x, int z) => ((long)x << 32) ^ (uint)z;
        }

        // ---------------------------------------------------------------- Estado da construção

        private struct Field
        {
            public Rect Area;
            public bool Crops;
            public bool Green;
        }

        private static Terrain terrain;
        private static Random rng;
        private static float baseGround, waterLevel;
        private static readonly List<WaterLine> waters = new List<WaterLine>();
        private static WaterLine river, cityCanal, farmCanal;
        private static readonly List<Rect> occupied = new List<Rect>();
        private static readonly List<(List<Vector2> points, float halfWidth)> roads = new List<(List<Vector2>, float)>();
        private static readonly List<Field> fields = new List<Field>();
        private static readonly Dictionary<string, Bounds> modelBounds = new Dictionary<string, Bounds>();
        private static readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();

        [MenuItem("Atlas/Mesopotamia/Build Map")]
        public static void BuildMap() => Build(true);

        [MenuItem("Atlas/Mesopotamia/Rebuild Objects (Keep Terrain)")]
        public static void RebuildObjects() => Build(false);

        private static void Build(bool shapeTerrain)
        {
            Scene scene = SceneManager.GetActiveScene();
            if (scene.name.IndexOf("Backup", StringComparison.OrdinalIgnoreCase) >= 0 &&
                !EditorUtility.DisplayDialog("Mesopotamia", $"A cena aberta é '{scene.name}'. Construir o mapa mesmo assim?", "Construir", "Cancelar")) return;
            if (scene.name.IndexOf("Mesopotamia", StringComparison.OrdinalIgnoreCase) < 0 &&
                !EditorUtility.DisplayDialog("Mesopotamia", $"A cena aberta é '{scene.name}', não a da Mesopotâmia. Construir nela mesmo assim?", "Construir", "Cancelar")) return;

            terrain = Object.FindObjectsByType<Terrain>(FindObjectsSortMode.None).FirstOrDefault(t => t.gameObject.scene == scene);
            if (terrain == null || terrain.terrainData == null)
            {
                EditorUtility.DisplayDialog("Mesopotamia", "A cena precisa de um Terrain.", "OK");
                return;
            }
            if (!shapeTerrain && AssetDatabase.GetAssetPath(terrain.terrainData) != TerrainCopyPath &&
                !EditorUtility.DisplayDialog("Mesopotamia", "O terreno ainda não foi preparado (rio cavado). Rode 'Build Map' primeiro, ou continue para gerar só os objetos.", "Continuar", "Cancelar")) return;
            if (Shader.Find("Atlas/Mesopotamia/River Water") == null || Shader.Find("Atlas/Mesopotamia/Vertex Color Lit (Wind)") == null)
            {
                EditorUtility.DisplayDialog("Mesopotamia", "Os shaders da Mesopotâmia ainda não foram importados. Espere a Unity terminar de compilar e tente de novo.", "OK");
                return;
            }

            Undo.IncrementCurrentGroup();
            int undoGroup = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Build Mesopotamia Map");
            GameObject root = null;
            try
            {
                Reset();
                EnsureFolders();

                Progress("Limpando a versão anterior", 0.02f);
                foreach (var old in scene.GetRootGameObjects().Where(g => g.name == RootName).ToArray())
                    Undo.DestroyObjectImmediate(old);

                if (shapeTerrain)
                {
                    Progress("Preparando o terreno", 0.05f);
                    PrepareTerrain();
                }
                CollectExistingObstacles(scene);

                Progress("Planejando a cidade", 0.1f);
                PlanWater();
                PlanWalls();
                PlanHarbor();
                PlanRoads();
                PlanBridges();
                PlanFields();

                if (shapeTerrain)
                {
                    Progress("Cavando o rio e os canais", 0.14f);
                    CarveWater();
                    Progress("Pintando o terreno", 0.2f);
                    PaintTerrain();
                }

                root = new GameObject(RootName);
                BuildEverything(root.transform);

                Progress("Luz e atmosfera", 0.98f);
                ApplyAtmosphere();
                Undo.RegisterCreatedObjectUndo(root, "Build Mesopotamia Map");
                var built = root;
                root = null; // já está no Undo, não precisa mais apagar na mão se der erro
                BuildVisuals(scene);

                Selection.activeGameObject = built;
                EditorSceneManager.MarkSceneDirty(scene);
                AssetDatabase.SaveAssets();
                Debug.Log("[Mesopotamia] Uruk construída. Revise a cena e salve (Ctrl+S). Ctrl+Z desfaz tudo de uma vez.");
            }
            catch (Exception ex)
            {
                if (root != null) Object.DestroyImmediate(root); // ainda não estava no Undo, então remove na mão
                Debug.LogException(ex);
                EditorUtility.DisplayDialog("Mesopotamia", "Erro ao construir o mapa:\n" + ex.Message + "\n\nVeja o Console. Use Ctrl+Z para desfazer o que foi feito.", "OK");
            }
            finally
            {
                EditorUtility.ClearProgressBar();
                Undo.CollapseUndoOperations(undoGroup);
            }
        }

        private static void Reset()
        {
            rng = new Random(20260115);
            occupied.Clear();
            roads.Clear();
            fields.Clear();
            waters.Clear();
            modelBounds.Clear();
            materials.Clear();
            ResetPlaces();
            baseGround = GroundY(GroundReference.x, GroundReference.y);
            waterLevel = baseGround - WaterBelowGround;
        }

        private static void Progress(string message, float t) => EditorUtility.DisplayProgressBar("Construindo Uruk", message, t);

        private static void EnsureFolders()
        {
            EnsureFolder("Assets/_Atlas", "Environment");
            EnsureFolder("Assets/_Atlas/Environment", "Mesopotamia");
            foreach (var sub in new[] { "Meshes", "Materials", "Textures", "Terrain", "POI", "Dialogue", "Animation" })
                EnsureFolder(Folder, sub);
        }

        private static void EnsureFolder(string parent, string name)
        {
            if (!AssetDatabase.IsValidFolder(parent + "/" + name)) AssetDatabase.CreateFolder(parent, name);
        }

        // ---------------------------------------------------------------- Ocupação (para nada nascer em cima de nada)

        private static void CollectExistingObstacles(Scene scene)
        {
            foreach (var go in scene.GetRootGameObjects())
            foreach (var renderer in go.GetComponentsInChildren<Renderer>(true))
            {
                Bounds b = renderer.bounds;
                if (b.size.x > 80f || b.size.z > 80f) continue; // chão gigante, céu etc.
                Occupy(Rect.MinMaxRect(b.min.x - 0.5f, b.min.z - 0.5f, b.max.x + 0.5f, b.max.z + 0.5f));
            }
        }

        private static void Occupy(Rect r) => occupied.Add(r);

        private static bool IsFree(Rect r)
        {
            foreach (var o in occupied)
                if (o.Overlaps(r)) return false;
            return true;
        }

        private static bool NearRoad(Rect r, float margin)
        {
            foreach (var (points, halfWidth) in roads)
                if (PolylineNear(points, r, halfWidth + margin)) return true;
            return false;
        }

        private static bool NearWater(Rect r, float margin)
        {
            foreach (var w in waters)
                if (PolylineNear(w.Points, r, w.Reach + margin)) return true;
            return false;
        }

        private static bool InField(Rect r)
        {
            foreach (var f in fields)
                if (f.Area.Overlaps(r)) return true;
            return false;
        }

        /// <summary>Lugar livre para algo novo: não ocupado, fora de estradas, água e campos, dentro do terreno</summary>
        private static bool CanPlace(Rect r, float roadMargin = 0.8f) =>
            InsideTerrain(r) && IsFree(r) && !NearRoad(r, roadMargin) && !NearWater(r, 0.5f) && !InField(r);

        private static Rect Square(Vector2 center, float halfSize) => new Rect(center.x - halfSize, center.y - halfSize, halfSize * 2f, halfSize * 2f);

        // ---------------------------------------------------------------- Geometria 2D

        private static float DistanceSq(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float t = ab.sqrMagnitude < 1e-6f ? 0f : Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            return (a + ab * t - p).sqrMagnitude;
        }

        private static float Distance(Vector2 p, List<Vector2> line)
        {
            float best = float.MaxValue;
            for (int i = 0; i < line.Count - 1; i++) best = Mathf.Min(best, DistanceSq(p, line[i], line[i + 1]));
            return Mathf.Sqrt(best);
        }

        private static int NearestIndex(List<Vector2> line, Vector2 p)
        {
            int best = 0;
            for (int i = 1; i < line.Count; i++)
                if ((line[i] - p).sqrMagnitude < (line[best] - p).sqrMagnitude) best = i;
            return best;
        }

        private static Vector2 Tangent(List<Vector2> line, int i)
        {
            Vector2 a = line[Mathf.Max(0, i - 1)], b = line[Mathf.Min(line.Count - 1, i + 1)];
            return (b - a).normalized;
        }

        /// <summary>Lado direito de quem anda no sentido da linha</summary>
        private static Vector2 RightOf(Vector2 tangent) => new Vector2(tangent.y, -tangent.x);

        /// <summary>Lado da linha que fica virado para "towards"</summary>
        private static Vector2 SideTowards(List<Vector2> line, int i, Vector2 towards)
        {
            Vector2 right = RightOf(Tangent(line, i));
            return Vector2.Dot(right, towards - line[i]) >= 0f ? right : -right;
        }

        private static bool PolylineNear(List<Vector2> line, Rect r, float distance)
        {
            if (line == null) return false;
            Rect grown = Grow(r, distance);
            for (int i = 0; i < line.Count - 1; i++)
                if (SegmentHitsRect(line[i], line[i + 1], grown)) return true;
            return false;
        }

        private static bool SegmentHitsRect(Vector2 a, Vector2 b, Rect r)
        {
            if (Mathf.Max(a.x, b.x) < r.xMin || Mathf.Min(a.x, b.x) > r.xMax || Mathf.Max(a.y, b.y) < r.yMin || Mathf.Min(a.y, b.y) > r.yMax) return false;
            if (r.Contains(a) || r.Contains(b)) return true;
            // Liang-Barsky
            float t0 = 0f, t1 = 1f;
            Vector2 d = b - a;
            float[] p = { -d.x, d.x, -d.y, d.y };
            float[] q = { a.x - r.xMin, r.xMax - a.x, a.y - r.yMin, r.yMax - a.y };
            for (int i = 0; i < 4; i++)
            {
                if (Mathf.Approximately(p[i], 0f))
                {
                    if (q[i] < 0f) return false;
                    continue;
                }
                float t = q[i] / p[i];
                if (p[i] < 0f) t0 = Mathf.Max(t0, t);
                else t1 = Mathf.Min(t1, t);
                if (t0 > t1) return false;
            }
            return true;
        }

        private static bool SegmentsIntersect(Vector2 a, Vector2 b, Vector2 c, Vector2 d, out Vector2 hit)
        {
            hit = Vector2.zero;
            Vector2 r = b - a, s = d - c;
            float denom = r.x * s.y - r.y * s.x;
            if (Mathf.Abs(denom) < 1e-6f) return false;
            float t = ((c.x - a.x) * s.y - (c.y - a.y) * s.x) / denom;
            float u = ((c.x - a.x) * r.y - (c.y - a.y) * r.x) / denom;
            if (t < 0f || t > 1f || u < 0f || u > 1f) return false;
            hit = a + r * t;
            return true;
        }

        private static bool InsidePolygon(List<Vector2> polygon, Vector2 p)
        {
            bool inside = false;
            for (int i = 0, j = polygon.Count - 1; i < polygon.Count; j = i++)
            {
                Vector2 a = polygon[i], b = polygon[j];
                if ((a.y > p.y) != (b.y > p.y) && p.x < (b.x - a.x) * (p.y - a.y) / (b.y - a.y) + a.x) inside = !inside;
            }
            return inside;
        }

        private static List<Vector2> SmoothLine(IList<Vector2> control, float spacing)
        {
            var dense = new List<Vector2>();
            for (int i = 0; i < control.Count - 1; i++)
            {
                Vector2 p0 = control[Mathf.Max(i - 1, 0)], p1 = control[i], p2 = control[i + 1], p3 = control[Mathf.Min(i + 2, control.Count - 1)];
                for (int s = 0; s < 24; s++)
                {
                    float t = s / 24f, t2 = t * t, t3 = t2 * t;
                    dense.Add(0.5f * (2f * p1 + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (-p0 + 3f * p1 - 3f * p2 + p3) * t3));
                }
            }
            dense.Add(control[control.Count - 1]);

            var result = new List<Vector2> { dense[0] };
            float need = spacing;
            for (int i = 1; i < dense.Count; i++)
            {
                Vector2 a = dense[i - 1], b = dense[i];
                float length = Vector2.Distance(a, b), pos = 0f;
                while (length - pos >= need)
                {
                    pos += need;
                    result.Add(Vector2.Lerp(a, b, pos / length));
                    need = spacing;
                }
                need -= length - pos;
            }
            if (Vector2.Distance(result[result.Count - 1], dense[dense.Count - 1]) > spacing * 0.3f) result.Add(dense[dense.Count - 1]);
            return result;
        }

        private static Rect LineBounds(List<Vector2> line) =>
            Rect.MinMaxRect(line.Min(p => p.x), line.Min(p => p.y), line.Max(p => p.x), line.Max(p => p.y));

        private static Rect Grow(Rect r, float amount) => Rect.MinMaxRect(r.xMin - amount, r.yMin - amount, r.xMax + amount, r.yMax + amount);

        // ---------------------------------------------------------------- Terreno

        private static Rect TerrainRect
        {
            get
            {
                Vector3 p = terrain.transform.position, s = terrain.terrainData.size;
                return new Rect(p.x, p.z, s.x, s.z);
            }
        }

        private static bool InsideTerrain(Rect r)
        {
            Rect t = TerrainRect;
            return r.xMin > t.xMin + 1f && r.yMin > t.yMin + 1f && r.xMax < t.xMax - 1f && r.yMax < t.yMax - 1f;
        }

        private static float GroundY(float x, float z) => terrain.SampleHeight(new Vector3(x, 0f, z)) + terrain.transform.position.y;

        private static Vector3 OnGround(Vector2 p) => new Vector3(p.x, GroundY(p.x, p.y), p.y);

        private static Vector3 Flat(Vector2 p, float y) => new Vector3(p.x, y, p.y);

        private static void PlanWater()
        {
            Rect t = TerrainRect;
            Rect inside = Rect.MinMaxRect(t.xMin + 0.5f, t.yMin + 0.5f, t.xMax - 0.5f, t.yMax - 0.5f);
            WaterLine Add(string name, IList<Vector2> control, float halfWidth, float bank, float depth, bool isRiver, bool urban)
            {
                var w = new WaterLine
                {
                    Name = name, HalfWidth = halfWidth, Bank = bank, Depth = depth, IsRiver = isRiver, Urban = urban,
                    Points = SmoothLine(control, 2f).Where(p => inside.Contains(p)).ToList()
                };
                if (w.Points.Count < 4) throw new InvalidOperationException($"'{name}' ficou fora do terreno. Ajuste os pontos em MesopotamiaMapBuilder.");
                w.Index = new LineIndex(w.Points, w.Reach + 45f);
                waters.Add(w);
                return w;
            }
            river = Add("Rio Eufrates", RiverControl, 13f, 8f, 3f, true, false);
            cityCanal = Add("Canal da Cidade", CityCanalControl, 3f, 0.6f, 1.2f, false, true);
            farmCanal = Add("Canal de Irrigação", FarmCanalControl, 1.7f, 2.4f, 0.55f, false, false);
        }

        /// <summary>
        /// Copia o terreno para um asset só desta cena (uma vez) e refaz o relevo do zero: chão plano na altura de sempre
        /// (com folga embaixo para cavar), terreno centralizado na cidade e dunas longe dela
        /// </summary>
        private static void PrepareTerrain()
        {
            TerrainData data = terrain.terrainData;
            string path = AssetDatabase.GetAssetPath(data);
            if (path != TerrainCopyPath)
            {
                // Sobrou de uma construção desfeita com Ctrl+Z: a cena não usa mais, então pode substituir
                if (AssetDatabase.LoadAssetAtPath<TerrainData>(TerrainCopyPath) != null) AssetDatabase.DeleteAsset(TerrainCopyPath);
                if (string.IsNullOrEmpty(path) || !AssetDatabase.CopyAsset(path, TerrainCopyPath))
                    throw new InvalidOperationException("Não consegui copiar o TerrainData para " + TerrainCopyPath);
                data = AssetDatabase.LoadAssetAtPath<TerrainData>(TerrainCopyPath);
                Undo.RecordObject(terrain, "Use Mesopotamia terrain");
                terrain.terrainData = data;
                var collider = terrain.GetComponent<TerrainCollider>();
                if (collider != null)
                {
                    Undo.RecordObject(collider, "Use Mesopotamia terrain");
                    collider.terrainData = data;
                }
            }

            Undo.RegisterCompleteObjectUndo(data, "Shape terrain");
            Vector3 size = data.size;
            Vector3 target = new Vector3(TerrainCenter.x - size.x * 0.5f, baseGround - TerrainRaise, TerrainCenter.y - size.z * 0.5f);
            Vector3 delta = target - terrain.transform.position;
            Undo.RecordObject(terrain.transform, "Move terrain");
            terrain.transform.position = target;
            foreach (Transform child in terrain.transform) // os filhos (muralhas e casas da cena) ficam no mesmo lugar
            {
                Undo.RecordObject(child, "Keep terrain children in place");
                child.position -= delta;
            }

            int res = data.heightmapResolution;
            var heights = new float[res, res];
            for (int z = 0; z < res; z++)
            for (int x = 0; x < res; x++)
            {
                float wx = target.x + x / (res - 1f) * size.x, wz = target.z + z / (res - 1f) * size.z;
                heights[z, x] = Mathf.Clamp01((TerrainRaise + DuneHeight(wx, wz)) / size.y);
            }
            data.SetHeights(0, 0, heights);
        }

        private static float DuneHeight(float x, float z)
        {
            float dx = Mathf.Max(SettledArea.xMin - x, 0f, x - SettledArea.xMax);
            float dz = Mathf.Max(SettledArea.yMin - z, 0f, z - SettledArea.yMax);
            float mask = Mathf.SmoothStep(0f, 1f, Mathf.Sqrt(dx * dx + dz * dz) / 90f);
            if (mask <= 0f) return 0f;
            float n = Mathf.PerlinNoise(x * 0.012f + 13f, z * 0.009f + 7f) * 0.65f + Mathf.PerlinNoise(x * 0.035f + 3f, z * 0.03f + 11f) * 0.35f;
            return mask * n * 9f;
        }

        private static void CarveWater()
        {
            TerrainData data = terrain.terrainData;
            Undo.RegisterCompleteObjectUndo(data, "Carve rivers");
            int res = data.heightmapResolution;
            float[,] heights = data.GetHeights(0, 0, res, res);
            foreach (var w in waters) Carve(heights, res, w);
            data.SetHeights(0, 0, heights);
        }

        // Leito em forma de "U" até a beira da água, depois a margem sobe suave até o chão (sempre o menor valor)
        private static void Carve(float[,] heights, int res, WaterLine water)
        {
            Vector3 size = terrain.terrainData.size, origin = terrain.transform.position;
            Rect box = Grow(LineBounds(water.Points), water.Reach + 1f);
            int x0 = Mathf.Clamp(Mathf.FloorToInt((box.xMin - origin.x) / size.x * (res - 1)), 0, res - 1);
            int x1 = Mathf.Clamp(Mathf.CeilToInt((box.xMax - origin.x) / size.x * (res - 1)), 0, res - 1);
            int z0 = Mathf.Clamp(Mathf.FloorToInt((box.yMin - origin.z) / size.z * (res - 1)), 0, res - 1);
            int z1 = Mathf.Clamp(Mathf.CeilToInt((box.yMax - origin.z) / size.z * (res - 1)), 0, res - 1);

            for (int z = z0; z <= z1; z++)
            for (int x = x0; x <= x1; x++)
            {
                Vector2 p = new Vector2(origin.x + x / (res - 1f) * size.x, origin.z + z / (res - 1f) * size.z);
                float d = water.Index.Distance(p);
                if (d > water.Reach) continue;

                float target;
                if (d <= water.HalfWidth)
                {
                    float k = d / water.HalfWidth;
                    float shape = water.Urban ? 1f - k * k * k * k : 1f - k * k; // canal de cais: fundo chato e lados retos
                    target = waterLevel - water.Depth * shape;
                }
                else target = Mathf.Lerp(waterLevel, baseGround, Mathf.SmoothStep(0f, 1f, (d - water.HalfWidth) / water.Bank));

                float current = origin.y + heights[z, x] * size.y;
                if (target < current) heights[z, x] = Mathf.Max(0f, (target - origin.y) / size.y);
            }
        }

        private const int Sand = 0, Earth = 1, Grass = 2, Mud = 3;

        private static void PaintTerrain()
        {
            TerrainData data = terrain.terrainData;
            Undo.RegisterCompleteObjectUndo(data, "Paint terrain");
            data.terrainLayers = new[]
            {
                Layer("Sand", MesopotamiaTextures.Sand, 8f, 0.05f),
                Layer("Earth", MesopotamiaTextures.Earth, 6f, 0.08f),
                Layer("Grass", MesopotamiaTextures.Grass, 5f, 0.1f),
                Layer("Mud", MesopotamiaTextures.Mud, 5f, 0.35f)
            };

            int wanted = Mathf.Clamp(Mathf.NextPowerOfTwo(Mathf.CeilToInt(data.size.x)), 512, 2048); // estradas de 3 m precisam disso
            if (data.alphamapResolution < wanted) data.alphamapResolution = wanted;

            int res = data.alphamapResolution;
            var maps = new float[res, res, 4];
            Vector3 size = data.size, origin = terrain.transform.position;
            var w = new float[4];
            Rect cityBox = LineBounds(cityPolygon);
            var roadIndex = roads.Select(r => (index: new LineIndex(r.points, r.halfWidth + 2f), r.halfWidth)).ToArray();
            Rect fieldBox = fields.Count > 0 ? Grow(Rect.MinMaxRect(fields.Min(f => f.Area.xMin), fields.Min(f => f.Area.yMin), fields.Max(f => f.Area.xMax), fields.Max(f => f.Area.yMax)), 2f) : Rect.zero;

            for (int z = 0; z < res; z++)
            {
                if (z % 64 == 0) Progress("Pintando o terreno", 0.2f + 0.14f * z / res);
                for (int x = 0; x < res; x++)
                {
                    Vector2 p = new Vector2(origin.x + (x + 0.5f) / res * size.x, origin.z + (z + 0.5f) / res * size.z);
                    w[Sand] = 1f; w[Earth] = 0f; w[Grass] = 0f; w[Mud] = 0f;

                    float variety = Mathf.PerlinNoise(p.x * 0.05f, p.y * 0.05f);
                    Blend(w, Earth, Smooth(0.55f, 0.85f, variety) * 0.35f);

                    if (cityBox.Contains(p) && InsidePolygon(cityPolygon, p)) Blend(w, Earth, 0.55f);
                    if (HarborArea.Contains(p) || EannaRect.Contains(p) || AnuRect.Contains(p)) Blend(w, Earth, 0.8f);
                    foreach (var grove in Groves)
                        if (grove.Contains(p)) { Blend(w, Grass, 0.5f); break; }

                    float wobble = (Mathf.PerlinNoise(p.x * 0.08f + 5f, p.y * 0.08f) - 0.5f) * 8f;
                    foreach (var water in waters)
                    {
                        float d = water.Index.Distance(p);
                        if (d == float.MaxValue) continue;
                        if (water.IsRiver)
                            Blend(w, Grass, (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(water.Reach * 0.7f, water.Reach + 16f + wobble, d))) * 0.9f);
                        else if (!water.Urban)
                            Blend(w, Grass, (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(2.5f, 9f, d))) * 0.8f);
                    }

                    if (fieldBox.Contains(p))
                        foreach (var f in fields)
                            if (f.Area.Contains(p))
                            {
                                // listras de plantio, verdes ou de terra arada
                                bool stripe = Mathf.Repeat((f.Area.height > f.Area.width ? p.x : p.y) * 0.9f, 1f) < 0.5f;
                                if (f.Green) Blend(w, Grass, stripe ? 0.95f : 0.75f);
                                else { Blend(w, Earth, 0.8f); Blend(w, Mud, stripe ? 0.35f : 0.1f); }
                                break;
                            }

                    foreach (var (index, halfWidth) in roadIndex)
                    {
                        float dRoad = index.Distance(p);
                        if (dRoad < halfWidth + 1f) Blend(w, Earth, 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(halfWidth - 0.3f, halfWidth + 0.9f, dRoad)));
                    }

                    foreach (var water in waters)
                    {
                        float d = water.Index.Distance(p);
                        if (d < water.HalfWidth + 1.5f) Blend(w, Mud, 1f);
                        else if (water.IsRiver && d < water.HalfWidth + 3f) Blend(w, Mud, 1f - (d - water.HalfWidth - 1.5f) / 1.5f);
                    }

                    for (int i = 0; i < 4; i++) maps[z, x, i] = w[i];
                }
            }
            data.SetAlphamaps(0, 0, maps);
        }

        /// <summary>
        /// O smoothstep do GLSL: 0 antes de <paramref name="edge0"/>, 1 depois de
        /// <paramref name="edge1"/>. O <c>Mathf.SmoothStep</c> do Unity é outra função
        /// — <c>(from, to, t)</c>, que interpola ENTRE from e to e nunca sai desse
        /// intervalo, o que achata a máscara em vez de criar uma borda.
        /// </summary>
        private static float Smooth(float edge0, float edge1, float x) =>
            Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(edge0, edge1, x));

        private static void Blend(float[] w, int layer, float amount)
        {
            amount = Mathf.Clamp01(amount);
            if (amount <= 0f) return;
            for (int i = 0; i < w.Length; i++) w[i] *= 1f - amount;
            w[layer] += amount;
        }

        private static TerrainLayer Layer(string name, Func<Texture2D> generate, float tile, float smoothness)
        {
            string path = $"{Folder}/Terrain/{name}.terrainlayer";
            var layer = AssetDatabase.LoadAssetAtPath<TerrainLayer>(path);
            if (layer != null) return layer;
            layer = new TerrainLayer
            {
                diffuseTexture = MesopotamiaTextures.GetOrCreate($"{Folder}/Textures/Terrain {name}.png", generate),
                tileSize = new Vector2(tile, tile),
                smoothness = smoothness
            };
            AssetDatabase.CreateAsset(layer, path);
            return layer;
        }

        // ---------------------------------------------------------------- Água

        private static void BuildWater(Transform parent)
        {
            var group = Group("Rio e Canais", parent);
            var riverMat = WaterMaterial("River Water", 0.7f, 0.35f);
            var canalMat = WaterMaterial("Canal Water", 0.35f, 0.5f);
            var brick = BrickMaterial("Mud Brick", MesopotamiaTextures.MudBrick);

            foreach (var w in waters)
            {
                float halfWidth = w.HalfWidth + (w.IsRiver ? 1.5f : w.Urban ? 0.3f : 0.8f);
                var mesh = SaveMesh(Ribbon(w.Points, halfWidth, w.IsRiver ? 10 : 3, waterLevel - (w.IsRiver ? 0f : 0.01f), w.Name), "Water " + w.Name);
                var obj = MeshObject(w.Name, group, mesh, w.IsRiver ? riverMat : canalMat, Vector3.zero, Quaternion.identity);
                obj.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            // Beira do rio: parede invisível (não existe nado). O topo fica abaixo do deck dos cais.
            var blocker = new GameObject("Beira do Rio (colisão invisível)");
            blocker.transform.SetParent(group, false);
            blocker.layer = 2; // Ignore Raycast: o Navegador não trata isso como parede
            blocker.AddComponent<MeshCollider>().sharedMesh = SaveMesh(EdgeWalls(river, river.HalfWidth + 0.2f, waterLevel - river.Depth - 1f, waterLevel + 0.5f, null), "River Blocker");

            // Canal da cidade: cais de tijolo dos dois lados, com mureta, abrindo só nas pontes
            var quay = new MeshBuilder();
            QuayWalls(quay, cityCanal);
            MeshObject("Cais do Canal", group, SaveMesh(quay.ToMesh("City Canal Quays", true), "City Canal Quays"), brick, Vector3.zero, Quaternion.identity, true);
        }

        private static Material WaterMaterial(string name, float flowSpeed, float silt) => GetMaterial(name, () =>
        {
            var m = new Material(Shader.Find("Atlas/Mesopotamia/River Water"));
            m.SetFloat("_FlowSpeed", flowSpeed);
            m.SetFloat("_SiltAmount", silt);
            m.EnableKeyword("_REFRACTION_ON");
            return m;
        });

        /// <summary>Faixa de água seguindo a linha. UV.x = metros rio abaixo, UV.y = metros para o lado (o shader usa isso para a correnteza)</summary>
        private static Mesh Ribbon(List<Vector2> line, float halfWidth, int across, float y, string name)
        {
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var tangents = new List<Vector4>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();
            float travelled = 0f;
            for (int i = 0; i < line.Count; i++)
            {
                if (i > 0) travelled += Vector2.Distance(line[i - 1], line[i]);
                Vector2 t = Tangent(line, i), r = RightOf(t);
                for (int k = 0; k <= across; k++)
                {
                    float v = Mathf.Lerp(-halfWidth, halfWidth, (float)k / across);
                    Vector2 p = line[i] + r * v;
                    vertices.Add(new Vector3(p.x, y, p.y));
                    normals.Add(Vector3.up);
                    tangents.Add(new Vector4(t.x, 0f, t.y, 1f));
                    uvs.Add(new Vector2(travelled, v));
                }
            }
            int stride = across + 1;
            for (int i = 0; i < line.Count - 1; i++)
            for (int k = 0; k < across; k++)
            {
                int a = i * stride + k, b = a + 1, c = a + stride, d = c + 1;
                triangles.AddRange(new[] { a, c, b, b, c, d });
            }
            var mesh = new Mesh { name = name };
            mesh.indexFormat = vertices.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetTangents(tangents);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>Paredes verticais (dupla face) dos dois lados da linha; skip(i) pula o segmento i</summary>
        private static Mesh EdgeWalls(WaterLine water, float offset, float bottom, float top, Func<Vector2, bool> skip)
        {
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            var line = water.Points;
            for (int side = -1; side <= 1; side += 2)
            for (int i = 0; i < line.Count - 1; i++)
            {
                Vector2 a = line[i] + RightOf(Tangent(line, i)) * (offset * side);
                Vector2 b = line[i + 1] + RightOf(Tangent(line, i + 1)) * (offset * side);
                if (skip != null && (skip(a) || skip(b))) continue;
                int n = vertices.Count;
                vertices.Add(new Vector3(a.x, bottom, a.y));
                vertices.Add(new Vector3(a.x, top, a.y));
                vertices.Add(new Vector3(b.x, top, b.y));
                vertices.Add(new Vector3(b.x, bottom, b.y));
                triangles.AddRange(new[] { n, n + 1, n + 2, n, n + 2, n + 3, n, n + 2, n + 1, n, n + 3, n + 2 });
            }
            var mesh = new Mesh { name = water.Name + " Edge" };
            mesh.indexFormat = vertices.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>Muro de cais (do leito até o chão) + mureta de 60 cm, nos dois lados do canal da cidade</summary>
        private static void QuayWalls(MeshBuilder mb, WaterLine water)
        {
            var line = water.Points;
            float bottom = waterLevel - water.Depth - 0.2f, ground = baseGround, parapet = baseGround + 0.6f;
            for (int side = -1; side <= 1; side += 2)
            for (int i = 0; i < line.Count - 1; i++)
            {
                Vector2 a = line[i] + RightOf(Tangent(line, i)) * ((water.HalfWidth + 0.15f) * side);
                Vector2 b = line[i + 1] + RightOf(Tangent(line, i + 1)) * ((water.HalfWidth + 0.15f) * side);
                Vector2 mid = (a + b) * 0.5f, dir = b - a;
                float length = dir.magnitude;
                if (length < 0.01f || !TerrainRect.Contains(mid)) continue;
                if (river.Index.Distance(mid) < river.HalfWidth + 2f) continue; // a boca do canal já é o rio
                Quaternion rot = Quaternion.LookRotation(new Vector3(dir.x, 0f, dir.y));
                Vector2 flow = Tangent(line, i);
                // Embaixo da ponte o cais fica na altura do chão, para dar para subir na ponte
                bool underBridge = bridges.Any(br => br.OverWater == water &&
                    Mathf.Abs(Vector2.Dot(mid - br.Center, flow)) < br.Width * 0.5f / Mathf.Max(0.45f, Mathf.Abs(br.Dir.x * flow.y - br.Dir.y * flow.x)) + 0.3f &&
                    Vector2.Distance(mid, br.Center) < br.Length);
                float top = underBridge ? ground : parapet;
                mb.Box(new Vector3(mid.x, (bottom + top) * 0.5f, mid.y), new Vector3(0.5f, top - bottom, length + 0.05f), rot, Color.white);
            }
        }

        // ---------------------------------------------------------------- Assets e objetos

        private static Transform Group(string name, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go.transform;
        }

        private static Material GetMaterial(string name, Func<Material> create)
        {
            if (materials.TryGetValue(name, out var cached)) return cached;
            string path = $"{Folder}/Materials/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = create();
                AssetDatabase.CreateAsset(material, path);
            }
            materials[name] = material;
            return material;
        }

        private static Material LitColor(string name, Color color, float smoothness = 0.12f) => GetMaterial(name, () =>
        {
            var m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Smoothness", smoothness);
            return m;
        });

        private static Material TexturedMaterial(string name, Func<Texture2D> albedo, string normalName, Func<Texture2D> normal, float smoothness) => GetMaterial(name, () =>
        {
            var m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            m.SetTexture("_BaseMap", MesopotamiaTextures.GetOrCreate($"{Folder}/Textures/{name}.png", albedo));
            if (normal != null)
            {
                m.SetTexture("_BumpMap", MesopotamiaTextures.GetOrCreate($"{Folder}/Textures/{normalName}.png", normal, true));
                m.EnableKeyword("_NORMALMAP");
            }
            m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_Smoothness", smoothness);
            return m;
        });

        private static Material BrickMaterial(string name, Func<Texture2D> albedo) =>
            TexturedMaterial(name, albedo, "Brick Normal", MesopotamiaTextures.BrickNormal, 0.08f);

        private static Material VertexMaterial(string name, float wind) => GetMaterial(name, () =>
        {
            var m = new Material(Shader.Find("Atlas/Mesopotamia/Vertex Color Lit (Wind)"));
            m.SetFloat("_WindStrength", wind);
            m.enableInstancing = true;
            return m;
        });

        /// <summary>Salva o mesh como asset; se já existir, atualiza o mesmo arquivo (as referências continuam valendo)</summary>
        private static Mesh SaveMesh(Mesh mesh, string fileName)
        {
            string path = $"{Folder}/Meshes/{fileName}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing == null)
            {
                AssetDatabase.CreateAsset(mesh, path);
                return mesh;
            }
            mesh.name = existing.name;
            EditorUtility.CopySerialized(mesh, existing);
            Object.DestroyImmediate(mesh);
            EditorUtility.SetDirty(existing);
            return existing;
        }

        private static GameObject MeshObject(string name, Transform parent, Mesh mesh, Material material, Vector3 position, Quaternion rotation,
            bool collider = false, bool staticBatch = true)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(position, rotation);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = material;
            if (collider) go.AddComponent<MeshCollider>().sharedMesh = mesh;
            // Vegetação repetida fica melhor sem static batching (senão vira um mesh gigante na memória)
            GameObjectUtility.SetStaticEditorFlags(go, staticBatch ? StaticEditorFlags.BatchingStatic : 0);
            return go;
        }

        private static GameObject LoadModel(string path)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (model == null) Debug.LogWarning("[Mesopotamia] Modelo não encontrado: " + path);
            return model;
        }

        /// <summary>Caixa dos renderers do modelo com escala 1, sem rotação, com o pivô na origem</summary>
        private static Bounds LocalBounds(string path)
        {
            if (modelBounds.TryGetValue(path, out var cached)) return cached;
            var model = LoadModel(path);
            if (model == null) return new Bounds(Vector3.zero, Vector3.one);
            var temp = (GameObject)PrefabUtility.InstantiatePrefab(model);
            temp.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            temp.transform.localScale = Vector3.one;
            Bounds b = RendererBounds(temp);
            Object.DestroyImmediate(temp);
            modelBounds[path] = b;
            return b;
        }

        private static Bounds RendererBounds(GameObject go)
        {
            var renderers = go.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
            Bounds b = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
            return b;
        }

        /// <summary>Retângulo no chão ocupado pelo modelo, com o CENTRO VISUAL dele em "center" (não o pivô)</summary>
        private static Rect Footprint(string path, Vector2 center, float yaw, Vector3 scale, float margin = 0f)
        {
            Bounds b = LocalBounds(path);
            float ex = b.extents.x * Mathf.Abs(scale.x), ez = b.extents.z * Mathf.Abs(scale.z);
            float rad = yaw * Mathf.Deg2Rad, c = Mathf.Abs(Mathf.Cos(rad)), s = Mathf.Abs(Mathf.Sin(rad));
            float hx = c * ex + s * ez + margin, hz = s * ex + c * ez + margin;
            return new Rect(center.x - hx, center.y - hz, hx * 2f, hz * 2f);
        }

        /// <summary>
        /// Instancia um modelo dos pacotes com o centro visual em "center" (os pivôs dos pacotes nem sempre ficam no meio),
        /// apoia no chão pelo ponto mais baixo embaixo dele e opcionalmente põe colisão
        /// </summary>
        private static GameObject PlaceModel(string path, Transform parent, Vector2 center, float yaw, Vector3 scale, bool colliders, float sink = 0.08f)
        {
            var model = LoadModel(path);
            if (model == null) return null;
            Bounds local = LocalBounds(path);
            Quaternion rotation = Quaternion.Euler(0f, yaw, 0f);
            Vector3 pivotOffset = rotation * new Vector3(local.center.x * scale.x, 0f, local.center.z * scale.z);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(model, parent);
            go.transform.SetPositionAndRotation(new Vector3(center.x, baseGround, center.y) - pivotOffset, rotation);
            go.transform.localScale = scale;
            Ground(go, sink);
            if (colliders)
                foreach (var filter in go.GetComponentsInChildren<MeshFilter>())
                    if (filter.sharedMesh != null && filter.GetComponent<Collider>() == null)
                        filter.gameObject.AddComponent<MeshCollider>().sharedMesh = filter.sharedMesh;
            foreach (var t in go.GetComponentsInChildren<Transform>())
                GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic);
            return go;
        }

        private static void Ground(GameObject go, float sink)
        {
            Bounds b = RendererBounds(go);
            float lowest = float.MaxValue;
            foreach (float x in new[] { b.min.x, b.center.x, b.max.x })
            foreach (float z in new[] { b.min.z, b.center.z, b.max.z })
                lowest = Mathf.Min(lowest, GroundY(x, z));
            go.transform.position += Vector3.up * (lowest - sink - b.min.y);
        }

        // ---------------------------------------------------------------- Luz e atmosfera

        private static void ApplyAtmosphere()
        {
            Light sun = RenderSettings.sun;
            if (sun == null) sun = Object.FindObjectsByType<Light>(FindObjectsSortMode.None).FirstOrDefault(l => l.type == LightType.Directional);
            if (sun != null)
            {
                Undo.RecordObject(sun, "Desert sun");
                Undo.RecordObject(sun.transform, "Desert sun");
                sun.color = new Color(1f, 0.88f, 0.72f); // fim de tarde, sombras longas
                sun.intensity = 1.4f;
                sun.shadows = LightShadows.Soft;
                sun.transform.rotation = Quaternion.Euler(32f, -40f, 0f);
            }

            // Névoa de poeira no horizonte (também esconde a borda do terreno)
            var renderSettings = typeof(RenderSettings).GetMethod("GetRenderSettings", BindingFlags.Static | BindingFlags.NonPublic)?.Invoke(null, null) as Object;
            if (renderSettings != null) Undo.RecordObject(renderSettings, "Desert fog");
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.84f, 0.77f, 0.66f);
            RenderSettings.fogStartDistance = 120f;
            RenderSettings.fogEndDistance = 650f;

            // O shader da água precisa da profundidade e da cor da cena
            foreach (var cam in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None))
            {
                if (!cam.CompareTag("MainCamera")) continue;
                var data = cam.GetUniversalAdditionalCameraData();
                Undo.RecordObject(data, "Water needs depth");
                data.requiresDepthTexture = true;
                data.requiresColorTexture = true;
                if (cam.farClipPlane < 900f)
                {
                    Undo.RecordObject(cam, "See the whole city");
                    cam.farClipPlane = 900f;
                }
            }
        }
    }
}

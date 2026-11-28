using System.Collections.Generic;
using Atlas.Core;
using Atlas.Dialogue;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace Atlas.UI
{
    /// <summary>
    /// Where the tracked quest step wants the player to go, from plain inputs so it can be tested without a scene
    /// session. First match wins: the giver of a missing mission item, a minigame station, someone whose dialogue
    /// reaches the node, the point of interest that triggers it. Objects that are inactive or disabled are skipped
    /// (an NPC hidden until a node, for instance).
    /// </summary>
    public static class QuestTrailTargets
    {
        public static bool Find(QuestNodeDefinition node, QuestState state, Vector3 from,
            IReadOnlyList<InteractableTarget> targets, IReadOnlyList<MinigameStation> stations,
            IReadOnlyList<PointOfInterestTrigger> pois, out Vector3 position)
        {
            position = default;
            if (node == null || state == null) return false;

            string missing = null;
            if (node.removesItems != null)
                foreach (var id in node.removesItems)
                    if (!state.Has(id)) { missing = id; break; }
            if (missing != null && Nearest(targets, from, t => Grants(t.dialogue, state, missing), out position)) return true;

            if (stations != null)
                foreach (var s in stations)
                    if (s != null && s.isActiveAndEnabled && s.solvesNode == node.id) { position = s.transform.position; return true; }

            if (Nearest(targets, from, t => Reaches(t, node.id), out position)) return true;

            if (!string.IsNullOrEmpty(node.triggerPoiId) && pois != null)
                foreach (var p in pois)
                    if (p != null && p.isActiveAndEnabled && p.Data != null && p.Data.id == node.triggerPoiId)
                    {
                        position = p.TryGetComponent(out Collider c) ? c.bounds.center : p.transform.position;
                        return true;
                    }
            return false;
        }

        private static bool Nearest(IReadOnlyList<InteractableTarget> targets, Vector3 from,
            System.Func<InteractableTarget, bool> match, out Vector3 position)
        {
            position = default;
            if (targets == null) return false;
            float best = float.MaxValue;
            bool found = false;
            foreach (var t in targets)
            {
                if (t == null || !t.isActiveAndEnabled || t.dialogue == null || !match(t)) continue;
                var d = t.transform.position - from;
                d.y = 0f;
                if (d.sqrMagnitude >= best) continue;
                best = d.sqrMagnitude;
                position = t.transform.position;
                found = true;
            }
            return found;
        }

        /// <summary>An opener or option that hands over <paramref name="item"/> and is visible right now.</summary>
        private static bool Grants(DialogueAsset dialogue, QuestState state, string item)
        {
            bool Offers(DialogueChoice c) =>
                c != null && c.grantsItems != null && System.Array.IndexOf(c.grantsItems, item) >= 0 &&
                ChoiceRequirements.Met(state, c.requiresItems, c.requiresFlags, c.requiresNodes);
            return AnyChoice(dialogue, Offers);
        }

        private static bool Reaches(InteractableTarget target, string nodeId)
        {
            if (AnyChoice(target.dialogue, c => c != null && c.reachesNodes != null && System.Array.IndexOf(c.reachesNodes, nodeId) >= 0))
                return true;
            // "Talk to anyone" nodes (uruk.news, vale.news) are reached by the trigger on the NPC, not by a choice.
            return target.TryGetComponent(out QuestNpcTrigger trigger) && trigger.reachesNodes != null &&
                   System.Array.IndexOf(trigger.reachesNodes, nodeId) >= 0;
        }

        private static bool AnyChoice(DialogueAsset dialogue, System.Func<DialogueChoice, bool> match)
        {
            if (dialogue.openers != null)
                foreach (var o in dialogue.openers)
                    if (match(o)) return true;
            if (dialogue.nodes != null)
                foreach (var n in dialogue.nodes)
                    if (n?.choices != null)
                        foreach (var c in n.choices)
                            if (match(c)) return true;
            return false;
        }
    }

    /// <summary>
    /// A guide to the tracked quest step, on demand: press V (or D-pad up) and, for a few seconds, a bright point runs
    /// along the ground from the player's feet to the destination, leaving a soft dashed line that flows towards it;
    /// at the end a beacon pings like the globe's region markers. Then the tail draws in after it and everything
    /// fades. It never stays on screen: it is there to let the player find their bearings, not to walk them.
    /// <para>
    /// Sits on the Level Session object. World-space, not a HUD: thin, Navin's cyan, nothing scales on screen.
    /// </para>
    /// </summary>
    public sealed class QuestTrail : MonoBehaviour
    {
        public static QuestTrail Instance { get; private set; }

        [Tooltip("How long the trail stays once drawn, in seconds (the draw-in and the fade come on top).")]
        [Min(1f)] public float visibleSeconds = 5f;
        [Tooltip("Seconds for the point to run from the player to the destination (longer paths run faster).")]
        [Min(0.1f)] public float drawSeconds = 1.1f;
        [Min(0.1f)] public float fadeSeconds = 0.9f;
        [Tooltip("The trail closes when the player is this close to the destination.")]
        public float hideDistance = 3f;
        public float repathSeconds = 0.4f;
        public float width = 0.13f;
        [Tooltip("Height above the ground, in metres.")]
        public float lift = 0.07f;
        [Tooltip("Dash flow towards the destination, in dashes per second.")]
        public float scrollSpeed = 0.9f;
        [Tooltip("One dash every this many metres.")]
        public float dashLength = 0.9f;

        private const float PointSpacing = 0.8f;
        private const float PingSeconds = 1.6f;

        private enum Phase { Hidden, Drawing, Holding, Fading }

        private LevelSession session;
        private PlayerController player;
        private Material material, plain;
        private LineRenderer line, head, ring, diamond, beam;
        private NavMeshPath path;
        private readonly List<Vector3> points = new List<Vector3>();
        private readonly List<float> along = new List<float>();
        private readonly List<Vector3> visible = new List<Vector3>();
        private List<InteractableTarget> targets;
        private List<MinigameStation> stations;
        private List<PointOfInterestTrigger> pois;
        private bool dirty = true, warned;
        private QuestNodeDefinition step;
        private Phase phase;
        private float phaseTime, repathIn, length;
        private Vector3 end;

        public bool IsShowing => phase != Phase.Hidden;

        private static bool GuidePressed =>
            Keyboard.current?.vKey.wasPressedThisFrame == true || Gamepad.current?.dpad.up.wasPressedThisFrame == true;

        private void Awake() => Instance = this;

        private void Start()
        {
            session = LevelSession.Current;
            if (session == null) { enabled = false; return; }
            var s = session.State;
            s.NodeReached += OnChanged;
            s.TrackedChanged += OnChanged;
            s.ItemAdded += OnChanged;
            s.ItemCarried += OnChanged;
            s.ItemRemoved += OnChanged;
            s.ItemDiscarded += OnChanged;
            Build();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            var s = session != null ? session.State : null;
            if (s != null)
            {
                s.NodeReached -= OnChanged;
                s.TrackedChanged -= OnChanged;
                s.ItemAdded -= OnChanged;
                s.ItemCarried -= OnChanged;
                s.ItemRemoved -= OnChanged;
                s.ItemDiscarded -= OnChanged;
            }
            if (material != null) Destroy(material.mainTexture);
            Destroy(material);
            Destroy(plain);
        }

        private void OnChanged(string _) => dirty = true;

        /// <summary>
        /// Where the tracked step wants the player now, or false when there is nowhere to point (choosing a path,
        /// the duel). The tracker uses it for the distance and the "[V] Guiar" hint.
        /// </summary>
        public bool TryGetDestination(out Vector3 destination)
        {
            destination = default;
            if (session == null || session.Definition == null || Player() == null) return false;
            var current = QuestProgress.Tracker(session.Definition, session.State)?.Step;
            if (current == null) return false;
            if (dirty) Rescan();
            return QuestTrailTargets.Find(current, session.State, player.transform.position, targets, stations, pois, out destination);
        }

        private PlayerController Player()
        {
            if (player == null) player = FindFirstObjectByType<PlayerController>();
            return player;
        }

        // ------------------------------------------------------------ the loop

        private void Update()
        {
            if (line == null || Player() == null || session.Definition == null) return;
            var pos = player.transform.position;

            if (Blocked())
            {
                if (phase == Phase.Drawing || phase == Phase.Holding) Begin(Phase.Fading);
            }
            else if (GuidePressed) TryShow(pos);

            if (phase == Phase.Hidden) return;
            float dt = Time.unscaledDeltaTime; // the fade finishes even if the pause menu opened mid-way
            phaseTime += dt;

            if (phase != Phase.Fading)
            {
                repathIn -= dt;
                if (repathIn <= 0f)
                {
                    repathIn = repathSeconds;
                    var current = QuestProgress.Tracker(session.Definition, session.State)?.Step;
                    if (current == null || current.id != step.id || !Refresh(pos)) Begin(Phase.Fading);
                }
            }

            switch (phase)
            {
                case Phase.Drawing:
                    if (phaseTime >= DrawTime) Begin(Phase.Holding);
                    break;
                case Phase.Holding:
                    if (phaseTime >= visibleSeconds) Begin(Phase.Fading);
                    break;
                case Phase.Fading:
                    if (phaseTime >= fadeSeconds) { Begin(Phase.Hidden); Show(false); return; }
                    break;
            }
            Draw();
        }

        // Dialogue, minigame and battle hold the player; pause stops time.
        private bool Blocked() =>
            BattleStatus.InBattle || MinigameStatus.OwnsInput || Time.timeScale <= 0f ||
            player.IsDialogueActive || player.ScriptedControl;

        private void TryShow(Vector3 pos)
        {
            step = QuestProgress.Tracker(session.Definition, session.State)?.Step;
            if (step == null || !Refresh(pos)) return;
            // Pressing again while it is up redraws it from where the player stands now.
            Begin(Phase.Drawing);
            repathIn = repathSeconds;
            Show(true);
        }

        private void Begin(Phase next)
        {
            phase = next;
            phaseTime = 0f;
        }

        // A long path runs faster, so a 300 m walk does not keep the player waiting for the beacon.
        private float DrawTime => Mathf.Clamp(drawSeconds * Mathf.Sqrt(Mathf.Max(length, 1f) / 40f), 0.6f, 2f);

        // ------------------------------------------------------------ drawing

        private void Draw()
        {
            // Reveal: an ease-out run from the feet to the end. Fade: the tail draws in after the head, everything dims.
            float reveal = 1f, trim = 0f, alpha = 1f;
            if (phase == Phase.Drawing)
            {
                reveal = EaseOut(Mathf.Clamp01(phaseTime / DrawTime));
                alpha = Smooth(Mathf.Clamp01(phaseTime / 0.25f));
            }
            else if (phase == Phase.Fading)
            {
                float f = Mathf.Clamp01(phaseTime / fadeSeconds);
                trim = EaseIn(f) * 0.85f;
                alpha = 1f - f * f;
            }

            Slice(trim * length, reveal * length);
            line.positionCount = visible.Count;
            line.SetPositions(visible.ToArray());
            material.color = new Color(1f, 1f, 1f, alpha);
            material.mainTextureOffset = new Vector2(-Time.unscaledTime * scrollSpeed, 0f);

            // The head: a short bright stroke riding the front of the reveal.
            bool running = phase == Phase.Drawing && reveal < 0.995f && visible.Count >= 2;
            head.enabled = running;
            if (running)
            {
                var tip = visible[visible.Count - 1];
                var back = visible[Mathf.Max(0, visible.Count - 3)];
                head.SetPosition(0, Vector3.Lerp(back, tip, 0.3f));
                head.SetPosition(1, tip + Vector3.up * 0.01f);
            }

            // The beacon wakes as the head arrives, and pings until the trail is gone.
            float arrive = phase == Phase.Drawing ? Mathf.Clamp01((reveal - 0.85f) / 0.15f) : 1f;
            Beacon(alpha * Smooth(arrive));
        }

        private void Beacon(float alpha)
        {
            bool on = alpha > 0.01f;
            ring.enabled = diamond.enabled = beam.enabled = on;
            if (!on) return;
            float t = Time.unscaledTime;

            // Sonar ping on the ground: grows and fades, like the region markers on the globe.
            float ping = Mathf.Repeat(t / PingSeconds, 1f);
            float radius = Mathf.Lerp(0.25f, 1.6f, EaseOut(ping));
            for (int i = 0; i < ring.positionCount; i++)
            {
                float a = i / (float)ring.positionCount * Mathf.PI * 2f;
                ring.SetPosition(i, end + new Vector3(Mathf.Cos(a) * radius, 0.03f, Mathf.Sin(a) * radius));
            }
            Tint(ring, alpha * (1f - ping) * 0.9f, alpha * (1f - ping) * 0.9f);

            // A small diamond hovering over the spot, turning slowly and breathing.
            float bob = Mathf.Sin(t * 2.2f) * 0.08f;
            var centre = end + Vector3.up * (1.55f + bob);
            var side = Quaternion.Euler(0f, t * 50f, 0f) * Vector3.right * 0.17f;
            diamond.SetPosition(0, centre + side);
            diamond.SetPosition(1, centre + Vector3.up * 0.26f);
            diamond.SetPosition(2, centre - side);
            diamond.SetPosition(3, centre - Vector3.up * 0.26f);
            float breathe = alpha * (0.75f + 0.25f * Mathf.Sin(t * 4f));
            Tint(diamond, breathe, breathe);

            // A thin shaft of light, strongest at the ground, so the spot reads from far away.
            beam.SetPosition(0, end + Vector3.up * 0.02f);
            beam.SetPosition(1, end + Vector3.up * 3.2f);
            Tint(beam, alpha * 0.55f, 0f);
        }

        private static void Tint(LineRenderer r, float startAlpha, float endAlpha)
        {
            var s = r.startColor;
            var e = r.endColor;
            r.startColor = new Color(s.r, s.g, s.b, startAlpha);
            r.endColor = new Color(e.r, e.g, e.b, endAlpha);
        }

        /// <summary>The part of the path between two distances from the player, cut exactly at both ends.</summary>
        private void Slice(float from, float to)
        {
            visible.Clear();
            if (points.Count < 2 || to <= from) return;
            visible.Add(PointAt(from));
            for (int i = 0; i < points.Count; i++)
                if (along[i] > from && along[i] < to) visible.Add(points[i]);
            visible.Add(PointAt(to));
        }

        private Vector3 PointAt(float distance)
        {
            for (int i = 1; i < points.Count; i++)
                if (along[i] >= distance)
                {
                    float span = along[i] - along[i - 1];
                    return Vector3.Lerp(points[i - 1], points[i], span > 0f ? (distance - along[i - 1]) / span : 0f);
                }
            return points[points.Count - 1];
        }

        private static float EaseOut(float x) => 1f - (1f - x) * (1f - x) * (1f - x);
        private static float EaseIn(float x) => x * x;
        private static float Smooth(float x) => x * x * (3f - 2f * x);

        // ------------------------------------------------------------ path

        /// <summary>Finds the destination and the path from the player. False: nowhere to point, or already there.</summary>
        private bool Refresh(Vector3 from)
        {
            if (dirty) Rescan();
            if (!QuestTrailTargets.Find(step, session.State, from, targets, stations, pois, out var target)) return false;
            var flat = target - from;
            flat.y = 0f;
            if (flat.magnitude < hideDistance) return false;
            return BuildPath(from, target);
        }

        private void Rescan()
        {
            dirty = false;
            targets = new List<InteractableTarget>(FindObjectsByType<InteractableTarget>(FindObjectsInactive.Include, FindObjectsSortMode.None));
            stations = new List<MinigameStation>(FindObjectsByType<MinigameStation>(FindObjectsInactive.Include, FindObjectsSortMode.None));
            pois = new List<PointOfInterestTrigger>(FindObjectsByType<PointOfInterestTrigger>(FindObjectsInactive.Include, FindObjectsSortMode.None));
        }

        private bool BuildPath(Vector3 from, Vector3 to)
        {
            if (!NavMesh.SamplePosition(from, out var a, 6f, NavMesh.AllAreas) ||
                !NavMesh.SamplePosition(to, out var b, 6f, NavMesh.AllAreas))
            {
                if (!warned) { warned = true; Debug.Log("[QuestTrail] no NavMesh near the player or the destination; run Atlas > Quest Trail > Add To Current Scene."); }
                return false;
            }
            path ??= new NavMeshPath();
            if (!NavMesh.CalculatePath(a.position, b.position, NavMesh.AllAreas, path) ||
                path.status == NavMeshPathStatus.PathInvalid) return false;
            var corners = path.corners;
            if (corners.Length < 2) return false;

            int mask = ~((1 << LayerMask.NameToLayer("Player")) | (1 << LayerMask.NameToLayer("UI")));
            points.Clear();
            along.Clear();
            // Start from the feet, not from the NavMesh's edge a few centimetres away.
            Add(Ground(new Vector3(from.x, corners[0].y, from.z), mask));
            for (int i = 1; i < corners.Length; i++)
            {
                var start = corners[i - 1];
                float span = Vector3.Distance(start, corners[i]);
                int steps = Mathf.Max(1, Mathf.CeilToInt(span / PointSpacing));
                for (int s = 1; s <= steps; s++)
                    Add(Ground(Vector3.Lerp(start, corners[i], s / (float)steps), mask));
            }
            length = along[along.Count - 1];
            end = points[points.Count - 1];
            return length > 0.5f;
        }

        private void Add(Vector3 p)
        {
            along.Add(points.Count == 0 ? 0f : along[along.Count - 1] + Vector3.Distance(points[points.Count - 1], p));
            points.Add(p);
        }

        private Vector3 Ground(Vector3 p, int mask)
        {
            // Start only a metre up: a roof or an archway above the path must not catch the ray.
            if (Physics.Raycast(p + Vector3.up, Vector3.down, out var hit, 3f, mask, QueryTriggerInteraction.Ignore))
                p.y = hit.point.y;
            p.y += lift;
            return p;
        }

        // ------------------------------------------------------------ build

        private void Show(bool on)
        {
            line.enabled = on;
            if (!on) head.enabled = ring.enabled = diamond.enabled = beam.enabled = false;
        }

        private void Build()
        {
            // Soft dashes: a smooth bump rather than a hard on/off, so the line reads as light, not as tape.
            var tex = new Texture2D(32, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear };
            for (int i = 0; i < 32; i++)
            {
                float bump = Mathf.Clamp01(Mathf.Sin(i / 31f * Mathf.PI) * 1.6f - 0.25f);
                tex.SetPixel(i, 0, new Color(1f, 1f, 1f, Mathf.Lerp(0.18f, 1f, bump)));
            }
            tex.Apply();
            // Sprites/Default: alpha-blended, vertex colour times texture, no lighting, and it renders in URP as is.
            material = new Material(Shader.Find("Sprites/Default")) { mainTexture = tex, color = Color.white };
            plain = new Material(Shader.Find("Sprites/Default")) { color = Color.white };

            var accent = HoloStyle.Accent;
            line = Ribbon("Quest Trail", material, width, LineTextureMode.Tile, accent);
            line.textureScale = new Vector2(1f / Mathf.Max(0.2f, dashLength), 1f);
            line.colorGradient = Fade(accent, (0f, 0f), (0.06f, 0.6f), (0.85f, 0.55f), (1f, 0.3f));
            // Tapered: a hairline at the feet, full in the middle, slimmer at the end.
            line.widthCurve = new AnimationCurve(new Keyframe(0f, 0.25f), new Keyframe(0.08f, 1f), new Keyframe(1f, 0.7f));

            head = Ribbon("Quest Trail Head", plain, width * 2.2f, LineTextureMode.Stretch, Color.Lerp(accent, Color.white, 0.6f));
            head.positionCount = 2;
            head.colorGradient = Fade(Color.Lerp(accent, Color.white, 0.6f), (0f, 0f), (1f, 0.95f));

            ring = Ribbon("Quest Trail Ping", plain, 0.05f, LineTextureMode.Stretch, accent);
            ring.positionCount = 48;
            ring.loop = true;

            diamond = Ribbon("Quest Trail Marker", plain, 0.045f, LineTextureMode.Stretch, Color.Lerp(accent, Color.white, 0.35f));
            diamond.alignment = LineAlignment.View;
            diamond.positionCount = 4;
            diamond.loop = true;

            beam = Ribbon("Quest Trail Beam", plain, 0.08f, LineTextureMode.Stretch, accent);
            beam.alignment = LineAlignment.View;
            beam.positionCount = 2;
            beam.widthCurve = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0.3f));

            Show(false);
        }

        private LineRenderer Ribbon(string name, Material mat, float w, LineTextureMode mode, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.rotation = Quaternion.Euler(90f, 0f, 0f); // TransformZ alignment: ground ribbons face up
            var r = go.AddComponent<LineRenderer>();
            r.useWorldSpace = true;
            r.alignment = LineAlignment.TransformZ;
            r.textureMode = mode;
            r.widthMultiplier = w;
            r.numCornerVertices = 3;
            r.numCapVertices = 3;
            r.sharedMaterial = mat;
            r.startColor = r.endColor = color;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            r.enabled = false;
            return r;
        }

        private static Gradient Fade(Color color, params (float time, float alpha)[] alphas)
        {
            var g = new Gradient();
            var keys = new GradientAlphaKey[alphas.Length];
            for (int i = 0; i < alphas.Length; i++) keys[i] = new GradientAlphaKey(alphas[i].alpha, alphas[i].time);
            g.SetKeys(new[] { new GradientColorKey(color, 0f), new GradientColorKey(color, 1f) }, keys);
            return g;
        }
    }
}

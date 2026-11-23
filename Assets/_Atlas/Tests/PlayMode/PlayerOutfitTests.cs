using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Atlas.Exploration;
using Atlas.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

/// <summary>
/// End to end in the real levels: the outfit plays the intro and releases control, runs (W), sprints (Shift+W)
/// and stops with its feet planted, and the pause menu raises the outfit's tablet arm.
/// Set the environment variable ATLAS_PLAYER_CAPTURE to a folder to save game-camera and side-camera frames.
/// </summary>
public sealed class PlayerOutfitTests
{
    private struct Sample
    {
        public float time;
        public Vector3 left, right, root;
        public float leftHeight, rightHeight, speed, lean;
    }

#if UNITY_EDITOR
    private InputSettings.EditorInputBehaviorInPlayMode previousEditorInput;
#endif
    private InputSettings.BackgroundBehavior previousBackground;
    private string captureDir;
    private int previousFrameRate;
    private Camera sideCamera;
    private RenderTexture target;
    private Texture2D readback;

    [UnitySetUp]
    public IEnumerator SetUp()
    {
#if UNITY_EDITOR
        previousEditorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
        InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
        previousBackground = InputSystem.settings.backgroundBehavior;
        InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        captureDir = Environment.GetEnvironmentVariable("ATLAS_PLAYER_CAPTURE");
        previousFrameRate = Application.targetFrameRate;
        Application.targetFrameRate = 60; // batch mode is uncapped; keep frame times like a game
        yield return null;
    }

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        Time.timeScale = 1f;
        Application.targetFrameRate = previousFrameRate;
#if UNITY_EDITOR
        InputSystem.settings.editorInputBehaviorInPlayMode = previousEditorInput;
#endif
        InputSystem.settings.backgroundBehavior = previousBackground;
        if (target != null) Object.Destroy(target);
        if (readback != null) Object.Destroy(readback);
        yield return null;
    }

    [UnityTest]
    public IEnumerator GreekOutfitInGreece() => Play("Greece", "Greek");

    [UnityTest]
    public IEnumerator MesoOutfitInMesopotamia() => Play("Mesopotamia", "Meso");

    [UnityTest]
    public IEnumerator JapanOutfitInJapan() => Play("Japan", "Japan");

    [UnityTest]
    public IEnumerator BrazilOutfitInBrazil() => Play("Brazil", "Brazil");

    private IEnumerator Play(string scene, string outfit)
    {
        yield return SceneManager.LoadSceneAsync(scene);
        var player = Object.FindFirstObjectByType<PlayerController>(FindObjectsInactive.Include);
        Assert.NotNull(player, "player");
        var visual = player.GetComponentInChildren<PlayerCharacterVisual>();
        Assert.NotNull(visual, $"{scene} has no outfit visual");
        StringAssert.StartsWith(outfit, visual.name);
        Assert.AreSame(visual.Animator, player.Animator, "PlayerController must drive the outfit Animator");
        Assert.IsTrue(visual.Animator.isHuman);
        Assert.IsFalse(player.GetComponent<Animator>().enabled, "placeholder Animator must be off");
        Assert.IsTrue(visual.hideRenderers.All(r => r == null || !r.enabled), "placeholder renderers must be hidden");

        // Intro: the outfit's intro clip fires EndIntro, which hands control to the player.
        PrepareCapture(player);
        var camera = Object.FindFirstObjectByType<ThirdPersonCameraController>(FindObjectsInactive.Include);
        float deadline = Time.realtimeSinceStartup + 25f, introShot = Time.time;
        int introIndex = 0;
        while ((!player.enabled || (camera != null && !camera.enabled)) && Time.realtimeSinceStartup < deadline)
        {
            yield return null;
            if (captureDir != null && Time.time >= introShot)
            {
                introShot += 0.5f;
                Capture(sideCamera, $"{outfit}_intro_side_{introIndex:000}");
                Capture(Camera.main, $"{outfit}_intro_game_{introIndex++:000}");
            }
        }
        Assert.IsTrue(player.enabled, "intro did not release the player (EndIntro relay)");

        // Open ground far from the level so nothing blocks the run.
        var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
        ground.name = "Test Ground";
        ground.transform.position = new Vector3(0f, 400f, 0f);
        ground.transform.localScale = new Vector3(600f, 1f, 600f);
        var checker = new Texture2D(2, 2) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat };
        checker.SetPixels(new[] { new Color(0.42f, 0.47f, 0.4f), new Color(0.62f, 0.66f, 0.58f),
                                  new Color(0.62f, 0.66f, 0.58f), new Color(0.42f, 0.47f, 0.4f) });
        checker.Apply();
        var groundMaterial = ground.GetComponent<Renderer>().material;
        groundMaterial.mainTexture = checker;
        groundMaterial.mainTextureScale = new Vector2(600f, 600f); // 0.5 m squares: a planted foot must stay on one
        player.Controller.enabled = false;
        player.transform.SetPositionAndRotation(new Vector3(0f, 401f, -200f), Quaternion.identity);
        player.Controller.enabled = true;
        Physics.SyncTransforms();
        for (int i = 0; i < 30; i++) yield return null;

        var keyboard = InputSystem.AddDevice<Keyboard>();
        var pad = InputSystem.AddDevice<Gamepad>();
        var samples = new List<Sample>();
        var phases = new List<(string name, float start, float end)>();
        try
        {
            yield return null;
            // A third of the stick (after the default dead zone) = the Walk clip speed, as on a gamepad.
            InputSystem.QueueStateEvent(pad, new GamepadState { leftStick = new Vector2(0f, 0.39f) });
            yield return Hold(keyboard, new KeyboardState(), 2.4f, "walk", visual, player, samples, phases, outfit);
            InputSystem.QueueStateEvent(pad, new GamepadState());
            yield return Hold(keyboard, new KeyboardState(), 0.8f, "settle", visual, player, samples, phases, outfit);
            yield return Hold(keyboard, new KeyboardState(Key.W), 2.6f, "run", visual, player, samples, phases, outfit);
            yield return Hold(keyboard, new KeyboardState(Key.W, Key.D), 0.8f, "turn", visual, player, samples, phases, outfit);
            yield return Hold(keyboard, new KeyboardState(Key.W, Key.LeftShift), 2.2f, "sprint", visual, player, samples, phases, outfit);
            yield return Hold(keyboard, new KeyboardState(Key.W), 1.2f, "slowdown", visual, player, samples, phases, outfit);
            yield return Hold(keyboard, new KeyboardState(), 1.0f, "stop", visual, player, samples, phases, outfit);
            var state = visual.Animator.GetCurrentAnimatorStateInfo(0);
            Assert.IsTrue(state.IsName("Idle"), "should be back in Idle after stopping");

            var pause = Object.FindFirstObjectByType<PauseMenuController>();
            if (pause != null)
            {
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Escape));
                yield return null;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                // While the camera flies in, the head pieces must stay visible (only hidden once it is inside them).
                yield return new WaitForSecondsRealtime(0.15f);
                Assert.IsFalse(visual.IsInsideHead(Camera.main.transform.position, Camera.main.nearClipPlane + 0.05f),
                    "camera should still be outside the head early in the transition");
                Capture(Camera.main, $"{outfit}_pause_transition");
                yield return new WaitForSecondsRealtime(0.65f);
                Assert.IsTrue(visual.IsInsideHead(Camera.main.transform.position, Camera.main.nearClipPlane + 0.05f),
                    "at the end of the close-up the camera sits inside the head (pieces hidden there)");
                var wrist = player.GetComponent<WristPose>();
                Assert.NotNull(wrist);
                Assert.IsTrue(wrist.IsReady);
                Assert.IsTrue(wrist.upperArm.IsChildOf(visual.transform), "wrist pose must move the outfit's arm");
                Assert.Greater(wrist.Weight, 0.95f);
                float facing = TabletFacing(visual, wrist, player.transform.up);
                Debug.Log($"[PlayerOutfitTests] {outfit} pause: tablet faces up {facing:0.00} (1 = straight at the sky/eyes)");
                Assert.Greater(facing, 0.6f, "the tablet on the raised forearm must face up, toward the eyes");
                Capture(Camera.main, $"{outfit}_pause");
                if (sideCamera != null)
                {
                    // Outside view of the pause pose and of where the menu camera sits.
                    var main = Camera.main.transform;
                    sideCamera.transform.position = player.transform.position + player.transform.rotation * new Vector3(1.6f, 2.1f, 1.9f);
                    sideCamera.transform.LookAt(player.transform.position + Vector3.up * 1.3f);
                    sideCamera.GetComponent<SideFollow>().enabled = false;
                    Capture(sideCamera, $"{outfit}_pause_outside");
                    Debug.Log($"[PlayerOutfitTests] {outfit} pause camera at {player.transform.InverseTransformPoint(main.position)} " +
                              $"looking {player.transform.InverseTransformDirection(main.forward)}, bracelet at " +
                              $"{player.transform.InverseTransformPoint(wrist.BraceletTarget)}");
                }
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Escape));
                yield return null;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return new WaitForSecondsRealtime(0.3f);
                Assert.AreEqual(1f, Time.timeScale);
            }
        }
        finally
        {
            InputSystem.RemoveDevice(keyboard);
            InputSystem.RemoveDevice(pad);
            if (sideCamera != null) Object.Destroy(sideCamera.gameObject);
        }

        Report(outfit, samples, phases);
        var run = phases.Single(x => x.name == "run");
        var turn = phases.Single(x => x.name == "turn");
        float straightLean = samples.Where(x => x.time > run.start + 0.7f && x.time < run.end).Max(x => Mathf.Abs(x.lean));
        float turnLean = samples.Where(x => x.time > turn.start && x.time < turn.end).Max(x => x.lean);
        Debug.Log($"[PlayerOutfitTests] {outfit} lean: straight {straightLean:0.0} deg, right turn {turnLean:0.0} deg");
        Assert.Less(straightLean, 0.5f, "no lean while running straight");
        Assert.Greater(turnLean, 3f, "should lean right (into the turn) when turning right");
        foreach (var (name, limit) in new[] { ("walk", 0.15f), ("run", 0.35f), ("sprint", 0.7f) })
        {
            var p = phases.Single(x => x.name == name);
            float slide = PlantedSlide(samples.Where(s => s.time > p.start + 0.7f && s.time < p.end).ToList());
            Assert.Less(slide, limit, $"{outfit} {name}: planted feet slide {slide:0.00} m/s");
        }
    }

    private IEnumerator Hold(Keyboard keyboard, KeyboardState keys, float seconds, string phase, PlayerCharacterVisual visual,
        PlayerController player, List<Sample> samples, List<(string, float, float)> phases, string outfit)
    {
        InputSystem.QueueStateEvent(keyboard, keys);
        var recorder = visual.gameObject.AddComponent<FootRecorder>();
        recorder.Begin(visual, player, samples);
        float start = Time.time, nextShot = start;
        int shot = 0;
        while (Time.time - start < seconds)
        {
            yield return null;
            if (captureDir != null && Time.time >= nextShot)
            {
                nextShot += 1f / 15f;
                Capture(Camera.main, $"{outfit}_{phase}_game_{shot:000}");
                Capture(sideCamera, $"{outfit}_{phase}_side_{shot:000}");
                shot++;
            }
        }
        Object.Destroy(recorder);
        phases.Add((phase, start, Time.time));
    }

    /// <summary>Records feet after the Animator and every LateUpdate ran, so pose and position belong to one frame.</summary>
    [DefaultExecutionOrder(32000)]
    private sealed class FootRecorder : MonoBehaviour
    {
        private PlayerCharacterVisual visual;
        private PlayerController player;
        private List<Sample> samples;
        private Transform left, right;

        public void Begin(PlayerCharacterVisual v, PlayerController p, List<Sample> list)
        {
            visual = v;
            player = p;
            samples = list;
            left = v.Animator.GetBoneTransform(HumanBodyBones.LeftFoot);
            right = v.Animator.GetBoneTransform(HumanBodyBones.RightFoot);
        }

        private void LateUpdate()
        {
            if (samples == null) return;
            Vector3 up = visual.transform.up, root = visual.transform.position;
            samples.Add(new Sample
            {
                time = Time.time, left = left.position, right = right.position, root = root,
                leftHeight = Vector3.Dot(left.position - root, up), rightHeight = Vector3.Dot(right.position - root, up),
                speed = player.CurrentSpeed,
                lean = visual.Lean,
            });
        }
    }

    /// <summary>Mean horizontal speed of an ankle while its foot is flat on the ground.</summary>
    private static float PlantedSlide(List<Sample> s)
    {
        if (s.Count < 10) return 0f;
        float flatLeft = s.Min(x => x.leftHeight), flatRight = s.Min(x => x.rightHeight);
        float sum = 0f;
        int n = 0;
        for (int i = 1; i < s.Count; i++)
        {
            float dt = s[i].time - s[i - 1].time;
            if (dt <= 0f) continue;
            if (s[i].leftHeight < flatLeft + 0.004f && s[i - 1].leftHeight < flatLeft + 0.004f)
            {
                sum += Horizontal(s[i].left - s[i - 1].left) / dt;
                n++;
            }
            if (s[i].rightHeight < flatRight + 0.004f && s[i - 1].rightHeight < flatRight + 0.004f)
            {
                sum += Horizontal(s[i].right - s[i - 1].right) / dt;
                n++;
            }
        }
        return n > 0 ? sum / n : 0f;
    }

    private static float Horizontal(Vector3 v) => new Vector2(v.x, v.z).magnitude;

    /// <summary>Cosine between "up" and the direction from the forearm axis to the skinned tablet's centre.</summary>
    private static float TabletFacing(PlayerCharacterVisual visual, WristPose wrist, Vector3 up)
    {
        var tablet = visual.GetComponentsInChildren<SkinnedMeshRenderer>(true).FirstOrDefault(r => r.name == "Tablet");
        Assert.NotNull(tablet, "outfit has no Tablet mesh");
        var mesh = new Mesh();
        tablet.BakeMesh(mesh, true);
        Vector3 centre = Vector3.zero;
        foreach (var v in mesh.vertices) centre += v;
        centre = tablet.transform.TransformPoint(centre / mesh.vertexCount);
        Object.Destroy(mesh);
        Vector3 axis = (wrist.hand.position - wrist.foreArm.position).normalized;
        Vector3 offset = Vector3.ProjectOnPlane(centre - wrist.foreArm.position, axis);
        return Vector3.Dot(offset.normalized, up);
    }

    private static void Report(string outfit, List<Sample> samples, List<(string name, float start, float end)> phases)
    {
        foreach (var p in phases)
        {
            var s = samples.Where(x => x.time > p.start + 0.7f && x.time < p.end).ToList();
            if (s.Count == 0) continue;
            float speed = s.Average(x => x.speed);
            Debug.Log($"[PlayerOutfitTests] {outfit} {p.name}: body {speed:0.00} m/s, planted feet slide {PlantedSlide(s):0.000} m/s, " +
                      $"lowest ankle {s.Min(x => Mathf.Min(x.leftHeight, x.rightHeight)):0.000} m");
        }
    }

    private void PrepareCapture(PlayerController player)
    {
        if (captureDir == null) return;
        Directory.CreateDirectory(captureDir);
        target = new RenderTexture(640, 400, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        readback = new Texture2D(640, 400, TextureFormat.RGB24, false);
        var go = new GameObject("Side Capture Camera");
        sideCamera = go.AddComponent<Camera>();
        sideCamera.fieldOfView = 30f;
        sideCamera.enabled = false;
        go.AddComponent<SideFollow>().target = player.transform;
    }

    private void Capture(Camera camera, string name)
    {
        if (captureDir == null || camera == null) return;
        var previous = camera.targetTexture;
        camera.targetTexture = target;
        camera.Render();
        camera.targetTexture = previous;
        RenderTexture.active = target;
        readback.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
        readback.Apply();
        RenderTexture.active = null;
        File.WriteAllBytes(Path.Combine(captureDir, name + ".png"), readback.EncodeToPNG());
    }

    private sealed class SideFollow : MonoBehaviour
    {
        public Transform target;

        private void LateUpdate()
        {
            if (target == null) return;
            Vector3 centre = target.position + Vector3.up * 0.95f;
            transform.position = centre + target.right * 6.5f + Vector3.up * 0.4f;
            transform.LookAt(centre);
        }
    }
}

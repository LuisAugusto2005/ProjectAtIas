using TMPro;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// The look of the way out of a level. Every level's setup builds a flat glowing panel ("Brilho") for its
/// <see cref="LevelExitPortal"/>; this replaces it at runtime, sized and oriented from that panel, so all levels get
/// the same portal without rebuilding their scenes: a spiral window into space with stars drawn inward, a small
/// hologram globe turning at its centre (this door leads back to the planet), ripples on the floor where to step in,
/// motes, a pulsing light and a caption that fades in when the player comes near.
/// Shown and hidden with the panel's GameObject, which the portal toggles; it opens with a short unfolding.
/// </summary>
[DisallowMultipleComponent]
public sealed class LevelExitPortalVisual : MonoBehaviour
{
    private const string Caption = "VOLTAR AO GLOBO";
    private const float CaptionDistance = 10f;
    private static readonly Color Glow = new Color(0.45f, 1.45f, 2.2f, 1f); // HDR: the scene's bloom picks it up

    private GameObject root;
    private MeshRenderer panel;
    private Material vortex, ripples, lines, dots;
    private Transform globe;
    private TextMeshPro caption;
    private Light lamp;
    private Transform player;
    private float width, height, open, captionAlpha, time;

    private void OnEnable()
    {
        if (root == null && !Build()) return;
        if (panel != null) panel.enabled = false;
        root.SetActive(true);
        open = 0f;
    }

    private void OnDisable()
    {
        if (root != null) root.SetActive(false);
    }

    private void OnDestroy()
    {
        if (root != null) Destroy(root);
        foreach (var m in new[] { vortex, ripples, lines, dots })
            if (m != null) Destroy(m);
    }

    private bool Build()
    {
        var shader = Shader.Find("Atlas/Portal");
        if (shader == null) return false; // keep the plain panel rather than show nothing
        panel = GetComponent<MeshRenderer>();

        // The panel is a thin box: its thinnest axis is the way through, the other horizontal one its width.
        Vector3 s = transform.lossyScale;
        bool thinX = Mathf.Abs(s.x) < Mathf.Abs(s.z);
        Vector3 through = thinX ? transform.right : transform.forward;
        width = Mathf.Max(1.6f, Mathf.Abs(thinX ? s.z : s.x));
        height = Mathf.Max(2.2f, Mathf.Abs(s.y));

        root = new GameObject("Portal Visual");
        root.transform.SetParent(transform.parent, false);
        root.transform.SetPositionAndRotation(transform.position, Quaternion.LookRotation(Vector3.ProjectOnPlane(through, Vector3.up), Vector3.up));

        vortex = NewMaterial(shader, 0f);
        ripples = NewMaterial(shader, 3f);
        lines = NewMaterial(shader, 2f);
        dots = NewMaterial(shader, 1f);

        var window = Quad("Vortex", vortex);
        window.localScale = new Vector3(width * 1.25f, height * 1.2f, 1f); // the shader keeps the ellipse inside

        var floor = Quad("Ripples", ripples);
        floor.localPosition = new Vector3(0f, -height * 0.5f + 0.04f, 0f);
        floor.localRotation = Quaternion.Euler(90f, 0f, 0f);
        floor.localScale = Vector3.one * Mathf.Max(width * 1.7f, 3.6f);

        globe = BuildGlobe(Mathf.Min(width, height) * 0.21f);
        Motes();
        FloorSparks();

        var lampGo = new GameObject("Light");
        lampGo.transform.SetParent(root.transform, false);
        lamp = lampGo.AddComponent<Light>();
        lamp.type = LightType.Point;
        lamp.color = new Color(0.45f, 0.85f, 1f);
        lamp.range = 8f;
        lamp.shadows = LightShadows.None;

        var captionGo = new GameObject("Caption");
        captionGo.transform.SetParent(root.transform, false);
        captionGo.transform.localPosition = new Vector3(0f, height * 0.5f + 0.55f, 0f);
        caption = captionGo.AddComponent<TextMeshPro>();
        caption.text = Caption;
        caption.fontSize = 2.6f;
        caption.characterSpacing = 8f;
        caption.alignment = TextAlignmentOptions.Center;
        caption.textWrappingMode = TextWrappingModes.NoWrap;
        caption.color = new Color(0.7f, 0.95f, 1f, 0f);
        caption.rectTransform.sizeDelta = new Vector2(8f, 1f);

        var controller = FindFirstObjectByType<PlayerController>();
        if (controller != null) player = controller.transform;
        return true;
    }

    private static Material NewMaterial(Shader shader, float mode)
    {
        var m = new Material(shader) { renderQueue = (int)RenderQueue.Transparent };
        m.SetFloat("_Mode", mode);
        m.SetColor("_Color", Glow);
        return m;
    }

    private Transform Quad(string name, Material material)
    {
        var go = new GameObject(name);
        go.transform.SetParent(root.transform, false);
        go.AddComponent<MeshFilter>().sharedMesh = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
        var r = go.AddComponent<MeshRenderer>();
        r.sharedMaterial = material;
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.receiveShadows = false;
        return go.transform;
    }

    /// <summary>A wire globe: three meridians, the equator and two parallels, like the planet of the region menu.</summary>
    private Transform BuildGlobe(float radius)
    {
        var holder = new GameObject("Globe").transform;
        holder.SetParent(root.transform, false);
        for (int i = 0; i < 3; i++) Circle(holder, radius, Quaternion.Euler(0f, i * 60f, 0f), 0f, true);
        Circle(holder, radius, Quaternion.identity, 0f, false);
        Circle(holder, radius * 0.77f, Quaternion.identity, radius * 0.64f, false);
        Circle(holder, radius * 0.77f, Quaternion.identity, -radius * 0.64f, false);
        return holder;
    }

    private void Circle(Transform parent, float radius, Quaternion rotation, float y, bool meridian)
    {
        var go = new GameObject(meridian ? "Meridian" : "Parallel");
        go.transform.SetParent(parent, false);
        go.transform.localRotation = rotation;
        var line = go.AddComponent<LineRenderer>();
        line.useWorldSpace = false;
        line.loop = true;
        line.sharedMaterial = lines;
        line.widthMultiplier = 0.035f;
        line.shadowCastingMode = ShadowCastingMode.Off;
        line.receiveShadows = false;
        line.startColor = line.endColor = new Color(1f, 1f, 1f, meridian ? 1f : 0.75f);
        const int segments = 48;
        line.positionCount = segments;
        for (int i = 0; i < segments; i++)
        {
            float a = i * Mathf.PI * 2f / segments;
            line.SetPosition(i, meridian
                ? new Vector3(0f, Mathf.Sin(a) * radius, Mathf.Cos(a) * radius)
                : new Vector3(Mathf.Cos(a) * radius, y, Mathf.Sin(a) * radius));
        }
    }

    /// <summary>Motes born on the rim that spiral into the centre.</summary>
    private void Motes()
    {
        var ps = Particles("Motes", 160);
        var main = ps.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(1.1f, 1.7f);
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.11f);
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        var emission = ps.emission;
        emission.rateOverTime = 45f;
        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = height * 0.47f;
        shape.radiusThickness = 0f;
        shape.scale = new Vector3(width / height, 1f, 1f);
        var velocity = ps.velocityOverLifetime;
        velocity.enabled = true;
        velocity.space = ParticleSystemSimulationSpace.Local;
        velocity.radial = new ParticleSystem.MinMaxCurve(-0.9f);
        velocity.orbitalZ = new ParticleSystem.MinMaxCurve(1.3f);
        velocity.x = velocity.y = velocity.z = new ParticleSystem.MinMaxCurve(0f);
        ps.Play();
    }

    /// <summary>A few sparks rising off the floor along the doorway.</summary>
    private void FloorSparks()
    {
        var ps = Particles("Floor Sparks", 60);
        ps.transform.localPosition = new Vector3(0f, -height * 0.5f + 0.05f, 0f);
        var main = ps.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(1.2f, 2.2f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 1.1f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.08f);
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        var emission = ps.emission;
        emission.rateOverTime = 14f;
        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(width, 0.05f, 0.6f);
        shape.rotation = new Vector3(-90f, 0f, 0f); // emit upward
        ps.Play();
    }

    private ParticleSystem Particles(string name, int max)
    {
        var go = new GameObject(name);
        go.transform.SetParent(root.transform, false);
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.maxParticles = max;
        main.loop = true;
        main.playOnAwake = false;
        main.startColor = new Color(0.8f, 1f, 1f, 1f);
        main.scalingMode = ParticleSystemScalingMode.Local;
        var color = ps.colorOverLifetime;
        color.enabled = true;
        var gradient = new Gradient();
        gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(0f, 1f) });
        color.color = gradient;
        var renderer = go.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = dots;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        return ps;
    }

    private void Update()
    {
        if (root == null) return;
        time += Time.deltaTime;
        open = Mathf.MoveTowards(open, 1f, Time.deltaTime / 1.4f);
        float e = Mathf.SmoothStep(0f, 1f, open);
        vortex.SetFloat("_Open", e);
        ripples.SetFloat("_Open", e);
        lamp.intensity = e * (2.2f + 0.5f * Mathf.Sin(time * 2.4f)) + (1f - e) * 5f * open; // a flash as it unfolds

        globe.localScale = Vector3.one * Mathf.SmoothStep(0f, 1f, (open - 0.45f) / 0.55f);
        globe.localPosition = new Vector3(0f, Mathf.Sin(time * 1.3f) * 0.05f, 0f);
        globe.localRotation = Quaternion.Euler(14f, time * 35f, 0f);

        bool near = player != null && (player.position - root.transform.position).sqrMagnitude < CaptionDistance * CaptionDistance;
        captionAlpha = Mathf.MoveTowards(captionAlpha, near && open >= 1f ? 1f : 0f, Time.deltaTime * 2f);
        caption.color = new Color(0.7f, 0.95f, 1f, captionAlpha);
    }

    private void LateUpdate()
    {
        var cam = Camera.main;
        if (caption == null || cam == null || captionAlpha <= 0f) return;
        // The caption faces the camera, upright.
        Vector3 away = caption.transform.position - cam.transform.position;
        away.y = 0f;
        if (away.sqrMagnitude > 0.01f) caption.transform.rotation = Quaternion.LookRotation(away, Vector3.up);
    }
}

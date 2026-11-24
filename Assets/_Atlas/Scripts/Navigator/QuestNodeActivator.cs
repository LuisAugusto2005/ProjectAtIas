using System;
using System.Linq;
using Atlas.Core;
using UnityEngine;

/// <summary>
/// Shows or hides objects as the quest moves: the altar flame once it is lit, water in the canals, the clay on the
/// desk. A target is active when every <c>showWhen*</c> token holds (empty = no constraint) and not when the
/// <c>hideWhen*</c> tokens (if any) all hold. Tokens use the same syntax as dialogue conditions
/// (<see cref="ChoiceRequirements"/>): <c>"id"</c> / <c>"!id"</c> for nodes, <c>"x"</c> / <c>"x=false"</c> / <c>"!x"</c> for flags.
/// <para>
/// Put it on an object that stays active (a parent or a marker): a hidden target cannot listen. Swapping what a
/// prop says is not its job; use <c>DialogueAsset.openers</c> for that.
/// </para>
/// </summary>
public sealed class QuestNodeActivator : MonoBehaviour
{
    public GameObject[] targets = Array.Empty<GameObject>();
    public string[] showWhenNodes = Array.Empty<string>();
    public string[] showWhenFlags = Array.Empty<string>();
    public string[] hideWhenNodes = Array.Empty<string>();
    public string[] hideWhenFlags = Array.Empty<string>();

    private QuestState state;

    /// <summary>Pure rule, so it is testable: active when shown and not hidden.</summary>
    public static bool ShouldBeActive(QuestState state, string[] showNodes, string[] showFlags, string[] hideNodes, string[] hideFlags)
    {
        if (!ChoiceRequirements.Met(state, null, showFlags, showNodes)) return false;
        bool hasHide = (hideNodes != null && hideNodes.Length > 0) || (hideFlags != null && hideFlags.Length > 0);
        return !(hasHide && ChoiceRequirements.Met(state, null, hideFlags, hideNodes));
    }

    /// <summary>For scene setup menus: adds (or reuses, for the same targets) an activator on <paramref name="host"/>.</summary>
    public static QuestNodeActivator Configure(GameObject host, GameObject[] targets, string[] showWhenNodes = null,
        string[] showWhenFlags = null, string[] hideWhenNodes = null, string[] hideWhenFlags = null)
    {
        QuestNodeActivator activator = null;
        foreach (var existing in host.GetComponents<QuestNodeActivator>())
            if (existing.targets.Length == targets.Length && existing.targets.All(t => Array.IndexOf(targets, t) >= 0)) activator = existing;
        if (activator == null) activator = host.AddComponent<QuestNodeActivator>();
        activator.targets = targets;
        activator.showWhenNodes = showWhenNodes ?? Array.Empty<string>();
        activator.showWhenFlags = showWhenFlags ?? Array.Empty<string>();
        activator.hideWhenNodes = hideWhenNodes ?? Array.Empty<string>();
        activator.hideWhenFlags = hideWhenFlags ?? Array.Empty<string>();
        return activator;
    }

    private void Start()
    {
        state = LevelSession.Current?.State;
        if (state == null) return;
        state.NodeReached += OnChanged;
        state.FlagChanged += OnFlag;
        state.ItemAdded += OnChanged;
        state.ItemCarried += OnChanged;
        state.ItemRemoved += OnChanged;
        Apply();
    }

    private void OnDestroy()
    {
        if (state == null) return;
        state.NodeReached -= OnChanged;
        state.FlagChanged -= OnFlag;
        state.ItemAdded -= OnChanged;
        state.ItemCarried -= OnChanged;
        state.ItemRemoved -= OnChanged;
    }

    private void OnChanged(string _) => Apply();
    private void OnFlag(string _, bool __) => Apply();

    public void Apply()
    {
        bool active = ShouldBeActive(state, showWhenNodes, showWhenFlags, hideWhenNodes, hideWhenFlags);
        foreach (var target in targets)
            if (target != null && target.activeSelf != active) target.SetActive(active);
    }
}

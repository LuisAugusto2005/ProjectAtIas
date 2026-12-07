using System;
using UnityEngine;

namespace Atlas.Exploration
{
    /// <summary>
    /// One outfit's part of the battle animations: when each clip's blow lands, and where each weapon sits in its hand,
    /// frame by frame. Built by PlayerCharacterAssets.BuildBattleKits from Tools/Blender/build_player_battle.py's
    /// PlayerBattle.json (the animator moved the weapons separately; the poses here are relative to the hand bone).
    /// </summary>
    public sealed class PlayerBattleKit : ScriptableObject
    {
        public const string Idle = "Idle", Attack = "Attack", Hit = "Hit", Remember = "Remember", Defeat = "Defeat",
            Victory = "Victory";

        [Serializable]
        public sealed class Clip
        {
            [Tooltip("Idle, Attack, Hit, Remember, Defeat or Victory.")]
            public string kind;
            [Tooltip("The AnimationClip's name (Meso_Attack, Remember).")]
            public string clipName;
            public float length;
            [Tooltip("Metres the body lunges forward inside the clip (the root stays).")]
            public float forward;
            [Tooltip("Seconds into the clip; negative = none. The blade's fastest moment.")]
            public float impact = -1f;
            [Tooltip("Seconds into the clip; negative = none. The arrow leaves the string / the memory leaves the bracelet.")]
            public float release = -1f;
            [Tooltip("Seconds into the clip; negative = none. The next arrow is in the hand again.")]
            public float nocked = -1f;
            [Tooltip("Seconds into the clip; negative = none. The bracelet is up.")]
            public float raised = -1f;
            [Tooltip("Seconds into the clip; negative = none. The body has reached the ground (Defeat).")]
            public float down = -1f;
        }

        [Serializable]
        public sealed class Track
        {
            public string clipName;
            public float fps = 24f;
            public Vector3[] positions = Array.Empty<Vector3>();
            public Quaternion[] rotations = Array.Empty<Quaternion>();

            public void Sample(float time, out Vector3 position, out Quaternion rotation)
            {
                float f = Mathf.Clamp(time * fps, 0f, positions.Length - 1);
                int a = Mathf.FloorToInt(f), b = Mathf.Min(a + 1, positions.Length - 1);
                float k = f - a;
                position = Vector3.Lerp(positions[a], positions[b], k);
                rotation = Quaternion.Slerp(rotations[a], rotations[b], k);
            }
        }

        [Serializable]
        public sealed class Prop
        {
            [Tooltip("The prop's object name in the outfit model (Sword, Bow, Arrow).")]
            public string name;
            public HumanBodyBones hand;
            [Tooltip("Leaves the hand during the attack: hidden from release to nocked while a copy flies.")]
            public bool projectile;
            [Tooltip("Pose in the hand outside the battle clips (running to the boss, the shared clips).")]
            public Vector3 restPosition;
            public Quaternion restRotation = Quaternion.identity;
            public Track[] tracks = Array.Empty<Track>();

            public Track TrackFor(string clipName)
            {
                foreach (var t in tracks)
                    if (t.clipName == clipName && t.positions.Length > 0) return t;
                return null;
            }
        }

        public string outfit;
        public Clip[] clips = Array.Empty<Clip>();
        public Prop[] props = Array.Empty<Prop>();

        public Clip Find(string kind)
        {
            foreach (var c in clips)
                if (c.kind == kind) return c;
            return null;
        }
    }
}

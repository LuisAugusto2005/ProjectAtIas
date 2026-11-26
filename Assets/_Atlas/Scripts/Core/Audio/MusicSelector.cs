using System.Collections.Generic;
using UnityEngine;

namespace Atlas.Core
{
    /// <summary>Decides which track should play right now. Pure logic, no audio.</summary>
    public static class MusicSelector
    {
        /// <summary>
        /// Priority: duel track (if set) > zone the player is in > scene exploration track.
        /// Returns null when nothing should play. <paramref name="zone"/> is the zone the player is in,
        /// to pass back as <paramref name="currentZone"/> on the next call (it gets the exit margin).
        /// </summary>
        public static MusicCue Pick(SceneMusic scene, bool inBattle, Vector3? playerPosition,
            MusicZone currentZone, float exitMargin, out MusicZone zone)
        {
            zone = null;
            if (scene == null) return null;

            if (playerPosition.HasValue) zone = FindZone(scene.zones, playerPosition.Value, currentZone, exitMargin);

            if (inBattle && scene.battle != null && scene.battle.IsSet) return scene.battle;
            if (zone != null) return zone.music;
            return scene.exploration != null && scene.exploration.IsSet ? scene.exploration : null;
        }

        /// <summary>The smallest zone with music that contains the position on the x/z plane.</summary>
        public static MusicZone FindZone(IList<MusicZone> zones, Vector3 position, MusicZone currentZone, float exitMargin)
        {
            if (zones == null) return null;
            MusicZone best = null;
            foreach (var z in zones)
            {
                if (z == null || z.music == null || !z.music.IsSet) continue;
                float reach = z.radius + (z == currentZone ? Mathf.Max(0f, exitMargin) : 0f);
                float dx = position.x - z.center.x, dz = position.z - z.center.z;
                if (dx * dx + dz * dz > reach * reach) continue;
                if (best == null || z.radius < best.radius) best = z;
            }
            return best;
        }
    }
}

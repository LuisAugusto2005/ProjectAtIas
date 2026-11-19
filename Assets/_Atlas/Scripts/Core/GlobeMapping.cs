using System.Collections.Generic;
using UnityEngine;

namespace Atlas.Core
{
    /// <summary>Maps real latitude/longitude to a point on the level-select globe mesh through its texture UVs.</summary>
    public static class GlobeMapping
    {
        // Surperfice.jpeg is an equirectangular map stored north-down: u grows eastward from 180°W, v grows southward from the north pole.
        public static Vector2 LatLonToUv(float latitude, float longitude) =>
            new Vector2((longitude + 180f) / 360f, (90f - latitude) / 180f);

        /// <summary>Finds the mesh-local point whose interpolated UV equals <paramref name="uv"/>.</summary>
        public static bool TryFindPointAtUv(IList<Vector3> vertices, IList<Vector2> uvs, IList<int> triangles, Vector2 uv, out Vector3 point)
        {
            const float Epsilon = 1e-5f;
            for (int i = 0; i + 2 < triangles.Count; i += 3)
            {
                int a = triangles[i], b = triangles[i + 1], c = triangles[i + 2];
                Vector2 e0 = uvs[b] - uvs[a], e1 = uvs[c] - uvs[a], p = uv - uvs[a];
                float det = e0.x * e1.y - e1.x * e0.y;
                if (Mathf.Abs(det) < 1e-12f) continue; // degenerate in UV space (poles, seams)

                float w1 = (p.x * e1.y - e1.x * p.y) / det;
                float w2 = (e0.x * p.y - p.x * e0.y) / det;
                if (w1 < -Epsilon || w2 < -Epsilon || w1 + w2 > 1f + Epsilon) continue;

                point = vertices[a] + w1 * (vertices[b] - vertices[a]) + w2 * (vertices[c] - vertices[a]);
                return true;
            }
            point = default;
            return false;
        }
    }
}

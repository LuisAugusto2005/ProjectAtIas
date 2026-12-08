using System.Collections.Generic;
using UnityEngine;

namespace Atlas.Core
{
    /// <summary>
    /// Maps real latitude/longitude to a point on the level-select globe mesh by geometry: a direction from the globe's
    /// centre, cast out to the outer surface. The globe's texture is a colour palette (continents are modelled, not
    /// painted), so its UVs say nothing about where a place is.
    /// </summary>
    public static class GlobeMapping
    {
        /// <summary>
        /// Unit direction of a place, in the space where <paramref name="north"/> points at the north pole and
        /// <paramref name="primeMeridian"/> at latitude 0, longitude 0. East is <c>Cross(primeMeridian, north)</c>:
        /// seen from outside, with north up, it is on the right.
        /// </summary>
        public static Vector3 LatLonToDirection(float latitude, float longitude, Vector3 north, Vector3 primeMeridian)
        {
            north = north.normalized;
            primeMeridian = Vector3.ProjectOnPlane(primeMeridian, north).normalized;
            Vector3 east = Vector3.Cross(primeMeridian, north);
            float lat = latitude * Mathf.Deg2Rad, lon = longitude * Mathf.Deg2Rad;
            return (Mathf.Cos(lat) * (Mathf.Cos(lon) * primeMeridian + Mathf.Sin(lon) * east) + Mathf.Sin(lat) * north).normalized;
        }

        /// <summary>
        /// Centre of the sea: a least-squares sphere through the vertices, refitted a few times through the lower half of
        /// them only, so the raised continents stop pulling it towards the land.
        /// </summary>
        public static Vector3 FitSeaLevelCentre(IList<Vector3> vertices)
        {
            Vector3 centre = FitSphereCentre(vertices);
            var lower = new List<Vector3>(vertices.Count);
            var radii = new float[vertices.Count];
            for (int pass = 0; pass < 4; pass++)
            {
                for (int i = 0; i < vertices.Count; i++) radii[i] = (vertices[i] - centre).sqrMagnitude;
                var sorted = (float[])radii.Clone();
                System.Array.Sort(sorted);
                float median = sorted[sorted.Length / 2];
                lower.Clear();
                for (int i = 0; i < vertices.Count; i++) if (radii[i] <= median) lower.Add(vertices[i]);
                centre = FitSphereCentre(lower);
            }
            return centre;
        }

        // |p - c|^2 = R^2  =>  2 p.c + (R^2 - |c|^2) = |p|^2: linear in (c, k), solved through the 4x4 normal equations.
        private static Vector3 FitSphereCentre(IList<Vector3> points)
        {
            var m = new double[4, 5];
            foreach (Vector3 p in points)
            {
                double[] row = { 2.0 * p.x, 2.0 * p.y, 2.0 * p.z, 1.0 };
                double rhs = (double)p.x * p.x + (double)p.y * p.y + (double)p.z * p.z;
                for (int r = 0; r < 4; r++)
                {
                    for (int c = 0; c < 4; c++) m[r, c] += row[r] * row[c];
                    m[r, 4] += row[r] * rhs;
                }
            }
            for (int col = 0; col < 4; col++)
            {
                int pivot = col;
                for (int r = col + 1; r < 4; r++) if (System.Math.Abs(m[r, col]) > System.Math.Abs(m[pivot, col])) pivot = r;
                for (int c = 0; c < 5; c++) (m[col, c], m[pivot, c]) = (m[pivot, c], m[col, c]);
                for (int r = 0; r < 4; r++)
                {
                    if (r == col || m[col, col] == 0.0) continue;
                    double f = m[r, col] / m[col, col];
                    for (int c = col; c < 5; c++) m[r, c] -= f * m[col, c];
                }
            }
            return new Vector3((float)(m[0, 4] / m[0, 0]), (float)(m[1, 4] / m[1, 1]), (float)(m[2, 4] / m[2, 2]));
        }

        /// <summary>
        /// The outermost point where the ray from <paramref name="centre"/> along <paramref name="direction"/> leaves the
        /// mesh (raised land sits above the sea, so the farthest hit is the visible surface). Same space for all inputs.
        /// </summary>
        public static bool TryCastToSurface(IList<Vector3> vertices, IList<int> triangles, Vector3 centre, Vector3 direction, out Vector3 point)
        {
            direction = direction.normalized;
            float farthest = -1f;
            for (int i = 0; i + 2 < triangles.Count; i += 3)
            {
                Vector3 a = vertices[triangles[i]], e1 = vertices[triangles[i + 1]] - a, e2 = vertices[triangles[i + 2]] - a;
                Vector3 p = Vector3.Cross(direction, e2);
                float det = Vector3.Dot(e1, p);
                if (Mathf.Abs(det) < 1e-12f) continue;
                Vector3 s = centre - a;
                float u = Vector3.Dot(s, p) / det;
                if (u < 0f || u > 1f) continue;
                Vector3 q = Vector3.Cross(s, e1);
                float v = Vector3.Dot(direction, q) / det;
                if (v < 0f || u + v > 1f) continue;
                float t = Vector3.Dot(e2, q) / det;
                if (t > farthest) farthest = t;
            }
            point = centre + direction * farthest;
            return farthest > 0f;
        }
    }
}

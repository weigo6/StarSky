// SPDX-License-Identifier: GPL-2.0-or-later
// Geodesic-grid logic is derived from Stellarium 26.2; see NOTICE.md.

using System.Collections.Generic;
using UnityEngine;

namespace StarSky
{
    public static class GeodesicGrid
    {
        private static readonly Vector3[] IcosahedronCorners = CreateIcosahedronCorners();

        private static readonly int[,] IcosahedronTriangles =
        {
            { 1, 0, 10 },
            { 0, 1, 9 },
            { 0, 9, 6 },
            { 9, 8, 6 },
            { 0, 7, 10 },
            { 6, 7, 0 },
            { 7, 6, 3 },
            { 6, 8, 3 },
            { 11, 10, 7 },
            { 7, 3, 11 },
            { 3, 2, 11 },
            { 2, 3, 8 },
            { 10, 11, 4 },
            { 2, 4, 11 },
            { 5, 4, 2 },
            { 2, 8, 5 },
            { 4, 1, 10 },
            { 4, 5, 1 },
            { 5, 9, 1 },
            { 8, 9, 5 }
        };

        public static int ZoneCount(int level)
        {
            return (20 << (level << 1)) + 1;
        }

        public static int GlobalZoneIndex(int level)
        {
            return 20 << (level << 1);
        }

        public static bool TryGetZoneCenter(int level, int zoneIndex, out Vector3 center)
        {
            center = Vector3.zero;
            if (level < 0 || zoneIndex < 0 || zoneIndex >= GlobalZoneIndex(level))
                return false;

            int rootIndex = zoneIndex >> (level << 1);
            if (rootIndex < 0 || rootIndex >= 20)
                return false;

            Vector3 c0 = IcosahedronCorners[IcosahedronTriangles[rootIndex, 0]];
            Vector3 c1 = IcosahedronCorners[IcosahedronTriangles[rootIndex, 1]];
            Vector3 c2 = IcosahedronCorners[IcosahedronTriangles[rootIndex, 2]];

            for (int depth = 0; depth < level; depth++)
            {
                Vector3 e0 = (c1 + c2).normalized;
                Vector3 e1 = (c2 + c0).normalized;
                Vector3 e2 = (c0 + c1).normalized;
                int shift = (level - depth - 1) << 1;
                int child = (zoneIndex >> shift) & 3;
                switch (child)
                {
                    case 0:
                        c1 = e2;
                        c2 = e1;
                        break;
                    case 1:
                        c0 = e2;
                        c2 = e0;
                        break;
                    case 2:
                        c0 = e1;
                        c1 = e0;
                        break;
                    default:
                        c0 = e0;
                        c1 = e1;
                        c2 = e2;
                        break;
                }
            }

            center = (c0 + c1 + c2).normalized;
            return true;
        }

        public static List<int> SearchVisibleZones(
            int level,
            Vector3 viewCenter,
            float fovDegrees,
            float extraDegrees,
            List<int> reuse = null)
        {
            List<int> zones = reuse ?? new List<int>(256);
            zones.Clear();

            if (level < 0)
                return zones;

            Vector3 center = viewCenter.normalized;
            float coneRadians = Mathf.Clamp(fovDegrees, 0.1f, 360.0f) * Mathf.Deg2Rad * 0.5f +
                                Mathf.Max(0.0f, extraDegrees) * Mathf.Deg2Rad;

            if (coneRadians >= Mathf.PI)
            {
                int localZoneCount = ZoneCount(level) - 1;
                for (int i = 0; i < localZoneCount; i++)
                    zones.Add(i);
                return zones;
            }

            for (int i = 0; i < 20; i++)
            {
                Vector3 c0 = IcosahedronCorners[IcosahedronTriangles[i, 0]];
                Vector3 c1 = IcosahedronCorners[IcosahedronTriangles[i, 1]];
                Vector3 c2 = IcosahedronCorners[IcosahedronTriangles[i, 2]];
                SearchTriangle(0, i, level, c0, c1, c2, center, coneRadians, zones);
            }

            return zones;
        }

        private static void SearchTriangle(
            int currentLevel,
            int index,
            int targetLevel,
            Vector3 c0,
            Vector3 c1,
            Vector3 c2,
            Vector3 viewCenter,
            float coneRadians,
            List<int> output)
        {
            if (!TriangleIntersectsCone(c0, c1, c2, viewCenter, coneRadians))
                return;

            if (currentLevel == targetLevel)
            {
                output.Add(index);
                return;
            }

            Vector3 e0 = (c1 + c2).normalized;
            Vector3 e1 = (c2 + c0).normalized;
            Vector3 e2 = (c0 + c1).normalized;
            int childIndex = index << 2;
            int nextLevel = currentLevel + 1;

            SearchTriangle(nextLevel, childIndex + 0, targetLevel, c0, e2, e1, viewCenter, coneRadians, output);
            SearchTriangle(nextLevel, childIndex + 1, targetLevel, e2, c1, e0, viewCenter, coneRadians, output);
            SearchTriangle(nextLevel, childIndex + 2, targetLevel, e1, e0, c2, viewCenter, coneRadians, output);
            SearchTriangle(nextLevel, childIndex + 3, targetLevel, e0, e1, e2, viewCenter, coneRadians, output);
        }

        private static bool TriangleIntersectsCone(
            Vector3 c0,
            Vector3 c1,
            Vector3 c2,
            Vector3 viewCenter,
            float coneRadians)
        {
            Vector3 triCenter = (c0 + c1 + c2).normalized;
            float radius = Mathf.Max(
                AngleRadians(triCenter, c0),
                Mathf.Max(AngleRadians(triCenter, c1), AngleRadians(triCenter, c2)));
            float allowed = Mathf.Min(Mathf.PI, coneRadians + radius);
            return Vector3.Dot(triCenter, viewCenter) >= Mathf.Cos(allowed);
        }

        private static float AngleRadians(Vector3 a, Vector3 b)
        {
            return Mathf.Acos(Mathf.Clamp(Vector3.Dot(a.normalized, b.normalized), -1.0f, 1.0f));
        }

        private static Vector3[] CreateIcosahedronCorners()
        {
            float g = 0.5f * (1.0f + Mathf.Sqrt(5.0f));
            float b = 1.0f / Mathf.Sqrt(1.0f + g * g);
            float a = b * g;
            return new[]
            {
                new Vector3( a, -b, 0.0f),
                new Vector3( a,  b, 0.0f),
                new Vector3(-a,  b, 0.0f),
                new Vector3(-a, -b, 0.0f),
                new Vector3(0.0f,  a, -b),
                new Vector3(0.0f,  a,  b),
                new Vector3(0.0f, -a,  b),
                new Vector3(0.0f, -a, -b),
                new Vector3(-b, 0.0f,  a),
                new Vector3( b, 0.0f,  a),
                new Vector3( b, 0.0f, -a),
                new Vector3(-b, 0.0f, -a)
            };
        }
    }
}

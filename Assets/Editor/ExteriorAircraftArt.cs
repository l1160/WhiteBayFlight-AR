using System;
using System.Collections.Generic;
using UnityEngine;
using static WhiteBayAR.Editor.ModelBuilder;

namespace WhiteBayAR.Editor
{
    internal sealed class ExteriorAircraftArt
    {
        private readonly Material ivory;
        private readonly Material teal;
        private readonly Material coral;
        private readonly Material glass;
        private readonly Material dark;
        private readonly Material metal;
        private readonly Material propTips;

        public ExteriorAircraftArt(ModelBuilder art)
        {
            ivory = art.Paint("Explorer Pearl Enamel", "ECE3CB");
            teal = art.Paint("Explorer Sea Teal", "287C83");
            coral = art.Paint("Explorer Coral Trim", "E36F50");
            glass = art.Paint("Explorer Canopy Blue", "3D637A");
            dark = art.Paint("Explorer Rubber", "25323A");
            metal = art.Paint("Explorer Satin Metal", "818F90");
            propTips = art.Paint("Explorer Propeller Tips", "F8D48B");
            glass.SetFloat("_Glossiness", 0.74f);
            metal.SetFloat("_Metallic", 0.44f);
            ivory.SetFloat("_Glossiness", 0.33f);
        }

        public Transform Build(Transform parent, out Transform propeller)
        {
            Transform root = Node("白湾巡航机", parent, Vector3.zero);

            Model("Painted airframe", root, BuildFuselage(), ivory, teal, coral);
            Model("Panoramic glazing", root, BuildCanopy(), glass, teal);
            Model("Tapered main wing", root, BuildWing(false), ivory, teal, coral);
            Model("Tailplane", root, BuildWing(true), ivory, teal, coral);
            Model("Swept vertical stabilizer", root, BuildFin(), teal, coral);
            AddGear(root);
            propeller = AddPropeller(root);

            for (int side = -1; side <= 1; side += 2)
            {
                Beam("Wing strut", root, new Vector3(side * 0.64f, 0.99f, 0.76f),
                    new Vector3(side * 2.78f, 1.93f, 0.2f), 0.119f, metal);
                Material navigation = side < 0 ? coral : teal;
                Primitive(PrimitiveType.Sphere, "Wing navigation light", root, new Vector3(side * 5.14f, 2.07f, 0.37f),
                    new Vector3(0.20f, 0.13f, 0.24f), navigation);
            }
            return root;
        }

        private static Mesh BuildFuselage()
        {
            var stations = new[]
            {
                new Vector4(-4.19f, 1.33f, 0.12f, 0.17f),
                new Vector4(-3.22f, 1.37f, 0.36f, 0.31f),
                new Vector4(-2.12f, 1.38f, 0.61f, 0.47f),
                new Vector4(-0.91f, 1.38f, 0.86f, 0.65f),
                new Vector4(0.62f, 1.36f, 0.89f, 0.64f),
                new Vector4(1.68f, 1.30f, 0.69f, 0.52f),
                new Vector4(2.35f, 1.31f, 0.63f, 0.47f),
                new Vector4(3.07f, 1.29f, 0.40f, 0.36f),
                new Vector4(3.23f, 1.29f, 0.29f, 0.27f)
            };
            return Loft("ExplorerFuselage", OvalSections(stations, 16), 3, (station, side) =>
            {
                if (station >= 6) return 2;
                if (side >= 10 && side <= 13 || side == 0 || side == 7) return 1;
                return 0;
            });
        }

        private static Mesh BuildCanopy()
        {
            var stations = new[]
            {
                new Vector4(-1.53f, 1.76f, 0.37f, 0.14f),
                new Vector4(-1.06f, 1.89f, 0.67f, 0.38f),
                new Vector4(-0.71f, 1.91f, 0.72f, 0.40f),
                new Vector4(-0.58f, 1.91f, 0.73f, 0.40f),
                new Vector4(0.49f, 1.91f, 0.73f, 0.37f),
                new Vector4(0.58f, 1.90f, 0.72f, 0.37f),
                new Vector4(1.22f, 1.73f, 0.57f, 0.20f),
                new Vector4(1.48f, 1.64f, 0.40f, 0.09f)
            };
            return Loft("ExplorerCanopy", OvalSections(stations, 12), 2,
                (station, side) => station == 2 || station == 4 || side >= 7 && side <= 10 ? 1 : 0);
        }

        private static Vector3[][] OvalSections(Vector4[] stations, int sides)
        {
            var sections = new Vector3[stations.Length][];
            for (int j = 0; j < stations.Length; j++)
            {
                Vector4 station = stations[j];
                sections[j] = new Vector3[sides];
                for (int i = 0; i < sides; i++)
                {
                    float angle = i * 2f * Mathf.PI / sides;
                    sections[j][i] = new Vector3(Mathf.Cos(angle) * station.z,
                        station.y + Mathf.Sin(angle) * station.w, station.x);
                }
            }
            return sections;
        }

        private static Mesh BuildWing(bool tailplane)
        {
            float[] span = tailplane
                ? new[] { -1.72f, -1.42f, -0.48f, 0.48f, 1.42f, 1.72f }
                : new[] { -5.20f, -4.96f, -4.18f, -1.24f, 1.24f, 4.18f, 4.96f, 5.20f };
            var sections = new Vector3[span.Length][];
            for (int j = 0; j < span.Length; j++)
            {
                float x = span[j];
                float tip = Mathf.Abs(x / span[0]);
                float y = tailplane ? 1.51f + tip * 0.07f : 1.96f + tip * 0.17f;
                float leading = tailplane ? -2.77f - tip * 0.49f : 1.16f - tip * 0.66f;
                float chord = (tailplane ? 1.20f : 2.42f) * Mathf.Lerp(1f, 0.54f, tip);
                float thickness = (tailplane ? 0.095f : 0.255f) * Mathf.Lerp(1f, 0.43f, tip);
                sections[j] = new[]
                {
                    new Vector3(x, y, leading),
                    new Vector3(x, y + thickness * 0.52f, leading - chord * 0.24f),
                    new Vector3(x, y + thickness * 0.23f, leading - chord * 0.76f),
                    new Vector3(x, y, leading - chord),
                    new Vector3(x, y - thickness * 0.26f, leading - chord * 0.73f),
                    new Vector3(x, y - thickness * 0.48f, leading - chord * 0.23f)
                };
            }

            return Loft(tailplane ? "ExplorerTailplane" : "ExplorerWing", sections, 3, (station, side) =>
            {
                if (station == 0 || station == span.Length - 2) return 2;
                if (station == 1 || station == span.Length - 3 || side >= 4) return 1;
                return 0;
            });
        }

        private static Mesh BuildFin()
        {
            var left = new[]
            {
                new Vector3(-0.083f, 1.44f, -2.48f),
                new Vector3(-0.083f, 2.74f, -3.44f),
                new Vector3(-0.083f, 2.87f, -3.85f),
                new Vector3(-0.083f, 2.73f, -4.06f),
                new Vector3(-0.083f, 1.35f, -4.19f)
            };
            var right = Array.ConvertAll(left, p => new Vector3(-p.x, p.y, p.z));
            return Loft("ExplorerFin", new[] { left, right }, 2, (station, side) => side == 2 ? 1 : 0);
        }

        private void AddGear(Transform root)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 point = new Vector3(side * 1.02f, 0.31f, -0.38f);
                Beam("Fixed main landing gear", root, new Vector3(side * 0.48f, 0.94f, -0.24f), point, 0.11f, metal);
                Wheel(root, point, 0.62f);
            }
            var nose = new Vector3(0f, 0.25f, 2.18f);
            Beam("Nose gear", root, new Vector3(0f, 0.91f, 2.05f), nose, 0.09f, metal);
            Wheel(root, nose, 0.49f);
        }

        private void Wheel(Transform root, Vector3 point, float diameter)
        {
            Transform tire = Primitive(PrimitiveType.Cylinder, "Tire", root, point,
                new Vector3(diameter, 0.099f, diameter), dark);
            tire.localRotation = Quaternion.Euler(0, 0, 90);
            Transform hub = Primitive(PrimitiveType.Cylinder, "Wheel hub", root, point,
                new Vector3(diameter * 0.51f, 0.104f, diameter * 0.51f), metal);
            hub.localRotation = tire.localRotation;
        }

        private Transform AddPropeller(Transform root)
        {
            var pivot = Node("Propeller", root, new Vector3(0f, 1.29f, 3.25f));
            Primitive(PrimitiveType.Sphere, "Coral spinner", pivot, new Vector3(0f, 0f, 0.12f),
                new Vector3(0.42f, 0.42f, 0.46f), coral);

            for (int i = 0; i < 2; i++)
            {
                var blade = Node("Propeller blade", pivot, Vector3.zero);
                blade.localRotation = Quaternion.Euler(0f, 0f, i * 180f);
                Box("Blade composite", blade, new Vector3(0.035f, 0.55f, 0.03f), new Vector3(0.14f, 0.95f, 0.042f), dark);
                Box("Blade safety tip", blade, new Vector3(0.035f, 1.02f, 0.03f), new Vector3(0.14f, 0.16f, 0.044f), propTips);
            }
            return pivot;
        }

        private static Mesh Loft(string name, Vector3[][] sections, int surfaceCount, Func<int, int, int> surface)
        {
            int ringSize = sections[0].Length;
            var vertices = new Vector3[ringSize * sections.Length + 2];
            var triangles = new List<int>[surfaceCount];
            for (int m = 0; m < triangles.Length; m++) triangles[m] = new List<int>();
            var centers = new Vector3[sections.Length];
            for (int ring = 0; ring < sections.Length; ring++)
            {
                sections[ring].CopyTo(vertices, ring * ringSize);
                foreach (Vector3 point in sections[ring]) centers[ring] += point / ringSize;
            }

            for (int ring = 0; ring < sections.Length - 1; ring++)
            for (int i = 0; i < ringSize; i++)
            {
                int a = ring * ringSize + i;
                int b = ring * ringSize + (i + 1) % ringSize;
                int c = a + ringSize;
                int d = b + ringSize;
                Vector3 outside = (vertices[a] + vertices[b] + vertices[c] + vertices[d]) * 0.25f
                    - (centers[ring] + centers[ring + 1]) * 0.5f;
                List<int> indices = triangles[surface(ring, i)];
                AddFacing(vertices, indices, a, b, c, outside);
                AddFacing(vertices, indices, b, d, c, outside);
            }

            int firstCap = vertices.Length - 2;
            int lastCap = firstCap + 1;
            int lastRing = (sections.Length - 1) * ringSize;
            vertices[firstCap] = centers[0];
            vertices[lastCap] = centers[centers.Length - 1];
            for (int i = 0; i < ringSize; i++)
            {
                int j = (i + 1) % ringSize;
                AddFacing(vertices, triangles[surface(0, i)], firstCap, i, j, centers[0] - centers[1]);
                AddFacing(vertices, triangles[surface(sections.Length - 2, i)], lastCap, lastRing + i, lastRing + j,
                    centers[centers.Length - 1] - centers[centers.Length - 2]);
            }
            return SaveMesh(name, vertices, triangles);
        }

        private static void AddFacing(Vector3[] mesh, List<int> indices, int a, int b, int c, Vector3 facing)
        {
            bool reverse = Vector3.Dot(Vector3.Cross(mesh[b] - mesh[a], mesh[c] - mesh[a]), facing) < 0f;
            indices.Add(a);
            indices.Add(reverse ? c : b);
            indices.Add(reverse ? b : c);
        }
    }
}

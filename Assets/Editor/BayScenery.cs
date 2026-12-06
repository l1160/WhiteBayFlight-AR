using System.Collections.Generic;
using UnityEngine;
using static WhiteBayAR.Editor.ModelBuilder;

namespace WhiteBayAR.Editor
{
    internal sealed class BayScenery
    {
        private const float PlaneScale = 2.60f;
        private const float RingOpening = 0.94f;
        private readonly ModelBuilder art;
        public BayScenery(ModelBuilder art) => this.art = art;

        public void Build(TableFlightSession session)
        {
            Transform table = session.Table;
            Material deep = art.Paint("Deep Tide Base", "245663");
            Material sea = art.Paint("Bay Water", "428C97");
            Material sand = art.Paint("Sandy Shore", "E3C89B");
            Material grass = art.Paint("Terrace Green", "83A971");
            Material ridge = art.Paint("Hill Green", "60816B");
            Material stone = art.Paint("Buoy Ivory", "EFE4CA");
            Material coral = art.Paint("Coast Coral", "D87052");
            Material roofs = art.Paint("Harbour Teal", "366A72");
            Material asphalt = art.Paint("Runway", "485761");

            Primitive(PrimitiveType.Cylinder, "沙盘底座", table, new Vector3(0, -4.2f, 0),
                new Vector3(168, 2.0f, 154), deep);
            Primitive(PrimitiveType.Cylinder, "海湾", table, new Vector3(0, -2.13f, 0),
                new Vector3(165, 0.49f, 151), sea);
            Island(table, "机场主岛", new Vector3(-18, -0.26f, -1), new Vector2(34, 56), 0.16f, 0.6f, sand, grass, ridge);
            Island(table, "北岸", new Vector3(30, 0, 45), new Vector2(24, 13), 8f, 2.3f, sand, grass, ridge);
            Island(table, "灯塔岛", new Vector3(54, 0, -31), new Vector2(17.5f, 10), 5.7f, 3.4f, sand, grass, ridge);
            Island(table, "西礁", new Vector3(-57, 0, 22), new Vector2(11, 16), 4f, 1.1f, sand, grass, ridge);

            Box("跑道", table, new Vector3(-17, -0.15f, -8), new Vector3(11.4f, 0.30f, 80), asphalt);
            for (int i = 0; i < 11; i++)
                Box("跑道中线", table, new Vector3(-17, 0.01f, -45 + i * 7), new Vector3(0.42f, 0.02f, 3.1f), stone);
            for (int side = -1; side <= 1; side += 2)
            {
                Box("跑道边线", table, new Vector3(-17 + side * 5.1f, 0.01f, -8), new Vector3(0.24f, 0.02f, 79.5f), stone);
                for (int i = 0; i < 5; i++)
                    Box("跑道灯", table, new Vector3(-17 + side * 6.05f, 0.12f, -45 + i * 18),
                        new Vector3(0.49f, 0.26f, 0.49f), coral);
            }

            for (int i = 0; i < 3; i++)
            {
                Transform hangar = Node("海岸机库", table, new Vector3(-37.5f, 0, -18 + 12 * i));
                Box("机库墙", hangar, new Vector3(0, 1.6f, 0), new Vector3(7.6f, 3.2f, 7.7f), stone);
                Box("机库门", hangar, new Vector3(3.83f, 1.35f, 0), new Vector3(0.12f, 2.3f, 5.7f), roofs);
                for (int side = -1; side <= 1; side += 2)
                {
                    Transform slab = Box("坡屋面", hangar, new Vector3(side * 2f, 3.79f, 0f),
                        new Vector3(4.5f, 0.33f, 8.25f), i == 1 ? coral : roofs);
                    slab.localRotation = Quaternion.Euler(0, 0, -side * 15);
                }
            }

            Box("塔台立柱", table, new Vector3(0.4f, 2.2f, -22), new Vector3(2.1f, 4.9f, 2.1f), stone);
            Box("塔台观察窗", table, new Vector3(0.4f, 5f, -22), new Vector3(3.4f, 1.6f, 3.4f), roofs);
            Box("塔台屋顶", table, new Vector3(0.4f, 5.94f, -22), new Vector3(3.9f, 0.35f, 3.9f), coral);
            Transform light = Node("灯塔", table, new Vector3(54, 4.8f, -31));
            Primitive(PrimitiveType.Cylinder, "塔身", light, new Vector3(0, 1.8f, 0), new Vector3(1.9f, 3f, 1.9f), stone);
            Primitive(PrimitiveType.Cylinder, "灯塔色带", light, new Vector3(0, 2.35f, 0), new Vector3(1.97f, 0.56f, 1.97f), coral);
            Primitive(PrimitiveType.Cylinder, "灯室", light, new Vector3(0, 4.6f, 0), new Vector3(1.54f, .59f, 1.54f),
                art.Paint("Beacon Amber", "FFC573", true));
            Primitive(PrimitiveType.Cylinder, "灯塔帽", light, new Vector3(0, 5.12f, 0), new Vector3(2.17f, .2f, 2.17f), roofs);

            Material bark = art.Paint("Miniature Trunks", "84664D");
            for (int i = 0; i < 16; i++)
            {
                float x = i % 2 == 0 ? -42 + Mathf.Sin(i * 7f) * 3 : -1 + Mathf.Sin(i * 7f) * 3;
                float z = -37 + i * 4.8f;
                float h = 2.2f + 1.2f * Mathf.Abs(Mathf.Cos(i * 2.1f));
                Beam("海岸树干", table, new Vector3(x, -0.1f, z), new Vector3(x, h, z), 0.29f, bark);
                Primitive(PrimitiveType.Sphere, "树冠", table, new Vector3(x, h, z),
                    new Vector3(h * 0.87f, h * 0.75f, h * 0.86f), i % 3 == 0 ? ridge : grass);
            }

            session.Waiting = art.Paint("Gate Cyan", "74C1CD", true);
            session.Active = art.Paint("Gate Gold", "FFD47C", true);
            session.Passed = art.Paint("Gate Jade", "6BE8BA", true);
            session.GateRenderers = new MeshRenderer[TableFlightModel.Gates.Length];
            Mesh ring = RingMesh();
            for (int i = 0; i < session.GateRenderers.Length; i++)
            {
                Transform gate = Node($"航线圈 {i + 1}", table, TableFlightModel.Gates[i]);
                gate.localRotation = Quaternion.LookRotation(TableFlightModel.GateNormal(i));
                var renderer = Model("飞行环", gate, ring, i == 0 ? session.Active : session.Waiting);
                float halfHeight = TableFlightModel.GateVerticalRadius / RingOpening;
                renderer.transform.localScale = new Vector3(
                    TableFlightModel.GateHorizontalRadius / RingOpening, halfHeight, halfHeight);
                session.GateRenderers[i] = renderer;
            }

            session.Plane = Node("玩家飞机", table, TableFlightModel.Start);
            Transform airframe = new ExteriorAircraftArt(art).Build(session.Plane, out Transform propeller);
            airframe.localScale = Vector3.one * PlaneScale;
            session.Propeller = propeller;
        }

        private static void Island(Transform table, string name, Vector3 center, Vector2 radius, float peak,
            float seed, Material sand, Material grass, Material ridge)
        {
            const int segments = 22;
            float[] scale = { 1f, 0.86f, 0.62f, 0.28f };
            float[] heights = { -1.71f, -0.6f, peak * 0.28f - 0.22f, peak * 0.82f - 0.10f };
            var vertices = new Vector3[4 * segments + 1];
            var beach = new List<int>();
            var green = new List<int>();
            var crest = new List<int>();
            for (int i = 0; i < scale.Length; i++)
            for (int j = 0; j < segments; j++)
            {
                float ang = j * (2f * Mathf.PI / segments);
                float wobble = 1 + 0.10f * Mathf.Sin(ang * 3f + seed) + 0.06f * Mathf.Cos(ang * 5f - seed);
                vertices[i * segments + j] = new Vector3(Mathf.Cos(ang) * radius.x * scale[i] * wobble,
                    heights[i] + (i > 1 ? Mathf.Sin(ang * 2 + seed) * peak * 0.11f : 0),
                    Mathf.Sin(ang) * radius.y * scale[i] * wobble);
                if (i == 3) continue;
                int a = i * segments + j;
                int b = i * segments + (j + 1) % segments;
                List<int> material = i == 0 ? beach : i == 2 && j % 7 < 2 ? crest : green;
                material.AddRange(new[] { a, a + segments, b, b, a + segments, b + segments });
            }
            int peakIndex = vertices.Length - 1;
            vertices[peakIndex] = new Vector3(radius.x * .08f, peak - .08f, -radius.y * .1f);
            for (int j = 0; j < segments; j++)
                green.AddRange(new[] { 3 * segments + j, peakIndex, 3 * segments + (j + 1) % segments });
            Model(name, table, SaveMesh(name, vertices, beach, green, crest), sand, grass, ridge)
                .transform.localPosition = center;
        }

        private static Mesh RingMesh()
        {
            const int count = 56;
            var vertices = new Vector3[count * 4];
            var faces = new List<int>();
            for (int i = 0; i < count; i++)
            {
                float theta = i * 2f * Mathf.PI / count;
                var direction = new Vector3(Mathf.Cos(theta), Mathf.Sin(theta), 0);
                int a = i * 4;
                int b = ((i + 1) % count) * 4;
                vertices[a] = direction * RingOpening + Vector3.back * .047f;
                vertices[a + 1] = direction + Vector3.back * .047f;
                vertices[a + 2] = direction + Vector3.forward * .047f;
                vertices[a + 3] = direction * RingOpening + Vector3.forward * .047f;
                for (int j = 0; j < 4; j++)
                {
                    int next = (j + 1) % 4;
                    faces.AddRange(new[] { a + j, b + j, a + next, a + next, b + j, b + next });
                }
            }
            return SaveMesh("WhiteBayRing", vertices, faces);
        }
    }
}

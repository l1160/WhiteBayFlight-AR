using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace WhiteBayAR.Editor
{
    internal sealed class ModelBuilder
    {
        public const string Generated = "Assets/Generated";
        private readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();

        public Material Paint(string name, string hex, bool unlit = false)
        {
            if (materials.TryGetValue(name, out Material existing)) return existing;
            string path = $"{Generated}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find(unlit ? "Unlit/Color" : "Standard"));
                AssetDatabase.CreateAsset(material, path);
            }
            material.color = Color(hex);
            if (!unlit) material.SetFloat("_Glossiness", 0.2f);
            EditorUtility.SetDirty(material);
            materials.Add(name, material);
            return material;
        }

        public static Color Color(string hex)
        {
            ColorUtility.TryParseHtmlString("#" + hex, out Color color);
            return color;
        }

        public static Transform Node(string name, Transform parent, Vector3 position)
        {
            var item = new GameObject(name).transform;
            item.SetParent(parent, false);
            item.localPosition = position;
            return item;
        }

        public static Transform Primitive(PrimitiveType type, string name, Transform parent, Vector3 point,
            Vector3 size, Material paint)
        {
            var item = GameObject.CreatePrimitive(type);
            Object.DestroyImmediate(item.GetComponent<Collider>());
            item.name = name;
            item.transform.SetParent(parent, false);
            item.transform.localPosition = point;
            item.transform.localScale = size;
            item.GetComponent<MeshRenderer>().sharedMaterial = paint;
            return item.transform;
        }

        public static Transform Box(string name, Transform parent, Vector3 point, Vector3 size, Material paint)
        {
            return Primitive(PrimitiveType.Cube, name, parent, point, size, paint);
        }

        public static void Beam(string name, Transform parent, Vector3 a, Vector3 b, float width, Material paint)
        {
            Vector3 delta = b - a;
            Transform bar = Box(name, parent, (a + b) * 0.5f, new Vector3(width, delta.magnitude, width), paint);
            bar.localRotation = Quaternion.FromToRotation(Vector3.up, delta);
        }

        public static MeshRenderer Model(string name, Transform parent, Mesh mesh, params Material[] paints)
        {
            var item = Node(name, parent, Vector3.zero).gameObject;
            item.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = item.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = paints;
            return renderer;
        }

        public static Mesh SaveMesh(string name, Vector3[] vertices, params List<int>[] indices)
        {
            var mesh = new Mesh { name = name, vertices = vertices, subMeshCount = indices.Length };
            for (int i = 0; i < indices.Length; i++) mesh.SetTriangles(indices[i], i);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            string path = $"{Generated}/{name}.asset";
            Mesh asset = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (asset == null)
            {
                AssetDatabase.CreateAsset(mesh, path);
                return mesh;
            }
            EditorUtility.CopySerialized(mesh, asset);
            EditorUtility.SetDirty(asset);
            Object.DestroyImmediate(mesh);
            return asset;
        }
    }
}

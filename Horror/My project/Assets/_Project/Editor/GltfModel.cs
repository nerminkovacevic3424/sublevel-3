using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace HorrorGame.EditorTools
{
    /// <summary>
    /// A small reader for the glTF files the downloaded models come in (.glb, or .gltf with files
    /// next to it). It only reads what the game needs: meshes, one skin, materials and pictures.
    /// Everything it returns is already in Unity's left-handed space (x is mirrored).
    /// </summary>
    public sealed class GltfModel
    {
        // ---------------------------------------------------------------- file layout (names fixed by the format)
#pragma warning disable 0649
        [Serializable] private class Root
        {
            public Scene[] scenes; public int scene; public Node[] nodes; public MeshDef[] meshes; public Accessor[] accessors;
            public View[] bufferViews; public Buf[] buffers; public Mat[] materials; public Tex[] textures; public Img[] images; public Skin[] skins;
        }
        [Serializable] private class Scene { public int[] nodes; }
        [Serializable] public class Node { public string name; public int mesh = -1; public int skin = -1; public int[] children; public float[] matrix, translation, rotation, scale; }
        [Serializable] private class MeshDef { public Prim[] primitives; }
        [Serializable] private class Prim { public Attr attributes; public int indices = -1; public int material = -1; }
        [Serializable] private class Attr { public int POSITION = -1, NORMAL = -1, TEXCOORD_0 = -1, JOINTS_0 = -1, WEIGHTS_0 = -1; }
        [Serializable] private class Accessor { public int bufferView = -1; public int byteOffset; public int componentType; public int count; public string type; public bool normalized; }
        [Serializable] private class View { public int byteOffset, byteLength, byteStride; }
        [Serializable] private class Buf { public string uri; }
        [Serializable] private class TexRef { public int index = -1; }
        [Serializable] private class Pbr { public float[] baseColorFactor; public TexRef baseColorTexture; public TexRef metallicRoughnessTexture; public float metallicFactor = 1f, roughnessFactor = 1f; }
        [Serializable] private class Mat { public string name; public string alphaMode; public bool doubleSided; public Pbr pbrMetallicRoughness; public TexRef normalTexture; }
        [Serializable] private class Tex { public int source = -1; }
        [Serializable] private class Img { public string uri; public string mimeType; public int bufferView = -1; }
        [Serializable] private class Skin { public int[] joints; public int inverseBindMatrices = -1; }
#pragma warning restore 0649

        public sealed class Primitive
        {
            public int material;
            public Vector3[] positions, normals;
            public Vector2[] uvs;
            public int[] triangles;
            public Vector4[] joints;   // indices into Joints
            public Vector4[] weights;
        }

        public sealed class MaterialInfo
        {
            public string name;
            public Color color = Color.white;
            public float metallic = 1f, roughness = 1f;
            public bool cutout, seeThrough, doubleSided; // leaves and wire; glass; both sides shown
            public byte[] baseColor, metalRough, normal; // picture files as stored (png or jpg)
        }

        private readonly Root root;
        private readonly byte[] bin;
        private readonly string folder;
        private readonly Matrix4x4[] world;
        private readonly int[] parent;

        public IReadOnlyList<Node> Nodes => root.nodes;
        public int MaterialCount => root.materials != null ? root.materials.Length : 0;
        public int[] Joints => root.skins[0].joints;
        public int ParentOf(int node) => parent[node];

        /// <summary>False for nodes in the file that the scene does not show.</summary>
        public bool IsInScene(int node) => world[node] != default;

        public GltfModel(string path)
        {
            byte[] file = File.ReadAllBytes(path);
            folder = Path.GetDirectoryName(path);
            string json;
            if (file.Length > 20 && file[0] == 'g' && file[1] == 'l' && file[2] == 'T' && file[3] == 'F')
            {
                int length = BitConverter.ToInt32(file, 12);
                json = Encoding.UTF8.GetString(file, 20, length);
                bin = new byte[file.Length - 28 - length];
                Array.Copy(file, 28 + length, bin, 0, bin.Length);
                root = JsonUtility.FromJson<Root>(json);
            }
            else
            {
                root = JsonUtility.FromJson<Root>(Encoding.UTF8.GetString(file));
                bin = File.ReadAllBytes(Path.Combine(folder, root.buffers[0].uri));
            }

            world = new Matrix4x4[root.nodes.Length];
            parent = new int[root.nodes.Length];
            for (int i = 0; i < parent.Length; i++) parent[i] = -1;
            foreach (int n in root.scenes[root.scene].nodes) Walk(n, Matrix4x4.identity);
        }

        private void Walk(int index, Matrix4x4 parentWorld)
        {
            Node n = root.nodes[index];
            Matrix4x4 local;
            if (n.matrix != null && n.matrix.Length == 16)
            {
                local = new Matrix4x4();
                for (int i = 0; i < 16; i++) local[i] = n.matrix[i]; // both are column-major
            }
            else
            {
                local = Matrix4x4.TRS(
                    Has(n.translation, 3) ? new Vector3(n.translation[0], n.translation[1], n.translation[2]) : Vector3.zero,
                    Has(n.rotation, 4) ? new Quaternion(n.rotation[0], n.rotation[1], n.rotation[2], n.rotation[3]) : Quaternion.identity,
                    Has(n.scale, 3) ? new Vector3(n.scale[0], n.scale[1], n.scale[2]) : Vector3.one);
            }
            world[index] = parentWorld * local;
            if (n.children == null) return;
            foreach (int c in n.children)
            {
                parent[c] = index;
                Walk(c, world[index]);
            }
        }

        private static bool Has(float[] a, int n) => a != null && a.Length == n;

        /// <summary>Node to world in the file's own right-handed space.</summary>
        public Matrix4x4 RawWorld(int node) => world[node];

        /// <summary>From the file's space to Unity's: mirror x.</summary>
        public static Vector3 Flip(Vector3 v) => new Vector3(-v.x, v.y, v.z);

        public Vector3 JointPosition(int node) => Flip(world[node].GetColumn(3));

        /// <summary>
        /// The triangles of a node, in Unity space. A skinned node is posed by its skeleton first, so
        /// the result always stands where the file shows it.
        /// </summary>
        public List<Primitive> Read(int nodeIndex, int relativeTo = -1)
        {
            Node node = root.nodes[nodeIndex];
            var result = new List<Primitive>();
            bool skinned = node.skin >= 0;
            Matrix4x4 m = relativeTo >= 0 ? world[relativeTo].inverse * world[nodeIndex] : world[nodeIndex];
            Matrix4x4[] pose = null;
            if (skinned)
            {
                Skin skin = root.skins[node.skin];
                float[] ibm = Floats(skin.inverseBindMatrices, 16);
                pose = new Matrix4x4[skin.joints.Length];
                for (int j = 0; j < pose.Length; j++)
                {
                    var inverse = new Matrix4x4();
                    for (int i = 0; i < 16; i++) inverse[i] = ibm[j * 16 + i];
                    pose[j] = world[skin.joints[j]] * inverse;
                }
            }

            foreach (Prim p in root.meshes[node.mesh].primitives)
            {
                float[] pos = Floats(p.attributes.POSITION, 3);
                float[] nor = p.attributes.NORMAL >= 0 ? Floats(p.attributes.NORMAL, 3) : null;
                float[] uv = p.attributes.TEXCOORD_0 >= 0 ? Floats(p.attributes.TEXCOORD_0, 2) : null;
                float[] joint = skinned ? Floats(p.attributes.JOINTS_0, 4) : null;
                float[] weight = skinned ? Floats(p.attributes.WEIGHTS_0, 4) : null;
                int count = pos.Length / 3;
                var prim = new Primitive
                {
                    material = Mathf.Max(0, p.material),
                    positions = new Vector3[count],
                    normals = nor != null ? new Vector3[count] : null,
                    uvs = new Vector2[count],
                    joints = skinned ? new Vector4[count] : null,
                    weights = skinned ? new Vector4[count] : null,
                };
                Matrix4x4 normalMatrix = m.inverse.transpose;
                for (int i = 0; i < count; i++)
                {
                    var v = new Vector3(pos[i * 3], pos[i * 3 + 1], pos[i * 3 + 2]);
                    Vector3 n = nor != null ? new Vector3(nor[i * 3], nor[i * 3 + 1], nor[i * 3 + 2]) : Vector3.up;
                    if (skinned)
                    {
                        var j = new Vector4(joint[i * 4], joint[i * 4 + 1], joint[i * 4 + 2], joint[i * 4 + 3]);
                        var w = new Vector4(weight[i * 4], weight[i * 4 + 1], weight[i * 4 + 2], weight[i * 4 + 3]);
                        float sum = w.x + w.y + w.z + w.w;
                        if (sum > 1e-6f) w /= sum; else w = new Vector4(1f, 0f, 0f, 0f);
                        Vector3 v2 = Vector3.zero, n2 = Vector3.zero;
                        for (int k = 0; k < 4; k++)
                        {
                            if (w[k] <= 0f) continue;
                            Matrix4x4 b = pose[(int)j[k]];
                            v2 += b.MultiplyPoint3x4(v) * w[k];
                            n2 += b.MultiplyVector(n) * w[k];
                        }
                        v = v2;
                        n = n2;
                        prim.joints[i] = j;
                        prim.weights[i] = w;
                    }
                    else
                    {
                        v = m.MultiplyPoint3x4(v);
                        n = normalMatrix.MultiplyVector(n);
                    }
                    prim.positions[i] = Flip(v);
                    if (nor != null) prim.normals[i] = Flip(n).normalized;
                    if (uv != null) prim.uvs[i] = new Vector2(uv[i * 2], 1f - uv[i * 2 + 1]);
                }
                prim.triangles = p.indices >= 0 ? Ints(p.indices) : Sequence(count);
                bool mirrored = !skinned && m.determinant < 0f;
                if (!mirrored) // mirroring x turns the triangles inside out: swap them back
                    for (int i = 0; i + 2 < prim.triangles.Length; i += 3)
                        (prim.triangles[i + 1], prim.triangles[i + 2]) = (prim.triangles[i + 2], prim.triangles[i + 1]);
                result.Add(prim);
            }
            return result;
        }

        public MaterialInfo ReadMaterial(int index)
        {
            Mat m = root.materials[index];
            var info = new MaterialInfo { name = string.IsNullOrEmpty(m.name) ? "Material" + index : m.name };
            info.cutout = m.alphaMode == "MASK";
            info.seeThrough = m.alphaMode == "BLEND";
            info.doubleSided = m.doubleSided;
            Pbr p = m.pbrMetallicRoughness;
            if (p != null)
            {
                if (Has(p.baseColorFactor, 4)) info.color = new Color(p.baseColorFactor[0], p.baseColorFactor[1], p.baseColorFactor[2], p.baseColorFactor[3]);
                info.metallic = p.metallicFactor;
                info.roughness = p.roughnessFactor;
                info.baseColor = Picture(p.baseColorTexture);
                info.metalRough = Picture(p.metallicRoughnessTexture);
            }
            info.normal = Picture(m.normalTexture);
            return info;
        }

        private byte[] Picture(TexRef t)
        {
            if (t == null || t.index < 0 || root.textures == null) return null;
            Img img = root.images[root.textures[t.index].source];
            if (img.bufferView < 0) return string.IsNullOrEmpty(img.uri) ? null : File.ReadAllBytes(Path.Combine(folder, Uri.UnescapeDataString(img.uri)));
            View v = root.bufferViews[img.bufferView];
            var data = new byte[v.byteLength];
            Array.Copy(bin, v.byteOffset, data, 0, data.Length);
            return data;
        }

        private static int[] Sequence(int n)
        {
            var a = new int[n];
            for (int i = 0; i < n; i++) a[i] = i;
            return a;
        }

        private int[] Ints(int accessor)
        {
            float[] f = Floats(accessor, 1, out uint[] whole);
            var r = new int[f.Length];
            for (int i = 0; i < r.Length; i++) r[i] = (int)whole[i];
            return r;
        }

        private float[] Floats(int accessor, int width) => Floats(accessor, width, out _);

        private float[] Floats(int accessor, int width, out uint[] whole)
        {
            Accessor a = root.accessors[accessor];
            View v = root.bufferViews[a.bufferView];
            int size = a.componentType == 5126 || a.componentType == 5125 ? 4 : a.componentType == 5123 || a.componentType == 5122 ? 2 : 1;
            int stride = v.byteStride > 0 ? v.byteStride : size * width;
            int start = v.byteOffset + a.byteOffset;
            var result = new float[a.count * width];
            whole = new uint[result.Length];
            for (int i = 0; i < a.count; i++)
                for (int k = 0; k < width; k++)
                {
                    int at = start + i * stride + k * size, o = i * width + k;
                    switch (a.componentType)
                    {
                        case 5126: result[o] = BitConverter.ToSingle(bin, at); break;
                        case 5125: whole[o] = BitConverter.ToUInt32(bin, at); result[o] = whole[o]; break;
                        case 5123: whole[o] = BitConverter.ToUInt16(bin, at); result[o] = a.normalized ? whole[o] / 65535f : whole[o]; break;
                        case 5121: whole[o] = bin[at]; result[o] = a.normalized ? whole[o] / 255f : whole[o]; break;
                        default: throw new NotSupportedException("glTF component type " + a.componentType);
                    }
                }
            return result;
        }
    }
}

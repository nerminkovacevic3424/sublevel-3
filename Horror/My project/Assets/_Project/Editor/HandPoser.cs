using System.Collections.Generic;
using System.Linq;
using HorrorGame.Weapons;
using UnityEngine;

namespace HorrorGame.EditorTools
{
    /// <summary>
    /// Fits a hand to an object: moves the palm in until it touches, then closes each finger, joint by
    /// joint, until it meets the surface. So every grip follows the real shape of the model it holds.
    /// </summary>
    public sealed class HandPoser
    {
        private const float FingerRadius = 0.0085f;
        private const float PalmRadius = 0.018f;
        private static readonly string[] FingerNames = { "point", "middle", "ring", "pink", "thumb" };

        private readonly ViewArms.Arm arm;
        private readonly Quaternion[] open;
        private readonly bool isRight;

        /// <summary>Triangle soup in world space, three points per triangle.</summary>
        public sealed class Surface
        {
            public readonly List<Vector3> Points = new List<Vector3>();

            public Surface Add(Transform root)
            {
                foreach (MeshFilter f in root.GetComponentsInChildren<MeshFilter>(true))
                    Append(f.sharedMesh.vertices, f.sharedMesh.triangles, f.transform.localToWorldMatrix);
                return this;
            }

            /// <summary>The hand of a posed arm (its triangles past the wrist).</summary>
            public Surface AddHand(SkinnedMeshRenderer skin, ViewArms.Arm a)
            {
                var baked = new Mesh();
                skin.BakeMesh(baked, true);
                Vector3[] v = baked.vertices;
                int[] t = baked.triangles;
                Matrix4x4 m = skin.transform.localToWorldMatrix;
                for (int i = 0; i + 2 < t.Length; i += 3)
                {
                    Vector3 p = m.MultiplyPoint3x4(v[t[i]]);
                    if ((p - a.wrist.position).sqrMagnitude > 0.25f * 0.25f) continue;
                    if (a.wrist.InverseTransformPoint(p).z < 0.02f) continue;
                    Points.Add(p);
                    Points.Add(m.MultiplyPoint3x4(v[t[i + 1]]));
                    Points.Add(m.MultiplyPoint3x4(v[t[i + 2]]));
                }
                Object.DestroyImmediate(baked);
                return this;
            }

            private void Append(Vector3[] v, int[] t, Matrix4x4 m)
            {
                var w = new Vector3[v.Length];
                for (int i = 0; i < v.Length; i++) w[i] = m.MultiplyPoint3x4(v[i]);
                foreach (int i in t) Points.Add(w[i]);
            }

            /// <summary>Only the triangles near a point, so the many distance checks stay quick.</summary>
            public Surface Near(Vector3 centre, float radius)
            {
                var near = new Surface();
                float r2 = radius * radius;
                for (int i = 0; i + 2 < Points.Count; i += 3)
                    if ((Closest(centre, Points[i], Points[i + 1], Points[i + 2]) - centre).sqrMagnitude < r2)
                        for (int k = 0; k < 3; k++) near.Points.Add(Points[i + k]);
                return near;
            }

            public bool Touches(Vector3 p, float radius)
            {
                float r2 = radius * radius;
                for (int i = 0; i + 2 < Points.Count; i += 3)
                {
                    Vector3 a = Points[i], b = Points[i + 1], c = Points[i + 2];
                    if (p.x < Mathf.Min(a.x, Mathf.Min(b.x, c.x)) - radius || p.x > Mathf.Max(a.x, Mathf.Max(b.x, c.x)) + radius) continue;
                    if (p.y < Mathf.Min(a.y, Mathf.Min(b.y, c.y)) - radius || p.y > Mathf.Max(a.y, Mathf.Max(b.y, c.y)) + radius) continue;
                    if (p.z < Mathf.Min(a.z, Mathf.Min(b.z, c.z)) - radius || p.z > Mathf.Max(a.z, Mathf.Max(b.z, c.z)) + radius) continue;
                    if ((Closest(p, a, b, c) - p).sqrMagnitude < r2) return true;
                }
                return false;
            }

            /// <summary>Closest point on a triangle (Ericson, Real-Time Collision Detection).</summary>
            private static Vector3 Closest(Vector3 p, Vector3 a, Vector3 b, Vector3 c)
            {
                Vector3 ab = b - a, ac = c - a, ap = p - a;
                float d1 = Vector3.Dot(ab, ap), d2 = Vector3.Dot(ac, ap);
                if (d1 <= 0f && d2 <= 0f) return a;
                Vector3 bp = p - b;
                float d3 = Vector3.Dot(ab, bp), d4 = Vector3.Dot(ac, bp);
                if (d3 >= 0f && d4 <= d3) return b;
                float vc = d1 * d4 - d3 * d2;
                if (vc <= 0f && d1 >= 0f && d3 <= 0f) return a + ab * (d1 / (d1 - d3));
                Vector3 cp = p - c;
                float d5 = Vector3.Dot(ab, cp), d6 = Vector3.Dot(ac, cp);
                if (d6 >= 0f && d5 <= d6) return c;
                float vb = d5 * d2 - d1 * d6;
                if (vb <= 0f && d2 >= 0f && d6 <= 0f) return a + ac * (d2 / (d2 - d6));
                float va = d3 * d6 - d5 * d4;
                if (va <= 0f && d4 - d3 >= 0f && d5 - d6 >= 0f) return b + (c - b) * ((d4 - d3) / (d4 - d3 + (d5 - d6)));
                float denom = 1f / (va + vb + vc);
                return a + ab * (vb * denom) + ac * (vc * denom);
            }
        }

        /// <summary>
        /// How a thumb lies, in the hand's own space: x towards the thumb's side, y out of the back of the
        /// hand, z along the fingers. "nail" is where the thumbnail faces; the tip then bends the other way.
        /// </summary>
        public sealed class Thumb
        {
            public Vector3 root, tip, nail;

            /// <summary>Over the back of a pistol grip and forward along its far side.</summary>
            public static readonly Thumb Across = new Thumb { root = new Vector3(0.5f, -0.62f, 0.6f), tip = new Vector3(0.1f, -0.28f, 0.95f), nail = new Vector3(0.45f, -0.9f, 0f) };

            /// <summary>Beside the index finger, pointing the same way: the support hand.</summary>
            public static readonly Thumb Along = new Thumb { root = new Vector3(0.62f, -0.3f, 0.72f), tip = new Vector3(0.22f, -0.05f, 0.97f), nail = new Vector3(0.75f, 0.65f, 0f) };
        }

        public HandPoser(ViewArms.Arm arm, bool isRight)
        {
            this.arm = arm;
            this.isRight = isRight;
            open = arm.fingers.Select(f => f.localRotation).ToArray();
        }

        public static Transform[] Fingers(Transform armsRoot, string side)
        {
            Transform[] all = armsRoot.GetComponentsInChildren<Transform>(true);
            return FingerNames.SelectMany(f => Enumerable.Range(1, 3).Select(i => all.First(t => t.name == $"{side}_{f}{i}"))).ToArray();
        }

        /// <summary>
        /// Puts the hand on the surface. at = the point the palm goes for; fingers = where the straight
        /// fingers point; back = the direction the back of the hand faces. The pose object becomes a child of parent.
        /// </summary>
        public HandPose Grip(string name, Transform parent, Vector3 at, Vector3 fingers, Vector3 back, Surface surface, bool triggerFinger, bool closePalm = true, Thumb lies = null)
        {
            Quaternion rotation = Quaternion.LookRotation(fingers, back);
            Vector3 normal = rotation * Vector3.up;
            float knuckle = arm.wrist.InverseTransformPoint(arm.fingers[3].position).z;
            var palm = new Vector3(0f, 0f, knuckle * 0.8f);
            Surface near = surface.Near(at, 0.2f);

            // Palm: start clear of the object and move in until it touches.
            Vector3 wrist = at - rotation * palm;
            if (closePalm)
            {
                float side = isRight ? -1f : 1f; // x towards the thumb
                var pads = new[]
                {
                    new Vector3(0.024f * side, 0f, knuckle * 0.95f), new Vector3(0f, 0f, knuckle * 0.95f), new Vector3(-0.024f * side, 0f, knuckle * 0.9f),
                    new Vector3(0.012f * side, 0f, knuckle * 0.65f), new Vector3(-0.02f * side, 0f, knuckle * 0.6f),
                };
                for (float gap = 0.1f; gap > -0.03f; gap -= 0.002f)
                {
                    wrist = at - rotation * palm + normal * gap;
                    bool touching = false;
                    foreach (Vector3 pad in pads) touching |= near.Touches(wrist + rotation * pad, PalmRadius);
                    if (touching) break;
                }
            }
            arm.wrist.SetPositionAndRotation(wrist, rotation);

            for (int i = 0; i < arm.fingers.Length; i++) arm.fingers[i].localRotation = open[i];
            var bends = new float[arm.fingers.Length];
            var starts = new Quaternion[arm.fingers.Length];
            for (int f = 0; f < FingerNames.Length; f++)
            {
                bool thumb = f == 4;
                bool onTrigger = triggerFinger && f == 0;
                for (int j = 0; j < 3; j++)
                {
                    Transform bone = arm.fingers[f * 3 + j];
                    // Straighten first (keeping the fingers' natural spread), then close.
                    Quaternion start;
                    if (thumb && lies != null)
                    {
                        float s = isRight ? -1f : 1f;
                        Vector3 Own(Vector3 v) => new Vector3(v.x * s, v.y, v.z);
                        Quaternion root = Quaternion.LookRotation(Own(lies.root), Own(lies.nail));
                        start = j == 0 ? root : j == 1 ? Quaternion.Inverse(root) * Quaternion.LookRotation(Own(lies.tip), Own(lies.nail)) : Quaternion.identity;
                        if (j == 0) { bone.localRotation = start; continue; }
                    }
                    else if (thumb) start = open[f * 3 + j];
                    else if (j == 0)
                    {
                        Vector3 along = open[f * 3] * Vector3.forward;
                        start = Quaternion.LookRotation(new Vector3(along.x, 0f, Mathf.Max(0.2f, along.z)), Vector3.up);
                    }
                    else start = Quaternion.identity;

                    float from = thumb ? (lies != null ? -14f : -25f) : j == 0 ? -12f : 0f;
                    float to = thumb ? (lies != null ? 28f : j == 0 ? 30f : 45f) : onTrigger ? (j == 0 ? 22f : 38f) : j == 0 ? 80f : j == 1 ? 100f : 65f;
                    Transform tip = bone.GetChild(0);
                    float angle = from;
                    for (; angle < to; angle += 3f)
                    {
                        bone.localRotation = start * Quaternion.Euler(angle + 3f, 0f, 0f);
                        Vector3 a = bone.position, b = tip.position;
                        if (near.Touches(Vector3.Lerp(a, b, 0.55f), FingerRadius) || near.Touches(b, FingerRadius)) break;
                    }
                    bone.localRotation = start * Quaternion.Euler(angle, 0f, 0f);
                    bends[f * 3 + j] = angle;
                    starts[f * 3 + j] = start;
                }
            }
            // An index finger stopped early by a trigger guard would stick out: it lies with the one beside it.
            if (!triggerFinger)
                for (int j = 0; j < 3; j++)
                    if (bends[j] < bends[3 + j] * 0.8f) arm.fingers[j].localRotation = starts[j] * Quaternion.Euler(bends[3 + j] * 0.8f, 0f, 0f);

            var target = new GameObject(name).transform;
            target.SetParent(parent, false);
            target.SetPositionAndRotation(wrist, rotation);
            return new HandPose { target = target, fingers = arm.fingers.Select(f => f.localRotation).ToArray() };
        }
    }
}

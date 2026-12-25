using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using K = HorrorGame.EditorTools.Phase11LevelBuilder;

namespace HorrorGame.EditorTools
{
    /// <summary>People for the scenes of phase 28: the player's body, the soldier and the policeman, posed bone by bone and baked like the bodies in DeadWorker.</summary>
    internal static class Phase28Figures
    {
        private const int Version = 17;

        internal static void Make(bool force = false)
        {
            string stamp = ArtImporter.Output + "/F_TomPlate/version.txt";
            if (!force && File.Exists(stamp) && File.ReadAllText(stamp) == Version.ToString()) return;
            K.LoadMaterials();
            Phase6GameLoopBuilder.InitUi(); // the name on the radio needs the font
            GameObject Body(string skin = "Skin_Dan", string clothes = null)
            {
                GameObject go = Object.Instantiate(ArtImporter.Prefab("Body"));
                foreach (SkinnedMeshRenderer s in go.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                    s.sharedMaterials = s.sharedMaterials.Select(m => m.name == "Body_0" ? Painted(m, skin) : m.name == "Body_1" && clothes != null ? Painted(m, clothes) : m).ToArray();
                Eyes(go);
                return go;
            }

            // ---- Dan, seen through his own eyes: on his back, a hand before his face.
            void OnBack(DeadWorker.Bones b)
            {
                b.Turn("Hips", Quaternion.Euler(-90f, 0f, 0f));
                b.Aim("Neck", "Head", new Vector3(0f, 0.35f, -1f));
                b.Aim("LeftUpLeg", "LeftLeg", new Vector3(-0.2f, 0.05f, 1f)); b.Aim("LeftLeg", "LeftFoot", new Vector3(-0.05f, 0f, 1f));
                b.Aim("RightUpLeg", "RightLeg", new Vector3(0.25f, 0.45f, 1f)); b.Aim("RightLeg", "RightFoot", new Vector3(0.1f, -0.45f, 1f));
                b.Reach("Left", b.all["Hips"].position + new Vector3(-0.42f, -0.04f, -0.05f), Vector3.left, new Vector3(-0.2f, 0f, 1f), Vector3.down, 14f);
            }
            Waking(Body, OnBack);
            DeadWorker.Pose("F_DanLying", Body(), b => { OnBack(b); b.Reach("Right", b.all["Hips"].position + new Vector3(0.3f, 0.16f, -0.3f), new Vector3(1f, 0f, 0f), new Vector3(-0.7f, 0.1f, 0.6f), Vector3.down, 16f); });

            // ---- a palm on a plate, at arm's length and at chest height; the wall is in front (+z)
            void Upright(DeadWorker.Bones b, float lean = 0.06f)
            {
                b.Aim("Spine", "Spine1", new Vector3(0f, 1f, lean));
                foreach ((string side, float s) in new[] { ("Left", -1f), ("Right", 1f) })
                {
                    b.Aim(side + "Arm", side + "ForeArm", new Vector3(s * 0.16f, -1f, 0.02f)); b.Aim(side + "ForeArm", side + "Hand", new Vector3(s * 0.05f, -1f, 0.14f)); b.Aim(side + "Hand", side + "HandMiddle1", new Vector3(0f, -1f, 0.1f));
                }
            }
            void Palm(DeadWorker.Bones b) { Upright(b); Vector3 h = b.all["Head"].position; b.Reach("Left", h + new Vector3(-0.1f, -0.26f, 0.42f), new Vector3(-0.7f, -1f, 0f), new Vector3(0.04f, 1f, 0f), Vector3.forward, 0f); }
            DeadWorker.Pose("F_DanPlate", Body(), Palm);
            GameObject small = Body();
            small.transform.localScale = Vector3.one;
            DeadWorker.Pose("F_BoyPlate", small, Palm);

            // ---- Tom, sitting along the wall (it is on his left) and leaning on it, his palm on the last override beside his head
            void Against(DeadWorker.Bones b)
            {
                b.Aim("Hips", "Spine", new Vector3(-0.1f, 0.97f, -0.16f)); b.Aim("Spine1", "Spine2", new Vector3(-0.16f, 0.97f, 0.06f)); b.Aim("Spine2", "Neck", new Vector3(-0.14f, 0.92f, 0.22f));
                b.Aim("Neck", "Head", new Vector3(-0.1f, 0.8f, 0.5f)); b.Aim("Head", "HeadTop_End", new Vector3(-0.22f, 0.72f, 0.62f));
                b.Aim("LeftUpLeg", "LeftLeg", new Vector3(-0.06f, 0.62f, 0.85f)); b.Aim("LeftLeg", "LeftFoot", new Vector3(0.02f, -0.95f, 0.45f)); b.Aim("LeftFoot", "LeftToeBase", new Vector3(-0.05f, -0.05f, 1f));
                b.Aim("RightUpLeg", "RightLeg", new Vector3(0.22f, 0.02f, 1f)); b.Aim("RightLeg", "RightFoot", new Vector3(0.05f, -0.1f, 1f)); b.Aim("RightFoot", "RightToeBase", new Vector3(0.4f, 0.8f, 0.3f));
                b.Reach("Right", b.all["RightUpLeg"].position + new Vector3(0.1f, 0.15f, 0.14f), new Vector3(1f, 0.1f, -0.5f), new Vector3(-0.35f, -0.12f, 0.9f), Vector3.down, 12f);
            }
            DeadWorker.Pose("F_TomPlate", Body("Skin_TomB"), b => { Against(b); Vector3 h = b.all["LeftArm"].position; b.Reach("Left", h + new Vector3(-0.13f, 0.2f, 0.34f), new Vector3(-0.15f, -1f, 0.1f), new Vector3(0f, 1f, 0.12f), Vector3.left, 1f); });
            DeadWorker.Pose("F_TomLetGo", Body("Skin_TomB"), b => { Against(b); b.Reach("Left", b.all["Hips"].position + new Vector3(0.02f, 0.13f, 0.24f), new Vector3(-0.6f, 0.2f, -0.4f), new Vector3(0.6f, -0.1f, 0.7f), Vector3.up, 18f); });

            // ---- Dr. Hale at the desk, writing
            DeadWorker.Pose("F_Hale", Body("Skin_Hale", "Clothes_Hale"), b =>
            {
                b.Aim("Spine", "Spine1", new Vector3(0f, 1f, 0.16f)); b.Aim("Spine1", "Spine2", new Vector3(0f, 1f, 0.22f)); b.Aim("Neck", "Head", new Vector3(0f, 0.85f, 0.4f)); b.Aim("Head", "HeadTop_End", new Vector3(0.03f, 0.93f, 0.28f));
                foreach ((string side, float s) in new[] { ("Left", -1f), ("Right", 1f) }) { b.Aim(side + "UpLeg", side + "Leg", new Vector3(s * 0.12f, 0.02f, 1f)); b.Aim(side + "Leg", side + "Foot", new Vector3(0f, -1f, 0.08f)); }
                Vector3 h = b.all["Hips"].position;
                b.Reach("Right", h + new Vector3(0.16f, 0.3f, 0.46f), new Vector3(1f, -0.6f, -0.2f), new Vector3(-0.35f, -0.1f, 1f), new Vector3(-0.5f, -1f, 0f), 26f);
                b.Reach("Left", h + new Vector3(-0.2f, 0.28f, 0.46f), new Vector3(-1f, -0.6f, -0.2f), new Vector3(0.4f, 0f, 1f), Vector3.down, 6f);
            }, (b, held) =>
            {
                Bandages(held, b);
                Doctor(held, b);
                Vector3 pen = b.all["RightHandIndex1"].position;
                Part(held, PrimitiveType.Cylinder, pen + new Vector3(-0.03f, 0.005f, 0.045f), Quaternion.Euler(38f, -25f, 0f), new Vector3(0.008f, 0.07f, 0.008f), K.darkMat);
            });

            // ---- the roadblock
            DeadWorker.Pose("F_HandsUp", Body(), b => { Upright(b, 0f); Vector3 h = b.all["Head"].position; foreach ((string side, float s) in new[] { ("Left", -1f), ("Right", 1f) }) b.Reach(side, h + new Vector3(s * 0.36f, 0.24f, 0.1f), new Vector3(s, -0.6f, 0f), new Vector3(s * 0.15f, 1f, 0f), Vector3.forward, 7f); });
            DeadWorker.Pose("F_ShotLying", Body(), DeadWorker.FaceDown);
            DeadWorker.Pose("F_Standing", Body(), b => { Upright(b, 0.12f); b.Aim("Neck", "Head", new Vector3(0.1f, 0.8f, 0.5f)); b.Aim("Head", "HeadTop_End", new Vector3(0.45f, 0.85f, 0.35f)); });
            DeadWorker.Pose("F_SoldierAim", Phase9MonsterBuilder.MakeSoldier(), b =>
            {
                Upright(b, 0.1f);
                b.Aim("LeftUpLeg", "LeftLeg", new Vector3(-0.1f, -1f, 0.28f)); b.Aim("RightUpLeg", "RightLeg", new Vector3(0.16f, -1f, -0.2f));
                Vector3 h = b.all["Head"].position;
                b.Reach("Right", h + new Vector3(0.15f, -0.17f, 0.24f), new Vector3(1f, -0.8f, 0f), new Vector3(-0.3f, -0.1f, 1f), new Vector3(-1f, 0f, -0.2f), 30f);
                b.Reach("Left", h + new Vector3(0.06f, -0.15f, 0.5f), new Vector3(-0.6f, -1f, 0f), new Vector3(0.7f, 0.2f, 0.7f), Vector3.up, 24f);
                b.Aim("Head", "HeadTop_End", new Vector3(0.12f, 1f, 0.08f));
            }, (b, held) =>
            {
                var gun = (GameObject)PrefabUtility.InstantiatePrefab(ArtImporter.Prefab("Rifle"), held);
                gun.transform.localPosition = b.all["RightHandMiddle1"].position + new Vector3(-0.03f, 0.04f, 0.02f);
            });
            DeadWorker.Pose("F_Medic", Phase9MonsterBuilder.MakeSoldier(), b =>
            {
                b.Aim("Hips", "Spine", new Vector3(0f, 0.9f, 0.35f)); b.Aim("Spine1", "Spine2", new Vector3(0f, 0.8f, 0.6f)); b.Aim("Neck", "Head", new Vector3(0f, 0.7f, 0.7f));
                b.Aim("LeftUpLeg", "LeftLeg", new Vector3(-0.2f, 0.05f, 1f)); b.Aim("LeftLeg", "LeftFoot", new Vector3(0f, -1f, -0.1f));
                b.Aim("RightUpLeg", "RightLeg", new Vector3(0.15f, -1f, 0.25f)); b.Aim("RightLeg", "RightFoot", new Vector3(0f, -0.1f, -1f)); b.Aim("RightFoot", "RightToeBase", new Vector3(0f, -1f, -0.1f));
                Vector3 h = b.all["Hips"].position;
                b.Reach("Right", h + new Vector3(0.12f, 0.02f, 0.62f), new Vector3(1f, 0f, -0.3f), new Vector3(0f, -0.4f, 1f), Vector3.down, 8f); b.Reach("Left", h + new Vector3(-0.12f, 0.12f, 0.5f), new Vector3(-1f, 0f, -0.3f), new Vector3(0.2f, -0.4f, 1f), Vector3.down, 8f);
            });

            // ---- Harrow, 1987: Tomas is eight. He has his brother by the hand; then he hasn't.
            void Child(DeadWorker.Bones b) { Upright(b, 0f); b.all["Head"].localScale = Vector3.one * 1.32f; }
            // Tomas (stands facing +z, his brother is on his left and a little behind): he looks down at him.
            DeadWorker.Pose("F_BoyHolds", Body(), b =>
            {
                Child(b);
                b.Turn("Spine1", Quaternion.Euler(0f, -18f, 0f)); b.Turn("Neck", Quaternion.Euler(4f, -20f, 0f)); b.Turn("Head", Quaternion.Euler(6f, -24f, 0f));
                Vector3 h = b.all["Hips"].position, down = new Vector3(-0.1f, -1f, 0.1f);
                b.Reach("Left", new Vector3(h.x - 0.3f, 1.12f, h.z + 0.12f), new Vector3(-0.5f, 0f, -1f), down, Vector3.back, 0f);
                Curl(b, down, Vector3.back, 30f, 38f, 25f, 2f, "Left");
            });
            // Danny's own hand in it. He is four: the hand is up at his chest.
            DeadWorker.Pose("F_BoyReach", Body(), b =>
            {
                Upright(b, 0f);
                Vector3 eye = b.all["Head"].position + new Vector3(0f, 0.1f, 0.15f), along = new Vector3(0.1f, 0.12f, 1f);
                b.Reach("Right", eye + new Vector3(0.21f, -0.46f, 0.29f), new Vector3(0.6f, -1f, 0f), along, Vector3.left, 0f);
                Curl(b, along, Vector3.left, 28f, 35f, 22f, 2f);
            });
            // He has let go: he points at the drill and calls over his shoulder.
            DeadWorker.Pose("F_BoyStands", Body(), b =>
            {
                Child(b);
                b.Turn("Spine1", Quaternion.Euler(0f, 14f, 0f)); b.Turn("Neck", Quaternion.Euler(0f, 18f, 0f)); b.Turn("Head", Quaternion.Euler(-4f, 22f, 0f));
                Vector3 a = b.all["LeftArm"].position, out_ = new Vector3(-1f, 0.4f, 0.15f);
                b.Reach("Left", a + new Vector3(-0.44f, 0.2f, 0.12f), new Vector3(0f, -1f, -0.3f), out_, Vector3.down, 0f);
                Curl(b, out_, Vector3.down, 55f, 70f, 40f, 0f, "Left", 1); // all but the first finger
            });

            // ---- the crawler that answers the telephone: up on its knees at the desk
            void Kneel(DeadWorker.Bones b, float lean)
            {
                b.Aim("Hips", "Spine", new Vector3(0f, 1f, lean)); b.Aim("Spine", "Spine1", new Vector3(0f, 1f, lean * 1.3f)); b.Aim("Spine1", "Spine2", new Vector3(0f, 1f, lean * 1.6f));
                foreach ((string side, float s) in new[] { ("Left", -1f), ("Right", 1f) })
                {
                    b.Aim(side + "UpLeg", side + "Leg", new Vector3(s * 0.18f, -1f, 0.12f)); b.Aim(side + "Leg", side + "Foot", new Vector3(s * 0.05f, -0.12f, -1f)); b.Aim(side + "Foot", side + "ToeBase", new Vector3(0f, -0.35f, -1f));
                    b.Aim(side + "Arm", side + "ForeArm", new Vector3(s * 0.25f, -1f, 0.25f)); b.Aim(side + "ForeArm", side + "Hand", new Vector3(-s * 0.05f, -0.35f, 1f)); b.Aim(side + "Hand", side + "HandMiddle1", new Vector3(0f, -0.3f, 1f));
                }
            }
            DeadWorker.Pose("F_ListenerReach", Phase9MonsterBuilder.MakeStanding("Crawler"), b =>
            {
                Kneel(b, 0.25f);
                b.Aim("Neck", "Head", new Vector3(0f, 0.7f, 0.7f)); b.Aim("Head", "HeadTop_End", new Vector3(0.25f, 0.9f, 0.4f));
                b.Reach("Left", b.all["LeftArm"].position + new Vector3(0.06f, 0.09f, 0.46f), new Vector3(-1f, 0f, -0.2f), new Vector3(0.1f, -0.15f, 1f), Vector3.down, 14f);
            });
            Vector3 ear = Vector3.zero, line = new Vector3(0.12f, -0.72f, 0.68f).normalized;
            DeadWorker.Pose("F_ListenerPhone", Phase9MonsterBuilder.MakeStanding("Crawler"), b =>
            {
                Kneel(b, 0.12f);
                b.Aim("Neck", "Head", new Vector3(-0.1f, 0.85f, 0.4f)); b.Aim("Head", "HeadTop_End", new Vector3(-0.3f, 0.95f, 0.15f));
                ear = (b.all["Head"].position + b.all["HeadTop_End"].position) * 0.5f + new Vector3(-0.12f, -0.06f, 0.05f);
                Vector3 fingers = new Vector3(0.12f, 0.8f, 0.45f);
                b.Reach("Left", ear + new Vector3(-0.04f, -0.07f, -0.03f), new Vector3(-0.8f, -1f, 0.4f), fingers, Vector3.right, 0f);
                Curl(b, fingers, Vector3.right, 35f, 50f, 30f, 2f, "Left");
            }, (b, held) => Handset(held, ear, Quaternion.LookRotation(Vector3.Cross(line, Vector3.left), Vector3.left)));
            File.WriteAllText(stamp, Version.ToString());
        }

        /// <summary>One of the body's materials with another picture (Art/Textures/Phase28).</summary>
        private static Material Painted(Material like, string picture)
        {
            string path = $"Assets/_Project/Art/Materials/P28_{picture}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(like); AssetDatabase.CreateAsset(m, path); }
            m.CopyPropertiesFromMaterial(like);
            m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/_Project/Art/Textures/Phase28/{picture}.png"));
            EditorUtility.SetDirty(m);
            return m;
        }

        internal static GameObject Part(Transform p, PrimitiveType type, Vector3 at, Quaternion turn, Vector3 size, Material m)
        {
            GameObject go = K.Visual(type, p, Vector3.zero, Vector3.zero, size, m);
            go.transform.localPosition = at;
            go.transform.localRotation = turn;
            return go;
        }


        // ---- what Dan sees of himself on the ground: right, up and forward as his eyes have them
        private static readonly Vector3 SeenF = new Vector3(0.33f, 0.52f, 0.78f).normalized, SeenR = Vector3.Cross(Vector3.up, SeenF).normalized, SeenU = Vector3.Cross(SeenF, SeenR);
        private static readonly Vector3 EyeFromHead = new Vector3(0f, 0.13f, 0.08f);
        private static Vector3 Seen(float right, float up, float forward) => SeenR * right + SeenU * up + SeenF * forward;

        /// <summary>Bends the fingers of a hand towards the palm, joint by joint; the little finger most.</summary>
        private static void Curl(DeadWorker.Bones b, Vector3 fingers, Vector3 palm, float first, float second, float third, float more, string side = "Right", int from = 0)
        {
            Vector3 axis = Vector3.Cross(fingers, palm).normalized;
            string[] names = { "Index", "Middle", "Ring", "Pinky" };
            for (int f = from; f < 4; f++)
                for (int i = 1; i <= 3; i++)
                    if (b.all.ContainsKey(side + "Hand" + names[f] + i)) b.Turn(side + "Hand" + names[f] + i, Quaternion.AngleAxis((i == 1 ? first : i == 2 ? second : third) + more * f, axis));
        }

        /// <summary>The receiver of the office telephone: long in x, its two cups towards -y.</summary>
        internal static Transform Handset(Transform parent, Vector3 at, Quaternion turn)
        {
            Transform h = new GameObject("Handset").transform;
            h.SetParent(parent, false);
            h.localPosition = at;
            h.localRotation = turn;
            Material black = K.Lit("P28_Bakelite", new Color(0.03f, 0.03f, 0.03f), 0.1f, 0.75f);
            K.Visual(PrimitiveType.Cylinder, h, Vector3.zero, new Vector3(0f, 0f, 90f), new Vector3(0.028f, 0.09f, 0.028f), black);
            foreach (float x in new[] { -0.095f, 0.095f }) K.Visual(PrimitiveType.Cylinder, h, new Vector3(x, -0.018f, 0f), Vector3.zero, new Vector3(0.056f, 0.022f, 0.056f), black);
            return h;
        }

        /// <summary>Gauze round Hale's head and over both ears, with old blood come through, and a pair of glasses.</summary>
        private static void Bandages(Transform held, DeadWorker.Bones b)
        {
            string dir = ArtImporter.Output + "/F_Hale";
            Directory.CreateDirectory(dir);
            Material gauze = K.Lit("P28_Gauze4", new Color(1f, 1f, 1f), 0f, 0.08f), old = K.Lit("P28_BloodOld", new Color(0.3f, 0.13f, 0.075f), 0f, 0.1f), fresh = K.Lit("P28_BloodDark", new Color(0.17f, 0.03f, 0.02f), 0f, 0.2f);
            gauze.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Art/Textures/Phase28/Gauze.png"));
            foreach (Material m in new[] { gauze, old, fresh }) { m.SetFloat("_Cull", 0f); m.doubleSidedGI = true; EditorUtility.SetDirty(m); }
            Vector3 head = b.all["Head"].position, up = (b.all["HeadTop_End"].position - head).normalized, right = Vector3.right, ahead = Vector3.Cross(right, up).normalized;
            Vector3 Lean(float back, float side) => Quaternion.AngleAxis(-back, right) * Quaternion.AngleAxis(side, ahead) * up;
            using (var wrap = new HeadWrap(b.all["Hips"].root.gameObject, b.all["Head"].position - Vector3.up * 0.045f, Vector3.up))
            {
                Vector3 mid = head + up * 0.092f + ahead * 0.02f;
                // over the crown and under the chin, across the ears
                wrap.Turn(head + up * 0.06f + ahead * 0.004f, ahead + up * 0.26f, up, 0.042f, 0.003f);
                wrap.Turn(head + up * 0.06f + ahead * -0.004f, ahead + up * 0.18f + right * 0.04f, up, 0.042f, 0.0042f);
                // round the forehead, low at the back
                wrap.Turn(mid + up * 0.014f, Lean(14f, 3f), ahead, 0.044f, 0.0052f);
                wrap.Turn(mid + up * 0.026f, Lean(9f, -5f), ahead, 0.044f, 0.0064f);
                wrap.Turn(mid + up * 0.004f, Lean(18f, 6f), ahead, 0.042f, 0.0074f);
                wrap.Turn(mid + up * 0.02f, Lean(12f, -2f), ahead, 0.04f, 0.0084f);
                wrap.Finish("Gauze", held, gauze, dir + "/Gauze.asset");
                Vector3 c = mid + up * 0.02f, n = Lean(12f, -2f);
                wrap.Turn(c - n * 0.004f, n, ahead, 0.034f, 0.0112f, new Vector2(66f, 106f)); wrap.Turn(c, n, ahead, 0.028f, 0.0112f, new Vector2(-104f, -72f));
                wrap.Finish("BloodOld", held, old, dir + "/BloodOld.asset");
                wrap.Turn(c - n * 0.006f, n, ahead, 0.02f, 0.0122f, new Vector2(74f, 97f)); wrap.Turn(c, n, ahead, 0.015f, 0.0122f, new Vector2(-97f, -80f));
                wrap.Finish("BloodDark", held, fresh, dir + "/BloodDark.asset");
            }
            // ---- glasses: two round rims, a bridge, and the arms going under the gauze
            Vector3 eyes = head + up * 0.045f + ahead * 0.112f;
            void Rod(Vector3 p, Vector3 q, float thick) => Part(held, PrimitiveType.Cylinder, (p + q) * 0.5f, Quaternion.FromToRotation(Vector3.up, q - p), new Vector3(thick, Vector3.Distance(p, q) * 0.52f, thick), K.darkMat);
            foreach (float s in new[] { -1f, 1f })
            {
                Vector3 c = eyes + right * (s * 0.032f), last = c + right * 0.021f;
                for (int i = 1; i <= 20; i++) { float t = i * Mathf.PI / 10f; Vector3 p = c + right * (Mathf.Cos(t) * 0.021f) + up * (Mathf.Sin(t) * 0.019f); Rod(last, p, 0.0024f); last = p; }
                Rod(eyes + right * (s * 0.052f), head + up * 0.068f + ahead * 0.03f + right * (s * 0.078f), 0.0022f);
            }
            Rod(eyes - right * 0.012f + up * 0.004f, eyes + right * 0.012f + up * 0.004f, 0.0024f);
        }

        /// <summary>The body was made to be looked out of: its sockets are empty. Finds them and puts eyes in.</summary>
        private static void Eyes(GameObject body)
        {
            Transform head = body.GetComponentsInChildren<Transform>(true).First(t => t.name.EndsWith("Head"));
            Material white = K.Lit("P28_EyeWhite", new Color(0.62f, 0.58f, 0.53f), 0f, 0.8f), iris = K.Lit("P28_EyeIris", new Color(0.16f, 0.2f, 0.2f), 0f, 0.85f), pupil = K.Lit("P28_EyePupil", new Color(0.005f, 0.005f, 0.005f), 0f, 0.9f);
            var temp = new GameObject("Sockets") { hideFlags = HideFlags.HideAndDontSave };
            var skins = new List<MeshCollider>();
            foreach (SkinnedMeshRenderer skin in body.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var mesh = new Mesh();
                skin.BakeMesh(mesh, true);
                Matrix4x4 m = skin.transform.localToWorldMatrix;
                mesh.vertices = mesh.vertices.Select(v => m.MultiplyPoint3x4(v)).ToArray();
                var c = temp.AddComponent<MeshCollider>();
                c.sharedMesh = mesh;
                skins.Add(c);
            }
            float Depth(float x, float y)
            {
                float z = -9f;
                foreach (MeshCollider c in skins) if (c.Raycast(new Ray(new Vector3(x, y, head.position.z + 0.5f), Vector3.back), out RaycastHit hit, 0.6f)) z = Mathf.Max(z, hit.point.z);
                return z;
            }
            foreach (float s in new[] { -1f, 1f })
            {
                Vector2 sum = Vector2.zero;
                int found = 0;
                float near = head.position.z;
                for (float dx = 0.018f; dx < 0.05f; dx += 0.001f)
                    for (float dy = 0.015f; dy < 0.08f; dy += 0.001f)
                    {
                        float x = head.position.x + s * dx, y = head.position.y + dy, z = Depth(x, y), lids = Mathf.Min(Depth(x, y + 0.011f), Depth(x, y - 0.011f));
                        if (z > lids - 0.006f || lids < head.position.z + 0.04f) continue;
                        sum += new Vector2(x, y); found++; near += lids - head.position.z;
                    }
                if (found == 0) { Debug.LogError("[Phase 28] No eye socket found."); continue; }
                Vector2 mid = sum / found;
                Vector3 centre = new Vector3(mid.x, mid.y, head.position.z + (near - head.position.z) / found - 0.0125f);
                Debug.Log($"[Phase 28] Eye at {(centre - head.position) * 1000f} mm, {found} probes.");
                void Ball(string name, Vector3 at, Vector3 size, Material m)
                {
                    GameObject ball = K.Visual(PrimitiveType.Sphere, body.transform, Vector3.zero, Vector3.zero, size, m);
                    ball.name = name;
                    ball.transform.position = at;
                    ball.transform.rotation = Quaternion.identity;
                    ball.transform.SetParent(head, true);
                }
                Ball("Eye_White", centre, Vector3.one * 0.025f, white);
                Ball("Eye_Iris", centre + Vector3.forward * 0.0091f, new Vector3(0.0122f, 0.0122f, 0.0085f), iris);
                Ball("Eye_Pupil", centre + Vector3.forward * 0.0118f, new Vector3(0.0056f, 0.0056f, 0.0036f), pupil);
            }
            Object.DestroyImmediate(temp);
        }

        /// <summary>What says "doctor" from across the room: the skirt of the white coat, a stethoscope round the neck, a name badge and a pen.</summary>
        private static void Doctor(Transform held, DeadWorker.Bones b)
        {
            string dir = ArtImporter.Output + "/F_Hale";
            Vector3 neck = b.all["Neck"].position, chest = b.all["Spine2"].position, hips = b.all["Hips"].position;
            Material rubber = K.Lit("P28_Rubber", new Color(0.03f, 0.035f, 0.05f), 0f, 0.55f), steel = K.Lit("P28_Chrome", new Color(0.7f, 0.71f, 0.72f), 0.9f, 0.75f), coat = K.Lit("P28_CoatWhite", new Color(0.76f, 0.75f, 0.71f), 0f, 0.1f), card = K.Lit("P28_BadgeWhite", new Color(0.86f, 0.86f, 0.82f), 0f, 0.4f), blue = K.Lit("P28_BadgeBlue", new Color(0.05f, 0.16f, 0.4f), 0f, 0.4f);
            coat.SetFloat("_Cull", 0f); EditorUtility.SetDirty(coat);
            using (var wrap = new HeadWrap(b.all["Hips"].root.gameObject, b.all["Head"].position - Vector3.up * 0.045f, Vector3.up))
            {
                wrap.Skirt(hips, 0.4f);
                wrap.Finish("CoatSkirt", held, coat, dir + "/CoatSkirt.asset");

                Vector3 Front(float x, float y, float off, out Vector3 n) => (wrap.Meet(new Vector3(neck.x + x, y, neck.z + 0.6f), Vector3.back, 0.9f, out n) ?? new Vector3(neck.x + x, y, neck.z)) + n * off;
                // Down one side of the chest, round the back of the neck, down the other.
                var knots = new List<Vector3>();
                float top = neck.y - 0.02f;
                foreach (float k in new[] { 1f, 0.75f, 0.5f, 0.25f }) knots.Add(Front(Mathf.Lerp(-0.075f, -0.085f, k), top - 0.05f - 0.2f * k, 0.008f, out _));
                foreach (float a in new[] { -80f, -120f, -150f, 180f, 150f, 120f, 80f })
                {
                    Vector3 way = Quaternion.Euler(0f, a, 0f) * Vector3.forward, from = new Vector3(neck.x, top + 0.02f + 0.02f * Mathf.Cos((a - 180f) * Mathf.Deg2Rad), neck.z);
                    knots.Add((wrap.Meet(from + way * 0.3f, -way, 0.3f, out _) ?? from + way * 0.08f) + way * 0.009f);
                }
                foreach (float k in new[] { 0.25f, 0.5f, 0.75f, 1f }) knots.Add(Front(Mathf.Lerp(0.075f, 0.085f, k), top - 0.05f - 0.24f * k, 0.008f, out _));
                var path = new List<Vector3>();
                for (int i = 0; i < knots.Count - 1; i++)
                    for (int q = 0; q < 8; q++) path.Add(Spline(knots[Mathf.Max(i - 1, 0)], knots[i], knots[i + 1], knots[Mathf.Min(i + 2, knots.Count - 1)], q / 8f));
                path.Add(knots[knots.Count - 1]);
                wrap.Tube(path, 0.0055f);
                wrap.Finish("Stethoscope", held, rubber, dir + "/Stethoscope.asset");
                // the disc on one end, the two ear pieces on the other
                Vector3 end = Front(0.085f, top - 0.31f, 0.007f, out Vector3 flat);
                Part(held, PrimitiveType.Cylinder, end, Quaternion.FromToRotation(Vector3.up, flat), new Vector3(0.044f, 0.006f, 0.044f), steel);
                Part(held, PrimitiveType.Cylinder, end + flat * 0.005f, Quaternion.FromToRotation(Vector3.up, flat), new Vector3(0.036f, 0.003f, 0.036f), card);
                foreach (float s in new[] { -1f, 1f })
                {
                    Vector3 p = knots[0], q = Front(-0.085f + s * 0.022f, p.y - 0.09f, 0.008f, out _);
                    Part(held, PrimitiveType.Cylinder, (p + q) * 0.5f, Quaternion.FromToRotation(Vector3.up, q - p), new Vector3(0.006f, Vector3.Distance(p, q) * 0.5f, 0.006f), steel);
                    Part(held, PrimitiveType.Sphere, q, Quaternion.identity, Vector3.one * 0.013f, rubber);
                }
                // the badge, on the left breast (the right of the picture)
                Vector3 at = Front(-0.135f, top - 0.17f, 0.006f, out Vector3 face);
                Transform badge = new GameObject("Badge").transform;
                badge.SetParent(held, false);
                badge.SetPositionAndRotation(at, Quaternion.LookRotation(-face, Vector3.up));
                void Flat(Vector3 p, Vector3 s, Material m) => K.Visual(PrimitiveType.Cube, badge, p, Vector3.zero, s, m);
                Flat(Vector3.zero, new Vector3(0.078f, 0.05f, 0.003f), card);
                Flat(new Vector3(0f, 0.0165f, -0.0012f), new Vector3(0.078f, 0.017f, 0.0025f), blue);
                Flat(new Vector3(0f, 0.029f, 0f), new Vector3(0.014f, 0.012f, 0.006f), steel);
                K.WorldText("Name", badge, badge.TransformPoint(new Vector3(0f, -0.007f, -0.0026f)), badge.rotation, 0.00024f, 48, new Color(0.05f, 0.05f, 0.07f)).text = "DR. HALE";
                Vector3 pocket = Front(0.14f, top - 0.16f, 0.006f, out _);
                Part(held, PrimitiveType.Cylinder, pocket, Quaternion.Euler(0f, 0f, 4f), new Vector3(0.008f, 0.03f, 0.008f), blue);
            }
        }

        private static Vector3 Spline(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float t) => 0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * (t * t) + (3f * b - a - 3f * c + d) * (t * t * t));

        private static void Waking(System.Func<string, string, GameObject> body, System.Action<DeadWorker.Bones> onBack)
        {
            // An open hand, held up against the sky: the arm comes from below, the wrist is straight.
            DeadWorker.Pose("F_DanHand", body("Skin_Dan", null), b =>
            {
                onBack(b);
                Vector3 eye = b.all["Head"].position + EyeFromHead, fingers = Seen(-0.2f, 0.95f, 0.12f), palm = Seen(0.1f, 0.1f, -1f);
                b.Reach("Right", eye + Seen(0.03f, -0.07f, 0.42f), Seen(0.5f, -0.9f, 0f), fingers, palm, 0f);
                Curl(b, fingers, palm, 5f, 12f, 8f, 4f);
            });
            // The radio lies in the palm: the fingers come round its left edge, the thumb lies on the right one.
            Vector3 at = Vector3.zero, top = Seen(0.2f, 0.98f, 0f);
            DeadWorker.Pose("F_DanRadio", body("Skin_Dan", null), b =>
            {
                onBack(b);
                Vector3 eye = b.all["Head"].position + EyeFromHead, fingers = Seen(-0.93f, 0.34f, 0f), palm = Seen(0f, 0f, -1f);
                b.Reach("Right", eye + Seen(0.07f, -0.1f, 0.36f), Seen(1f, -0.4f, 0f), fingers, palm, 0f);
                Curl(b, fingers, palm, 72f, 60f, 42f, 1f);
                b.Aim("RightHandThumb1", "RightHandThumb2", Seen(0.55f, 0.35f, -0.75f)); b.Aim("RightHandThumb2", "RightHandThumb3", Seen(-0.1f, 0.7f, -0.6f)); b.Aim("RightHandThumb3", "RightHandThumb4", Seen(-0.75f, 0.6f, -0.05f));
                at = b.all["RightHandMiddle1"].position + Seen(0.05f, 0.014f, -0.036f);
            }, (b, held) => Radio(held, at, Quaternion.LookRotation(SeenF, top), true));
        }

        /// <summary>The two waking poses alone, through his eyes and from two sides (Temp/Photos).</summary>
        public static void WakingPhotos()
        {
            Make(true);
            foreach (string name in new[] { "F_DanHand", "F_DanRadio" })
                foreach ((string view, Vector3 from, float fov) in new[] { ("eyes", Vector3.zero, 56f), ("near", Seen(0f, 0f, 0.12f), 40f), ("side", Seen(-0.5f, 0.1f, 0.2f), 50f), ("behind", Seen(0.1f, 0.3f, 0.95f), 50f) })
                    using (var stage = new ModelPhotos.Stage(700, 500))
                    {
                        var go = (GameObject)PrefabUtility.InstantiatePrefab(ArtImporter.Prefab(name), stage.Scene);
                        Vector3 eye = go.GetComponentsInChildren<Transform>().First(t => t.name == "At_Head").position + EyeFromHead;
                        stage.Camera.transform.position = eye + from;
                        stage.Camera.transform.rotation = Quaternion.LookRotation(view == "eyes" || view == "near" ? SeenF : eye + Seen(0.05f, -0.08f, 0.38f) - (eye + from), SeenU);
                        stage.Camera.fieldOfView = fov;
                        stage.Save(name + "_" + view);
                    }
        }

        /// <summary>Tom's walkie-talkie. Its back is towards -z in its own space, with T. VARGA scratched into it.</summary>
        internal static Transform Radio(Transform parent, Vector3 at, Quaternion turn, bool closed)
        {
            Transform r = new GameObject("TomsRadio").transform;
            r.SetParent(parent, false);
            r.localPosition = at;
            r.localRotation = turn;
            Material shell = K.Lit("P28_Radio", new Color(0.13f, 0.14f, 0.11f), 0.1f, 0.35f), dark = K.darkMat;
            void Box(Vector3 p, Vector3 s, Material m, Vector3 euler = default) => K.Visual(PrimitiveType.Cube, r, p, euler, s, m);
            Box(Vector3.zero, new Vector3(0.068f, 0.17f, 0.034f), shell);
            Box(new Vector3(0f, 0.004f, 0.0015f), new Vector3(0.072f, 0.15f, 0.028f), shell);
            K.Visual(PrimitiveType.Cylinder, r, new Vector3(0.021f, 0.15f, 0f), Vector3.zero, new Vector3(0.011f, 0.066f, 0.011f), dark);
            K.Visual(PrimitiveType.Cylinder, r, new Vector3(-0.018f, 0.093f, 0f), Vector3.zero, new Vector3(0.017f, 0.009f, 0.017f), dark);
            for (int i = 0; i < 6; i++) Box(new Vector3(0f, 0.045f - i * 0.009f, 0.0175f), new Vector3(0.042f, 0.0035f, 0.002f), dark);
            Box(new Vector3(0.036f, 0.03f, 0f), new Vector3(0.005f, 0.045f, 0.016f), dark);
            Box(new Vector3(-0.022f, 0.072f, 0.0175f), new Vector3(0.006f, 0.006f, 0.003f), K.greenGlow);
            // the back
            if (closed)
            {
                Box(new Vector3(0f, -0.03f, -0.0175f), new Vector3(0.056f, 0.088f, 0.002f), K.Lit("P28_RadioLid", new Color(0.17f, 0.18f, 0.145f), 0.15f, 0.4f));
                K.WorldText("Scratched", r, r.TransformPoint(new Vector3(0f, 0.064f, -0.0182f)), r.rotation, 0.00036f, 40, new Color(0.72f, 0.72f, 0.62f)).text = "T. VARGA";
            }
            else
            {
                Box(new Vector3(0f, -0.03f, -0.0172f), new Vector3(0.056f, 0.088f, 0.002f), dark);
                Material dust = K.Glow("P28_Dust", new Color(0.12f, 0.75f, 0.28f));
                var random = new System.Random(5);
                for (int i = 0; i < 46; i++)
                {
                    float x = (float)random.NextDouble() - 0.5f, y = (float)random.NextDouble();
                    K.Visual(PrimitiveType.Sphere, r, new Vector3(x * 0.048f, -0.071f + 0.062f * y * y, -0.0186f), Vector3.zero, Vector3.one * (0.002f + 0.004f * (float)random.NextDouble()), dust);
                }
            }
            foreach (Transform t in r.GetComponentsInChildren<Transform>()) t.gameObject.isStatic = false;
            return r;
        }

        // ============================================================================ looking at them

        public static void HalePhotos()
        {
            Make(true);
            foreach ((string view, Vector3 from, Vector3 to, float fov) in new[] { ("face", new Vector3(0.1f, 0.1f, 0.62f), new Vector3(0f, 0.04f, 0f), 34f), ("side", new Vector3(-0.6f, 0.12f, 0.15f), new Vector3(0f, 0.04f, 0f), 34f), ("back", new Vector3(0.3f, 0.35f, -0.6f), new Vector3(0f, 0.04f, 0f), 34f), ("chest", new Vector3(0f, 0.05f, 1f), new Vector3(0f, -0.17f, 0f), 38f), ("whole", new Vector3(1.1f, 0.4f, 1.6f), new Vector3(0f, -0.4f, 0.2f), 42f) })
                using (var stage = new ModelPhotos.Stage(640, 520))
                {
                    var go = (GameObject)PrefabUtility.InstantiatePrefab(ArtImporter.Prefab("F_Hale"), stage.Scene);
                    Vector3 head = go.GetComponentsInChildren<Transform>().First(t => t.name == "At_Head").position;
                    stage.Camera.transform.position = head + from;
                    stage.Camera.transform.LookAt(head + to);
                    stage.Camera.fieldOfView = fov;
                    stage.Save("F_Hale_" + view);
                }
        }

        public static void Photos()
        {
            Make(true);
            void Shoot(string name, Vector3 eye, Vector3 at, float fov, string label)
            {
                using (var stage = new ModelPhotos.Stage(480, 360))
                {
                    var go = (GameObject)PrefabUtility.InstantiatePrefab(ArtImporter.Prefab(name), stage.Scene);
                    Vector3 head = go.transform.Find("At_Head").localPosition;
                    if (label == "eye") { eye += head; at += head; }
                    stage.Camera.transform.position = eye;
                    stage.Camera.transform.LookAt(at);
                    stage.Camera.fieldOfView = fov;
                    stage.Save(name + "_" + label);
                }
            }
            Shoot("F_DanHand", new Vector3(0f, 0.12f, 0.06f), new Vector3(0.05f, 0.45f, 0.5f), 60f, "eye"); Shoot("F_DanRadio", new Vector3(0f, 0.12f, 0.06f), new Vector3(0.05f, 0.45f, 0.5f), 60f, "eye");
            Shoot("F_TomPlate", new Vector3(-0.9f, 0.5f, 0.9f), new Vector3(-0.3f, 0.2f, 0f), 40f, "eye"); Shoot("F_Hale", new Vector3(0.25f, 0.12f, 0.75f), new Vector3(0f, -0.05f, 0f), 40f, "eye");
            Shoot("F_DanPlate", new Vector3(0f, 0.08f, 0.14f), new Vector3(0.1f, -0.2f, 0.6f), 55f, "eye"); Shoot("F_DanLying", new Vector3(1.6f, 1.1f, 0f), new Vector3(0f, 0.2f, -0.1f), 45f, "side");
            foreach (string n in new[] { "F_TomPlate", "F_TomLetGo", "F_Hale", "F_HandsUp", "F_Standing", "F_SoldierAim", "F_Medic", "F_BoyHolds", "F_BoyStands", "F_DanPlate", "F_DanRadio" })
            {
                float h = n.StartsWith("F_Tom") || n == "F_DanRadio" ? 0.5f : 0.95f;
                Shoot(n, new Vector3(0.9f, h + 0.5f, 2.3f), new Vector3(0f, h, 0.1f), 46f, "front");
            }
        }
    }
}

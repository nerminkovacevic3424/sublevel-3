using System.Collections.Generic;
using System.Linq;
using HorrorGame.AI;
using HorrorGame.Core;
using HorrorGame.Environment;
using HorrorGame.Events;
using HorrorGame.Interaction;
using HorrorGame.Items;
using HorrorGame.Player;
using HorrorGame.Story;
using HorrorGame.UI;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.UI;
using K = HorrorGame.EditorTools.Phase11LevelBuilder;
using P = HorrorGame.EditorTools.Phase12StoryBuilder;
using P6 = HorrorGame.EditorTools.Phase6GameLoopBuilder;
using Kit = HorrorGame.EditorTools.Phase25Kit;
using Scenes = HorrorGame.EditorTools.Phase28Scenes;

namespace HorrorGame.EditorTools
{
    /// <summary>
    /// Where the new script happens (phase 28): the things that are only there during a scene, what starts each scene, bed 17,
    /// Dr. Hale, the three override plates, Tom's room and the ways the story can end. What is seen and said is in Phase28Scenes.
    /// </summary>
    internal static class Phase28Places
    {
        private const string RootName = "Phase28_Story";
        private static Transform root, stage;
        private static IntroSequence screen;
        private static StoryDirector director;
        private static readonly Dictionary<string, Cutscene> scenes = new Dictionary<string, Cutscene>();

        private static readonly Color Warm = new Color(1f, 0.72f, 0.42f), Cold = new Color(0.8f, 0.9f, 1f), Sick = new Color(0.35f, 1f, 0.5f);

        internal static ObjectiveData[] Objectives() => new[]
        {
            K.Objective("Obj_6b_FirstPlate", "Put your hand on the first override, beside the lower lift"), K.Objective("Obj_10c_SecondPlate", "Open the second override, at the core lift"),
            K.Objective("Obj_12b_Tom", "Go to Tom, behind the last door beside the Core"),
        };
        private static ObjectiveData O(string name) => AssetDatabase.LoadAssetAtPath<ObjectiveData>($"Assets/_Project/Settings/Objectives/{name}.asset");

        private const string Whole = "_Whole"; // the end of the name of a wall that has been cut up

        internal static int Place()
        {
            GameObject old = GameObject.Find(RootName);
            if (old != null) Object.DestroyImmediate(old);
            // The cut walls went with it: put the whole ones back before cutting again.
            foreach (Transform t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include).Where(t => t.name.EndsWith(Whole)))
            {
                t.name = t.name.Substring(0, t.name.Length - Whole.Length);
                t.gameObject.SetActive(true);
            }
            root = new GameObject(RootName).transform;
            stage = new GameObject("Stage").transform;
            stage.SetParent(root, false);
            Phase21Scares.root = stage;
            screen = Object.FindAnyObjectByType<IntroSequence>(FindObjectsInactive.Include);
            director = Object.FindAnyObjectByType<StoryDirector>(FindObjectsInactive.Include);
            scenes.Clear();
            Scenes.props.Clear();
            ObjectiveData[] mine = Objectives();
            Phase17LevelBuilder.InsertObjective(mine[0], "Obj_7_LowerLift");
            Phase17LevelBuilder.InsertObjective(mine[1], "Obj_11_Lift3");
            Phase17LevelBuilder.InsertObjective(mine[2], "Obj_13_Call");
            Forest();
            Office();
            Ward();
            FirstPlate(mine[0]);
            SecondPlate(mine[1]);
            KrallsGoodbye();
            LastRoom(mine[2]);
            OpeningAndEnds();
            WardenSpeaks();
            Humming();
            Cell();
            Debug.Log($"[Phase 28] {scenes.Count} scenes, {Scenes.props.Count} things for them.");
            return scenes.Count;
        }

        // ============================================================================ helpers

        // The scene has been opened again since the Ward was built, so these are looked up.
        private static WardIntake Intake => Object.FindAnyObjectByType<WardIntake>(FindObjectsInactive.Include);
        private static EnemyBrain Krall => Object.FindObjectsByType<EnemyBrain>(FindObjectsInactive.Include).First(b => b.name == "Warden_Ward");

        /// <summary>Something that is only there while a scene shows it.</summary>
        private static Transform Prop(string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(stage, false);
            go.SetActive(false);
            Scenes.props[name] = go;
            return go.transform;
        }

        private static Transform Person(Transform parent, string model, Vector3 at, float yaw, float scale = 1f)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(ArtImporter.Prefab(model), parent);
            go.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
            go.transform.localScale = Vector3.one * scale;
            return go.transform;
        }

        /// <summary>Moves somebody so that one of the marked bones is exactly there.</summary>
        private static Transform Align(Transform who, string bone, Vector3 at, bool onFloor = false)
        {
            Vector3 way = at - who.Find("At_" + bone).position;
            if (onFloor) { Debug.Log($"[Phase 28] {who.name}: the hand is {way.y:0.00} m too low."); way.y = at.y > 0f ? -who.position.y : 0f; }
            who.position += way;
            return who;
        }

        /// <summary>The left palm on the outline of a plate. Measured on the skin itself: the hand lies on the steel, and never in it.</summary>
        private static void PalmOn(Transform who, Transform plate)
        {
            Align(who, "LeftHandMiddle1", plate.TransformPoint(HandAt));
            who.position += plate.forward * Gap(who, plate.TransformPoint(new Vector3(0f, 0f, 0.0635f)), plate.forward);
        }

        /// <summary>How far somebody has to move along "away" until the skin of their left hand just touches the plane.</summary>
        private static float Gap(Transform who, Vector3 on, Vector3 away)
        {
            Vector3 hand = who.Find("At_LeftHandMiddle1").position;
            float s = who.lossyScale.y;
            return -who.GetComponentsInChildren<MeshFilter>(true).SelectMany(f => f.sharedMesh.vertices.Select(v => f.transform.TransformPoint(v))).Where(v => (v - hand).sqrMagnitude < 0.02f * s * s).Min(v => Vector3.Dot(v - on, away)) + 0.001f;
        }

        /// <summary>The knuckle of the middle finger, in a plate's own space.</summary>
        private static readonly Vector3 HandAt = new Vector3(-0.012f, 0.022f, 0.1f);

        private static Light Glow(Transform parent, Vector3 at, Color c, float intensity, float range, bool shadows = false) => K.Lamp("SceneLight", parent, at, c, intensity, range, shadows, false, false);

        /// <summary>A monster that walks (or stands) while the shot is on.</summary>
        private static Transform Walker(string name, string monster, Vector3 from, Vector3 to, float speed, float yaw = 0f, float wait = 0f)
        {
            GameObject f = Phase21Scares.Figure(name, monster);
            Scenes.props[name] = f;
            f.transform.SetPositionAndRotation(from, Quaternion.Euler(0f, yaw, 0f));
            P6.Set(f.AddComponent<WalkingFigure>(), ("from", from), ("to", to), ("speed", speed), ("wait", wait));
            return f.transform;
        }

        private static Cutscene Scene(string name, IntroSequence.Shot[] shots, bool stayDark = false)
        {
            var go = new GameObject(name) { layer = 2 };
            go.transform.SetParent(root, false);
            var scene = go.AddComponent<Cutscene>();
            P6.Set(scene, ("screen", screen), ("stayDark", stayDark));
            Fill(scene, "shots", shots);
            scenes[name] = scene;
            return scene;
        }

        private static void Fill(Object target, string field, IntroSequence.Shot[] shots)
        {
            var so = new SerializedObject(target);
            SerializedProperty list = so.FindProperty(field);
            list.arraySize = shots.Length;
            for (int i = 0; i < shots.Length; i++) list.GetArrayElementAtIndex(i).boxedValue = shots[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Lines(Object target, string field, StoryLine[] lines)
        {
            var so = new SerializedObject(target);
            SerializedProperty list = so.FindProperty(field);
            list.arraySize = lines.Length;
            for (int i = 0; i < lines.Length; i++) list.GetArrayElementAtIndex(i).boxedValue = lines[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Box(Cutscene scene, Vector3 centre, Vector3 size)
        {
            var box = scene.gameObject.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.center = centre;
            box.size = size;
        }

        /// <summary>Something is said once the scene is over (see Phase21Story, StoryCue.Scene).</summary>
        private static void Announce(Cutscene scene) => UnityEventTools.AddStringPersistentListener(Kit.Event(scene, "onFinished"), director.SceneOver, scene.name);

        private static LiftRide Ride(string name) => Object.FindObjectsByType<LiftRide>(FindObjectsInactive.Include).First(r => r.name == name);

        /// <summary>Cuts an opening into every plain wall block that is in the way.</summary>
        private static void Carve(Transform into, Bounds hole)
        {
            Physics.SyncTransforms();
            foreach (Collider c in Physics.OverlapBox(hole.center, hole.extents - Vector3.one * 0.01f, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore))
            {
                Transform t = c.transform;
                if (!(c is BoxCollider) || !c.name.StartsWith("Wall_") || !c.TryGetComponent(out MeshRenderer look)) continue;
                Vector3 at = t.position, size = t.localScale;
                int along = size.x > size.z ? 0 : 2;
                Vector3 low = at - size * 0.5f, high = at + size * 0.5f;
                void Piece(float a0, float a1, float y0, float y1)
                {
                    if (a1 - a0 < 0.02f || y1 - y0 < 0.02f) return;
                    Vector3 p = at, s = size;
                    p[along] = (a0 + a1) * 0.5f; s[along] = a1 - a0;
                    p.y = (y0 + y1) * 0.5f; s.y = y1 - y0;
                    K.Block(t.name + "_Cut", into, p, s, look.sharedMaterial);
                }
                float l = Mathf.Max(low[along], hole.min[along]), r = Mathf.Min(high[along], hole.max[along]), b = Mathf.Max(low.y, hole.min.y), u = Mathf.Min(high.y, hole.max.y);
                Piece(low[along], l, low.y, high.y);
                Piece(r, high[along], low.y, high.y);
                Piece(l, r, low.y, b);
                Piece(l, r, u, high.y);
                t.name += Whole;
                t.gameObject.SetActive(false);
            }
        }

        /// <summary>The steel plate itself, with the mark of a hand. +z comes out of the wall.</summary>
        private static (Transform plate, Renderer mark) PlateModel(string name, Transform parent, Vector3 at, float yaw, bool lamp = true)
        {
            Transform p = new GameObject(name).transform;
            p.SetParent(parent, false);
            p.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
            Material steel = K.Lit("P28_PlateSteel", new Color(0.46f, 0.47f, 0.46f), 0.85f, 0.62f), frame = K.paintMat;
            K.Visual(PrimitiveType.Cube, p, new Vector3(0f, 0f, 0.02f), Vector3.zero, new Vector3(0.52f, 0.62f, 0.05f), frame);
            K.Visual(PrimitiveType.Cube, p, new Vector3(0f, -0.02f, 0.05f), Vector3.zero, new Vector3(0.36f, 0.4f, 0.02f), steel);
            foreach (float x in new[] { -0.22f, 0.22f }) foreach (float y in new[] { -0.27f, 0.27f }) K.Visual(PrimitiveType.Cylinder, p, new Vector3(x, y, 0.05f), new Vector3(90f, 0f, 0f), new Vector3(0.035f, 0.01f, 0.035f), K.darkMat);
            foreach (float x in new[] { -0.19f, 0.19f }) // the cables that feed it
                K.Visual(PrimitiveType.Cylinder, p, new Vector3(x, 0.85f, 0.02f), Vector3.zero, new Vector3(0.05f, 0.55f, 0.05f), K.pipeMat);
            var mark = new GameObject("Hand", typeof(MeshFilter), typeof(MeshRenderer));
            mark.transform.SetParent(p, false);
            mark.transform.localPosition = new Vector3(0f, -0.02f, 0.0625f);
            mark.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            mark.transform.localScale = new Vector3(0.235f, 0.285f, 1f);
            mark.GetComponent<MeshFilter>().sharedMesh = Quad();
            var r = mark.GetComponent<MeshRenderer>();
            r.sharedMaterial = HandMark(false);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (lamp) K.Lamp("PlateLamp", p, at + p.forward * 0.55f + Vector3.up * 0.25f, new Color(1f, 0.4f, 0.3f), 0.4f, 2f, false, false, false);
            return (p, r);
        }

        private static Mesh Quad() => Resources.GetBuiltinResource<Mesh>("Quad.fbx");

        /// <summary>An outline of a hand that glows: red while it is closed, white once it is open.</summary>
        private static Material HandMark(bool open)
        {
            const string dir = "Assets/_Project/Art/Textures/Phase28";
            string picture = dir + "/HandMark.png", path = $"Assets/_Project/Art/Materials/P28_HandMark_{(open ? "Open" : "Closed")}.mat";
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(picture);
            var importer = (TextureImporter)AssetImporter.GetAtPath(picture);
            if (!importer.alphaIsTransparency) { importer.alphaIsTransparency = true; importer.wrapMode = TextureWrapMode.Clamp; importer.SaveAndReimport(); }
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Unlit")); AssetDatabase.CreateAsset(m, path); }
            m.SetTexture("_BaseMap", tex);
            m.SetColor("_BaseColor", open ? new Color(1.1f, 1.5f, 1.2f, 1f) : new Color(1.5f, 0.35f, 0.2f, 1f));
            m.SetFloat("_AlphaClip", 1f);
            m.SetFloat("_Cutoff", 0.4f);
            m.EnableKeyword("_ALPHATEST_ON");
            m.renderQueue = 2450;
            EditorUtility.SetDirty(m);
            return m;
        }

        private static OverridePlate Plate(string name, Vector3 at, float yaw, Cutscene scene, ObjectiveData completes, ObjectiveData needs, ItemData key, string locked)
        {
            (Transform t, Renderer mark) = PlateModel(name, root, at, yaw);
            var box = t.gameObject.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, 0f, 0.08f);
            box.size = new Vector3(0.56f, 0.66f, 0.18f);
            var plate = t.gameObject.AddComponent<OverridePlate>();
            GameObject cover = null;
            if (key != null)
            {
                cover = new GameObject("Cover");
                cover.transform.SetParent(t, false);
                K.Visual(PrimitiveType.Cube, cover.transform, new Vector3(0f, 0f, 0.1f), Vector3.zero, new Vector3(0.44f, 0.5f, 0.02f), K.Lit("P28_Brass", new Color(0.55f, 0.42f, 0.18f), 0.9f, 0.5f));
                K.Visual(PrimitiveType.Cylinder, cover.transform, new Vector3(0.16f, 0f, 0.115f), new Vector3(90f, 0f, 0f), new Vector3(0.05f, 0.012f, 0.05f), K.darkMat);
            }
            P6.Set(plate, ("prompt", "Put your hand on the plate"), ("scene", scene), ("mark", mark), ("markOpen", HandMark(true)), ("needs", needs), ("key", key), ("locked", locked), ("cover", cover));
            P.Completer(t.gameObject, Kit.Event(plate, "onOpened"), completes);
            K.Sign(root, "OVERRIDE", at + Vector3.down * 0.43f + t.forward * 0.02f, yaw + 180f, 22, new Color(1f, 0.55f, 0.4f));
            return plate;
        }

        // ============================================================================ 2, 3, 14: the forest

        private static void Forest()
        {
            Vector3 eye = Scenes.F(-18.3f, 0.34f, 3.62f);
            Transform hand = Prop("Waking_Hand"), radio = Prop("Waking_Radio");
            Align(Person(hand, "F_DanHand", eye, 0f), "Head", eye + new Vector3(0f, -0.13f, -0.08f));
            Align(Person(radio, "F_DanRadio", eye, 0f), "Head", eye + new Vector3(0f, -0.13f, -0.08f));
            foreach (Transform t in new[] { hand, radio }) Glow(t, eye + new Vector3(-0.35f, 0.5f, -0.1f), Cold, 0.55f, 1.6f);

            // ---- the roadblock: a miner walks into the searchlight with his hands up
            Vector3 miner = Scenes.F(24.2f, 0f, 46.6f);
            Transform up = Prop("Road_Miner"), still = Prop("Road_MinerStill"), dead = Prop("Road_MinerDead"), army = Prop("Road_Soldiers"), light = Prop("Road_Light");
            Person(up, "F_HandsUp", Ground(miner), 88f);
            Person(still, "F_Standing", Ground(miner), 88f);
            Person(dead, "F_ShotLying", Ground(miner), 250f); // still a man: only the dead lying about are changed
            Person(army, "F_SoldierAim", Ground(Scenes.F(26.7f, 0f, 46.7f)), 270f);
            Person(army, "F_SoldierAim", Ground(Scenes.F(26.5f, 0f, 44.9f)), 285f);
            Light spot = new GameObject("Spot").AddComponent<Light>();
            spot.transform.SetParent(light, false);
            spot.transform.position = Scenes.F(30.6f, 4f, 47.2f);
            spot.transform.LookAt(miner + Vector3.up);
            spot.type = LightType.Spot; spot.color = Cold; spot.intensity = 700f; spot.range = 30f; spot.spotAngle = 24f; spot.innerSpotAngle = 14f; spot.shadows = LightShadows.Soft;
            Glow(light, Scenes.F(25.4f, 2.6f, 48.2f), Cold, 3f, 7f);
            Cutscene road = Scene("Scene_Roadblock", Scenes.Roadblock());
            P6.Set(road, ("needs", O("Obj_0b_Gun")));
            Box(road, Scenes.F(3f, 1.5f, 54.4f), new Vector3(18f, 4f, 1.6f));   // on the way to the hut
            Box(road, Scenes.F(13.5f, 1.5f, 46f), new Vector3(1.6f, 4f, 16f)); // on the way to the searchlight
            Announce(road);

            // ---- dawn, in the same leaves
            Transform dawn = Prop("Dawn"), dan = Prop("Dawn_Dan"), medic = Prop("Dawn_Medic");
            dawn.gameObject.AddComponent<SkyMood>();
            Light sky = new GameObject("Sky").AddComponent<Light>();
            sky.transform.SetParent(dawn, false);
            sky.transform.rotation = Quaternion.Euler(14f, 235f, 0f);
            sky.type = LightType.Directional; sky.color = new Color(1f, 0.74f, 0.55f); sky.intensity = 2.6f; sky.shadows = LightShadows.Soft;
            Light air = new GameObject("Air").AddComponent<Light>();
            air.transform.SetParent(dawn, false);
            air.transform.rotation = Quaternion.Euler(70f, 40f, 0f);
            air.type = LightType.Directional; air.color = new Color(0.55f, 0.66f, 0.85f); air.intensity = 0.7f;
            Align(Person(dan, "F_DanLying", eye, 0f), "Head", Ground(eye) + new Vector3(0f, 0.16f, -0.15f));
            Person(medic, "F_Medic", Ground(eye + new Vector3(0.55f, 0f, 0.75f)), 215f);
            Person(medic, "F_SoldierAim", Ground(eye + new Vector3(-2.6f, 0f, 3.4f)), 150f);
        }

        private static Vector3 Ground(Vector3 at)
        {
            Physics.SyncTransforms();
            RaycastHit[] hits = Physics.RaycastAll(new Vector3(at.x, 8f, at.z), Vector3.down, 12f, ~0, QueryTriggerInteraction.Ignore);
            foreach (RaycastHit h in hits.OrderBy(h => h.point.y)) return h.point;
            return new Vector3(at.x, 0f, at.z);
        }

        // ============================================================================ 5: the telephone

        private static void Office()
        {
            Vector3 phone = Scenes.Phone;
            Transform t = new GameObject("Telephone").transform;
            t.SetParent(root, false);
            t.SetPositionAndRotation(phone, Quaternion.Euler(0f, 190f, 0f));
            Material black = K.Lit("P28_Bakelite", new Color(0.03f, 0.03f, 0.03f), 0.1f, 0.75f);
            K.Visual(PrimitiveType.Cube, t, new Vector3(0f, 0.035f, 0f), Vector3.zero, new Vector3(0.2f, 0.07f, 0.17f), black);
            K.Visual(PrimitiveType.Cube, t, new Vector3(0f, 0.075f, -0.02f), new Vector3(-18f, 0f, 0f), new Vector3(0.15f, 0.05f, 0.12f), black);
            K.Visual(PrimitiveType.Cylinder, t, new Vector3(0f, 0.085f, 0.05f), new Vector3(35f, 0f, 0f), new Vector3(0.095f, 0.006f, 0.095f), K.Lit("P28_Dial", new Color(0.6f, 0.58f, 0.5f), 0.2f, 0.5f));
            var resting = new GameObject("Resting").transform;
            resting.SetParent(t, false);
            Phase28Figures.Handset(resting, new Vector3(0f, 0.125f, 0f), Quaternion.identity);
            // It gets up on its knees, takes the receiver, and holds it to its ear.
            Transform reaches = Prop("Office_Reaches"), listens = Prop("Office_Listens");
            Align(Person(reaches, "F_ListenerReach", phone, 0f), "LeftHandMiddle1", phone + new Vector3(0f, 0.16f, -0.02f), true);
            Transform crawler = Person(listens, "F_ListenerPhone", reaches.GetChild(0).position, 0f);
            foreach (Transform c in new[] { reaches, listens }) Glow(c, phone + new Vector3(-0.75f, 0.75f, -0.9f), Warm, 1.2f, 2.6f);
            Transform held = crawler.GetComponentsInChildren<Transform>().First(h => h.name == "Handset");
            Vector3 a0 = phone + new Vector3(-0.09f, 0.04f, 0f), a1 = held.TransformPoint(new Vector3(0.1f, -0.01f, 0f)), last = a0;
            for (int i = 1; i <= 16; i++) // the cord
            {
                float k = i / 16f;
                Vector3 p = Vector3.Lerp(a0, a1, k) + Vector3.down * (Mathf.Sin(k * Mathf.PI) * 0.05f);
                GameObject bit = K.Visual(PrimitiveType.Cylinder, listens, Vector3.zero, Vector3.zero, new Vector3(0.008f, Vector3.Distance(p, last) * 0.55f, 0.008f), black);
                bit.transform.SetPositionAndRotation((p + last) * 0.5f, Quaternion.FromToRotation(Vector3.up, p - last));
                last = p;
            }
            P6.SetArray(listens.gameObject.AddComponent<HideWhile>(), "things", new Object[] { resting.gameObject });
            Transform moving = Walker("Office_Crawler", "Crawler", Scenes.CrawlerFrom, Scenes.CrawlerTo, 0.75f, 0f, 0.4f);
            foreach (Transform c in new[] { moving }) Glow(c, phone + new Vector3(-0.7f, 0.9f, -0.5f), Warm, 1.1f, 3.4f);
            Cutscene scene = Scene("Scene_Listener", Scenes.Listener());
            Box(scene, Scenes.At(3, 3.4f, 1.2f, 4f), new Vector3(2.6f, 2.4f, 2.6f));
            Announce(scene);
        }

        // ============================================================================ 6, 7, 8: the Ward

        private static void Ward()
        {
            K.OX = Phase25Ward.OX;
            // ---- bed 17: a child's blanket, a card, and a sheet folded back every morning since 1987
            Transform bed = new GameObject("Bed17").transform;
            bed.SetParent(root, false);
            Blanket("Blanket17", bed, false);
            K.Sign(bed, "17", Scenes.W(-11.3f, 1.62f, 33.93f), 0f, 40, new Color(0.75f, 0.74f, 0.66f));
            // his file, on a clipboard over the foot of the bed
            Transform card = new GameObject("Card17").transform;
            card.SetParent(root, false);
            Vector3 rail = FootRail(Scenes.W(-11.3f, 0f, 33f)); // it leans on the rail, facing whoever lies there
            Quaternion lean = Quaternion.Euler(12f, 180f, 0f);
            card.SetPositionAndRotation(rail + lean * new Vector3(0f, 0.09f, -0.028f), lean);
            Material board = K.Lit("Ward_Board", new Color(0.23f, 0.14f, 0.08f), 0f, 0.3f), steel = K.Lit("Ward_Clip", new Color(0.55f, 0.55f, 0.56f), 0.9f, 0.6f);
            Part("Board", PrimitiveType.Cube, card, new Vector3(0f, 0f, 0.006f), Vector3.zero, new Vector3(0.27f, 0.37f, 0.008f), board);
            for (int i = 0; i < 3; i++) Part("Sheet", PrimitiveType.Quad, card, new Vector3(0.002f * i, -0.012f, 0.001f - i * 0.0012f), new Vector3(0f, 0f, (2 - i) * 1.4f), new Vector3(0.24f, 0.333f, 1f), i == 2 ? Page("File_Form") : K.paperMat);
            Part("Clip", PrimitiveType.Cube, card, new Vector3(0f, 0.166f, -0.005f), Vector3.zero, new Vector3(0.1f, 0.03f, 0.014f), steel);
            var cardBox = card.gameObject.AddComponent<BoxCollider>();
            cardBox.size = new Vector3(0.3f, 0.4f, 0.12f);
            P6.Set(card.gameObject.AddComponent<NotePickup>(), ("prompt", "Read the patient file"), ("note", Phase25Story.N("Note_W_Card")), ("pickupClip", SoundBuilder.Load("Items/Paper")));
            Phase15PolishBuilder.LabelNote(card);

            // ---- the Warden on his round, seen through a hatch
            Transform tucked = Prop("Bed_Tucked");
            Blanket("BlanketTucked", tucked, true);
            Glow(tucked, Scenes.W(-10.2f, 2.2f, 32.2f), Warm, 1.6f, 4.5f);
            Transform bedRadio = Prop("Bed_Radio");
            Glow(bedRadio, Scenes.Card + new Vector3(0.2f, 0.25f, 0.5f), Warm, 0.5f, 1.4f);
            Transform hatch = Prop("Ward_Hatch");
            foreach ((float y, float h) in new[] { (1.98f, 0.7f), (1.08f, 0.7f) }) K.Visual(PrimitiveType.Cube, hatch, Scenes.W(-3.75f, y, 20.6f), Vector3.zero, new Vector3(0.04f, h, 2.4f), K.darkMat);
            foreach (float z in new[] { 20.05f, 21.15f }) K.Visual(PrimitiveType.Cube, hatch, Scenes.W(-3.75f, 1.55f, z), Vector3.zero, new Vector3(0.05f, 1f, 0.42f), K.darkMat);
            foreach (float z in new[] { 20.42f, 20.6f, 20.78f }) K.Visual(PrimitiveType.Cylinder, hatch, Scenes.W(-3.75f, 1.55f, z), Vector3.zero, new Vector3(0.016f, 0.2f, 0.016f), K.rustMat);
            Transform walks = Walker("Ward_KrallWalks", "Warden", Scenes.W(-8.6f, 0f, 22.7f), Scenes.W(-8.4f, 0f, 19.4f), 0.75f);
            Transform bends = Walker("Ward_KrallBed", "Warden", Scenes.W(-8.7f, 0f, 17.4f), Scenes.W(-8.7f, 0f, 17.4f), 0f, 270f);
            Transform turns = Walker("Ward_KrallTurns", "Warden", Scenes.W(-7.9f, 0f, 21f), Scenes.W(-7.9f, 0f, 21f), 0f, 95f);
            foreach (Transform k in new[] { walks, bends, turns }) { Glow(k, Scenes.W(-7f, 2.6f, 18.6f), Warm, 3f, 8f); Glow(k, Scenes.W(-9.4f, 2.5f, 21.6f), Cold, 2.2f, 6f); }
            Transform corridor = Walker("Ward_KrallCorridor", "Warden", Scenes.W(0f, 0f, 14f), Scenes.W(0f, 0f, 24f), 1.2f);
            Glow(corridor, Scenes.W(0f, 2.6f, 20f), Warm, 3f, 9f);
            Transform sits = Walker("Bed_Krall", "Warden", Scenes.W(-9.9f, 0f, 31.55f), Scenes.W(-9.9f, 0f, 31.55f), 0f, 330f);
            Glow(sits, Scenes.W(-10.6f, 2.4f, 32.3f), Warm, 2.4f, 5f);

            Cutscene crash = Scene("Scene_LiftCrash", Scenes.Seventeen());
            UnityEventTools.AddPersistentListener(Kit.Event(crash, "onFinished"), Intake.LockUp);
            P6.Set(Ride("LiftRide_2to3"), ("crash", crash), ("crashClip", HorrorSounds.Clip("Lift_Crash")));

            Cutscene meets = Scene("Scene_Warden", Scenes.Meeting());
            Box(meets, Scenes.W(-3f, 1.2f, 29f), new Vector3(1.6f, 2.4f, 2f));
            P6.Set(meets, ("needs", O("Obj_7b_Cell")));
            UnityEventTools.AddBoolPersistentListener(Kit.Event(meets, "onFinished"), Krall.gameObject.SetActive, true);

            // ---- the first time he would have killed the player: he puts them to bed
            Cutscene lights = Scene("Scene_Tucked", Scenes.Tucked());
            var keeper = new GameObject("TuckedIn").AddComponent<TuckedIn>();
            keeper.transform.SetParent(root, false);
            Transform floor = (Transform)new SerializedObject(Intake).FindProperty("cell").objectReferenceValue, away = K.Node("WardenGoesOn", root, Scenes.W(0f, 0f, 4f));
            P6.Set(keeper, ("warden", Krall), ("scene", lights), ("bed", floor), ("elsewhere", away), ("cell", Object.FindObjectsByType<DialLock>(FindObjectsInactive.Include).First(d => d.name == "Puzzle_CellLock")));
            P6.SetArray(keeper, "chases", Object.FindObjectsByType<ChaseRun>(FindObjectsInactive.Include).Where(c => c.name.StartsWith("Chase_Ward")).Cast<Object>().ToArray());
            UnityEventTools.AddPersistentListener(Kit.Event(lights, "onFinished"), keeper.PutToBed);

            // ---- Dr. Hale, at the desk
            Transform hale = Person(root, "F_Hale", Scenes.W(8f, 0f, 4.42f), 0f);
            hale.name = "DrHale";
            Vector3 seat = hale.Find("At_RightHand").position;
            Physics.SyncTransforms();
            Vector3 desk = Physics.Raycast(new Vector3(seat.x, 1.6f, 5.05f), Vector3.down, out RaycastHit top, 1.5f, ~0, QueryTriggerInteraction.Ignore) ? top.point : new Vector3(seat.x, 0.78f, 5.05f);
            Transform book = new GameObject("Notebook").transform;
            book.SetParent(root, false);
            book.SetPositionAndRotation(new Vector3(240f + 8.02f, desk.y + 0.008f, 5.02f), Quaternion.Euler(0f, 3f, 0f));
            foreach (float x in new[] { -0.1f, 0.1f }) K.Visual(PrimitiveType.Cube, book, new Vector3(x, 0f, 0f), new Vector3(0f, 0f, x * 25f), new Vector3(0.196f, 0.012f, 0.28f), K.paperMat);
            for (int i = 0; i < 9; i++) K.Visual(PrimitiveType.Cube, book, new Vector3(-0.1f, 0.0075f, 0.11f - i * 0.024f), new Vector3(0f, 0f, -2.5f), new Vector3(0.15f - 0.03f * (i % 3), 0.0008f, 0.003f), K.darkMat);
            var body = hale.gameObject.AddComponent<CapsuleCollider>();
            body.center = new Vector3(0f, 0.75f, 0f); body.radius = 0.32f; body.height = 1.5f;
            var talk = hale.gameObject.AddComponent<HaleTalk>();
            P6.Set(talk, ("prompt", "Hold out the notebook to Dr. Hale"), ("pen", Kit.Speaker(hale.gameObject, 8f)));
            P6.SetArray(talk, "scratches", new Object[] { HorrorSounds.Clip("Pen") });
            var so = new SerializedObject(talk);
            SerializedProperty pages = so.FindProperty("pages");
            pages.arraySize = Scenes.HalePages.Length;
            for (int i = 0; i < Scenes.HalePages.Length; i++) pages.GetArrayElementAtIndex(i).stringValue = Scenes.HalePages[i];
            so.ApplyModifiedPropertiesWithoutUndo();
            Kit.Lamp(root, 7.3f, 5.6f, Warm, 1.5f, 3.6f, false, false, 1.35f, false);
            Transform opened = Prop("Hale_Radio");
            Phase28Figures.Radio(opened, new Vector3(240f + 7.86f, desk.y + 0.1f, 5.62f), Quaternion.Euler(-38f, 6f, 4f) * Quaternion.Euler(0f, 180f, 0f), false);
            Glow(opened, new Vector3(240f + 7.86f, desk.y + 0.28f, 5.75f), Sick, 0.06f, 0.7f);
            Cutscene meetsHale = Scene("Scene_Hale", Scenes.Hale());
            Box(meetsHale, Scenes.W(3.2f, 1.2f, 10f), new Vector3(2f, 2.4f, 2f));
            P6.Set(meetsHale, ("needs", O("Obj_7d_Charts")));
            K.OX = 60f;
        }

        /// <summary>The other papers about bed 17, and the count of the last patient, scratched into the wall.</summary>
        private static void Cell()
        {
            K.OX = Phase25Ward.OX;
            Transform cell = new GameObject("Cell17").transform;
            cell.SetParent(root, false);
            const float x = -10.12f, z = 33.55f;
            Kit.Put(cell, "TableSmall", x, z, 0f, 0f, 0.85f);
            Physics.SyncTransforms();
            if (!Physics.Raycast(Scenes.W(x, 1.6f, z), Vector3.down, out RaycastHit top, 1.5f, ~0, QueryTriggerInteraction.Ignore)) { Debug.LogError("[Phase 28] No table by bed 17."); return; }
            Debug.Log($"[Phase 28] The table by bed 17: {top.collider.name}, {top.point.y:0.00} m, {top.collider.bounds.size}");
            var pile = new GameObject("Files").transform;
            pile.SetParent(cell, false);
            pile.position = top.point + new Vector3(-0.14f, 0f, 0.04f);
            Material folder = K.Lit("Ward_Folder", new Color(0.62f, 0.5f, 0.32f), 0f, 0.12f);
            for (int i = 0; i < 4; i++)
            {
                float turn = new[] { 6f, -9f, 14f, 183f }[i], y = 0.009f + i * 0.017f;
                Part("Folder", PrimitiveType.Cube, pile, new Vector3(0f, y, 0f), new Vector3(0f, turn, 0f), new Vector3(0.235f, 0.014f, 0.325f), folder);
                Part("Pages", PrimitiveType.Cube, pile, new Vector3(0.006f, y, 0.004f), new Vector3(0f, turn, 0f), new Vector3(0.237f, 0.008f, 0.318f), K.paperMat);
                if (i == 3) Part("Cover", PrimitiveType.Quad, pile, new Vector3(0f, y + 0.0078f, 0f), new Vector3(90f, turn, 0f), new Vector3(0.23f, 0.32f, 1f), Page("File_Cover"));
            }
            Kit.Note(cell, Phase25Story.N("Note_W_Night"), x + 0.15f, z - 0.05f, 170f);

            // ---- the wall
            foreach (Transform t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include)) if (t.name.StartsWith("Tally_")) t.gameObject.SetActive(false);
            Vector3 wall = Scenes.W(-11.94f, 1.58f, 31.75f);
            if (Physics.Raycast(wall + Vector3.right * 0.2f, Vector3.left, out RaycastHit hit, 0.6f, ~0, QueryTriggerInteraction.Ignore)) wall = hit.point + Vector3.right * 0.003f;
            const string path = "Assets/_Project/Art/Materials/Signs/Scratches.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
            m.SetTexture("_BaseMap", Scratch("Scratches", false));
            m.SetTexture("_BumpMap", Scratch("Scratches_N", true));
            m.EnableKeyword("_NORMALMAP");
            m.SetFloat("_BumpScale", 1.4f);
            m.SetFloat("_Smoothness", 0.05f);
            m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 0f);
            m.SetFloat("_SrcBlend", 5f); m.SetFloat("_DstBlend", 10f); m.SetFloat("_ZWrite", 0f);
            m.SetFloat("_BlendModePreserveSpecular", 0f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = 3000;
            EditorUtility.SetDirty(m);
            GameObject marks = Part("Scratches", PrimitiveType.Quad, cell, wall, new Vector3(0f, 270f, 0f), new Vector3(1.8f, 0.9f, 1f), m);
            marks.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        /// <summary>The top of the rail at the foot (the low z end) of the hospital bed that stands here.</summary>
        private static Vector3 FootRail(Vector3 at)
        {
            Transform bed = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include).Where(t => t.name == "F_HospitalBed").OrderBy(t => (t.position - at).sqrMagnitude).First();
            Vector3[] all = bed.GetComponentsInChildren<MeshFilter>().SelectMany(f => f.sharedMesh.vertices.Select(v => f.transform.TransformPoint(v))).ToArray();
            float foot = all.Min(v => v.z);
            // Its box was as high as the headboard: the file would be inside it, and nobody could read it from the side.
            foreach (BoxCollider box in bed.GetComponentsInChildren<BoxCollider>())
            {
                float low = box.transform.InverseTransformPoint(new Vector3(at.x, 0f, at.z)).y, mattress = box.transform.InverseTransformPoint(new Vector3(at.x, Scenes.BedFoot.y, at.z)).y;
                box.center = new Vector3(box.center.x, (low + mattress) * 0.5f, box.center.z);
                box.size = new Vector3(box.size.x, mattress - low, box.size.z);
                PrefabUtility.RecordPrefabInstancePropertyModifications(box);
            }
            Vector3[] end = all.Where(v => v.z < foot + 0.12f && Mathf.Abs(v.x - at.x) < 0.15f).ToArray();
            float top = end.Max(v => v.y);
            Vector3[] rail = end.Where(v => v.y > top - 0.03f).ToArray();
            var found = new Vector3(Scenes.Card.x, top, rail.Max(v => v.z));
            Debug.Log($"[Phase 28] The foot rail of bed 17: {found}, the bed ends at {foot:0.00}");
            return found;
        }

        /// <summary>A shape without a collider, placed in its parent's space.</summary>
        private static GameObject Part(string name, PrimitiveType shape, Transform parent, Vector3 at, Vector3 turn, Vector3 size, Material material)
        {
            GameObject go = GameObject.CreatePrimitive(shape);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            go.transform.localEulerAngles = turn;
            go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = material;
            return go;
        }

        /// <summary>A material with one of the pictures of Tools/Notes.</summary>
        private static Material Page(string picture)
        {
            Material m = K.Lit("Ward_" + picture, Color.white, 0f, 0.08f);
            m.SetTexture("_BaseMap", NotePages.Texture(picture, TextureWrapMode.Clamp));
            return m;
        }

        private static Texture2D Scratch(string name, bool normal)
        {
            string path = $"Assets/_Project/Art/Textures/Signs/{name}.png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            TextureImporterType type = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            if (importer.textureType != type || importer.wrapMode != TextureWrapMode.Clamp)
            {
                importer.textureType = type; importer.wrapMode = TextureWrapMode.Clamp; importer.anisoLevel = 8;
                if (!normal) importer.alphaIsTransparency = true;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        /// <summary>A small blue blanket with stars. Tucked = somebody grown up is lying under it.</summary>
        private static void Blanket(string name, Transform parent, bool tucked)
        {
            const int nx = 26, nz = 44;
            const float width = 1.02f, length = 1.5f;
            var v = new Vector3[(nx + 1) * (nz + 1)];
            var uv = new Vector2[v.Length];
            var tri = new List<int>();
            for (int j = 0; j <= nz; j++)
                for (int i = 0; i <= nx; i++)
                {
                    float x = (i / (float)nx - 0.5f) * width, z = (j / (float)nz) * length, side = Mathf.Abs(x);
                    float y = 0.03f + 0.008f * Mathf.Sin(x * 23f + z * 9f) + 0.006f * Mathf.Sin(z * 31f - x * 7f);
                    if (tucked)
                    {
                        float k = z / length; // 0 = the feet
                        float legs = 0.13f * (Mathf.Exp(-Mathf.Pow((x - 0.1f) / 0.085f, 2f)) + Mathf.Exp(-Mathf.Pow((x + 0.1f) / 0.085f, 2f)));
                        float trunk = 0.24f * Mathf.Exp(-Mathf.Pow(side / 0.23f, 3f));
                        y += Mathf.Lerp(legs, trunk, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.35f, 0.7f, k))) + 0.09f * Mathf.Exp(-Mathf.Pow((k - 0.05f) / 0.05f, 2f)) * Mathf.Exp(-Mathf.Pow(side / 0.17f, 4f));
                    }
                    float hang = Mathf.Max(0f, side - 0.42f);
                    v[j * (nx + 1) + i] = new Vector3(Mathf.Sign(x) * Mathf.Min(side, 0.44f + hang * 0.2f), y - hang * 2.2f, z);
                    uv[j * (nx + 1) + i] = new Vector2(x + 0.5f, z);
                    if (i == nx || j == nz) continue;
                    int a = j * (nx + 1) + i;
                    tri.AddRange(new[] { a, a + nx + 1, a + 1, a + 1, a + nx + 1, a + nx + 2 });
                }
            string path = $"Assets/_Project/Art/Models/Generated/{name}.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh == null) { mesh = new Mesh { name = name }; AssetDatabase.CreateAsset(mesh, path); }
            mesh.Clear();
            mesh.vertices = v; mesh.uv = uv; mesh.triangles = tri.ToArray();
            mesh.RecalculateNormals(); mesh.RecalculateTangents(); mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);
            Material wool = K.Lit("P28_Blanket", Color.white, 0f, 0.08f);
            wool.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Art/Textures/Phase28/Blanket.png"));
            wool.SetFloat("_Cull", 0f);
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.transform.position = Scenes.BedFoot;
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            go.GetComponent<MeshRenderer>().sharedMaterial = wool;
        }

        // ============================================================================ 9, 10: the first two overrides

        private static void FirstPlate(ObjectiveData done)
        {
            Transform hand = Prop("Plate1_Hand");
            Glow(hand, Scenes.Plate1At + new Vector3(-0.45f, 0.75f, 0.9f), Cold, 0.35f, 2.4f);
            Door lift = Object.FindObjectsByType<Door>(FindObjectsInactive.Include).First(d => d.name == "Door_LowerLift" && Mathf.Abs(d.transform.position.x - 60f) < 10f); // the pumping station has one of the same name
            P6.Set(lift, ("lockMode", DoorLock.Jammed), ("jammedMessage", "No current. The override beside it is closed. There is the mark of a hand on it."));
            LiftRide ride = Ride("LiftRide_2to3");
            var before = (ObjectiveData)new SerializedObject(ride).FindProperty("requiredObjective").objectReferenceValue;
            if (before == done) before = O("Obj_6_Breakers");
            OverridePlate plate = Plate("Override_One", Scenes.Plate1At, 0f, null, done, before, null, "");
            PalmOn(Person(hand, "F_DanPlate", Scenes.Plate1At, 180f), plate.transform);
            P6.Set(plate, ("scene", Scene("Scene_Plate1", Scenes.Plate1()))); // looks out of his eyes: he has to stand there first
            UnityEventTools.AddPersistentListener(Kit.Event(plate, "onOpened"), lift.Unlock);
            P6.Set(ride, ("requiredObjective", done));
        }

        private static void SecondPlate(ObjectiveData done)
        {
            Transform hand = Prop("Plate2_Hand");
            Glow(hand, Scenes.Plate2At + new Vector3(0.9f, 0.75f, 0.45f), Cold, 0.35f, 2.4f);

            // ---- Harrow, 1987: the drill chamber with its lamps on, and the wall behind it
            Transform then = Prop("Boy_1987"), wall = Prop("Boy_Wall"), holds = Prop("Boy_Hand"), gone = Prop("Boy_Gone"), own = Prop("Boy_OwnHand");
            foreach (Vector3 at in new[] { new Vector3(14f, 2.4f, 13f), new Vector3(16.6f, 2.5f, 21.4f), new Vector3(19.4f, 2.4f, 14f) }) Glow(then, Scenes.D(at.x, at.y, at.z), Warm, 3.4f, 8f, true);
            Glow(wall, Scenes.D(20.9f, 1.5f, 17.5f), Sick, 3.2f, 6f);
            Vector3 hollow = Scenes.D(21.9f, 1.4f, 17.5f);
            // What was behind the wall: the same thing that fills the reactor now, only smaller.
            Transform thing = new GameObject("Living").transform;
            thing.SetParent(wall, false);
            thing.position = hollow + new Vector3(0.62f, -1.4f, 0f);
            thing.rotation = Quaternion.Euler(0f, 90f, 0f);
            thing.localScale = Vector3.one * 0.78f;
            foreach ((string part, Material look) in new[] { ("Core_Flesh", Phase28Core.Flesh()), ("Core_Vein", Phase28Core.Vein()) })
            {
                var piece = new GameObject(part, typeof(MeshFilter), typeof(MeshRenderer));
                piece.transform.SetParent(thing, false);
                piece.GetComponent<MeshFilter>().sharedMesh = AssetDatabase.LoadAssetAtPath<Mesh>($"Assets/_Project/Art/Models/Generated/Core/{part}.asset");
                piece.GetComponent<MeshRenderer>().sharedMaterial = look;
            }
            thing.position += Vector3.down * Mathf.Max(0f, thing.GetComponentsInChildren<MeshRenderer>().Min(m => m.bounds.min.y) + 0.4f); // it grows out of the floor
            var living = thing.gameObject.AddComponent<CorePulse>();
            P6.SetArray(living, "glowing", thing.GetComponentsInChildren<Renderer>(true).Cast<Object>().ToArray());
            bool Cave(Transform t) => t.position.x > 311f && t.position.x < 323f && t.position.z > 9f && t.position.z < 25f;
            P6.SetArray(then.gameObject.AddComponent<HideWhile>(), "things", Object.FindObjectsByType<EnemyBrain>(FindObjectsInactive.Include).Select(e => e.transform)
                .Concat(GameObject.Find("Phase25_Dead").transform.Cast<Transform>()).Where(Cave).Select(t => (Object)t.gameObject).ToArray());
            P6.SetArray(wall.gameObject.AddComponent<HideWhile>(), "things", Object.FindObjectsByType<Transform>().Where(t => t.name == "Drill" && t.childCount > 6 && t.position.x > -999f)
                .SelectMany(t => t.Cast<Transform>()).Where(Cave).Select(t => (Object)t.gameObject).ToArray());

            Transform danny = Person(holds, "F_BoyReach", Scenes.D(14.9f, 0f, 17.35f), 90f, 0.58f), tomas = Person(holds, "F_BoyHolds", Scenes.D(15.4f, 0f, 17.1f), 0f, 0.72f);
            Align(tomas, "LeftHandMiddle1", danny.Find("At_RightHandMiddle1").position + new Vector3(-0.023f, -0.029f, 0.028f), true); // palm against palm
            Glow(holds, Scenes.D(14.75f, 1.55f, 16.9f), Warm, 0.9f, 2.4f);
            Person(gone, "F_BoyStands", Scenes.D(17.5f, 0f, 18f), 180f, 0.72f);
            Glow(gone, Scenes.D(16.7f, 1.7f, 17.3f), Warm, 1f, 2.6f);
            Transform small = Person(own, "F_BoyPlate", hollow, 90f, 0.58f);
            Vector3 skin = hollow + new Vector3(-0.5f, -0.3f, 0f);
            var shape = thing.GetChild(0).gameObject.AddComponent<MeshCollider>(); // where the flesh is
            wall.gameObject.SetActive(true);
            Physics.SyncTransforms();
            if (shape.Raycast(new Ray(new Vector3(hollow.x - 2.5f, 1.12f, hollow.z), Vector3.right), out RaycastHit touch, 4f)) skin = touch.point; else Debug.LogError("[Phase 28] The boy's hand has nothing to touch.");
            wall.gameObject.SetActive(false);
            Object.DestroyImmediate(shape);
            Align(small, "LeftHandMiddle1", skin + new Vector3(-0.03f, 0f, 0f));

            Door lift = Object.FindObjectsByType<Door>(FindObjectsInactive.Include).Where(d => Mathf.Abs(d.transform.position.x - 120f) < 1f && d.transform.position.z < 3f).OrderBy(d => d.transform.position.z).First();
            var so = new SerializedObject(lift);
            var key = (ItemData)so.FindProperty("requiredItem").objectReferenceValue;
            if (key == null) Debug.LogError("[Phase 28] The core lift has no key: " + lift.name);
            P6.Set(lift, ("lockMode", DoorLock.Jammed), ("jammedMessage", "No current. The override beside it is closed."));
            LiftRide ride = Ride("LiftRide_3to4");
            var before = (ObjectiveData)new SerializedObject(ride).FindProperty("requiredObjective").objectReferenceValue;
            OverridePlate plate = Plate("Override_Two", Scenes.Plate2At, 90f, null, done, null, key, "A brass cover, locked. The key of the core lift should fit.");
            UnityEventTools.AddPersistentListener(Kit.Event(plate, "onOpened"), lift.Unlock);
            P6.Set(ride, ("requiredObjective", done));
            PalmOn(Person(hand, "F_DanPlate", Scenes.Plate2At, 270f), plate.transform);
            P6.Set(plate, ("scene", Scene("Scene_Plate2", Scenes.Plate2())));
            P6.SetArray(hand.gameObject.AddComponent<HideWhile>(), "things", new Object[] { plate.transform.Find("Cover").gameObject });
        }

        // ============================================================================ 11: Krall lets go

        private static ItemData krallsKey;

        private static void KrallsGoodbye()
        {
            krallsKey = K.Item("KrallsKey", "Krall's key", "A long key, still warm. He pulled it out of his own hand. A tag: LAST DOOR.");
            Transform comes = Walker("Cage_KrallComes", "Warden", Scenes.D(15f, 0f, -8.6f), Scenes.D(15f, 0f, -11.9f), 1.05f);
            Transform stands = Walker("Cage_KrallStands", "Warden", Scenes.D(15f, 0f, -12.2f), Scenes.D(15f, 0f, -12.2f), 0f, 180f);
            Transform goes = Walker("Cage_KrallGoes", "Warden", Scenes.D(15f, 0f, -11.6f), Scenes.D(14.4f, 0f, -6.4f), 0.95f);
            foreach (Transform k in new[] { comes, stands, goes }) { Glow(k, Scenes.D(14.2f, 2.4f, -13.4f), Warm, 2.4f, 6f); Glow(k, Scenes.D(15.6f, 2.5f, -9.6f), Warm, 2f, 6f); }
            Transform key = Prop("Cage_Key");
            KeyModel(key, Scenes.D(15.02f, 1.16f, -13.86f), Quaternion.Euler(0f, 25f, 78f), 1.5f);
            Glow(key, Scenes.D(15.1f, 1.35f, -14.2f), Warm, 0.8f, 1.3f);
            // the agreement their father signed: on the bench in the camp of the first crew
            Vector3 bench = Scenes.D(-18.3f, 1.6f, 12.8f);
            Physics.SyncTransforms();
            if (Physics.Raycast(bench, Vector3.down, out RaycastHit seat, 2f, ~0, QueryTriggerInteraction.Ignore)) bench = seat.point;
            else Debug.LogError("[Phase 28] No bench for the paper.");
            NoteData paper = Phase25Story.N("Note_D_Paper");
            K.NoteFlat(paper.name, root, bench + Vector3.up * 0.006f, 80f, paper);
            Phase15PolishBuilder.LabelNote(root.Find(paper.name));

            Cutscene scene = Scene("Scene_Krall", Scenes.Krall());
            var give = new GameObject("GiveKrallsKey").AddComponent<GiveItem>();
            give.transform.SetParent(root, false);
            P6.Set(give, ("item", krallsKey), ("passed", O("Obj_11g_DriftLift")));
            UnityEventTools.AddPersistentListener(Kit.Event(scene, "onFinished"), give.Give);
            ChaseRun chase = Object.FindObjectsByType<ChaseRun>(FindObjectsInactive.Include).First(c => c.name == "Chase_Cage");
            UnityEventTools.AddPersistentListener(Kit.Event(chase, "onEnd"), scene.PlayNow);
            Box(scene, Scenes.D(15f, 1.1f, -15.15f), new Vector3(1.2f, 2f, 0.9f)); // also for whoever got into the cage before he came
            P6.Set(scene, ("needs", O("Obj_11f_Bell")));
            P6.Set(Ride("LiftRide_Drift"), ("waitFor", scene));
        }

        private static void KeyModel(Transform p, Vector3 at, Quaternion turn, float scale)
        {
            Transform k = new GameObject("Key").transform;
            k.SetParent(p, false);
            k.SetPositionAndRotation(at, turn);
            k.localScale = Vector3.one * scale;
            Material iron = K.Lit("P28_KeyIron", new Color(0.36f, 0.31f, 0.26f), 0.85f, 0.55f), blood = K.Lit("P28_WetBlood", new Color(0.2f, 0.01f, 0.01f), 0.1f, 0.85f);
            K.Visual(PrimitiveType.Cylinder, k, Vector3.zero, new Vector3(0f, 0f, 90f), new Vector3(0.014f, 0.075f, 0.014f), iron);
            for (int i = 0; i < 12; i++) { float a = i * Mathf.PI / 6f; K.Visual(PrimitiveType.Sphere, k, new Vector3(-0.098f + Mathf.Cos(a) * 0.026f, Mathf.Sin(a) * 0.026f, 0f), Vector3.zero, Vector3.one * 0.017f, iron); }
            foreach ((float x, float h) in new[] { (0.07f, 0.034f), (0.054f, 0.022f), (0.04f, 0.03f) }) K.Visual(PrimitiveType.Cube, k, new Vector3(x, -h * 0.5f - 0.004f, 0f), Vector3.zero, new Vector3(0.009f, h, 0.008f), iron);
            foreach (float x in new[] { -0.03f, 0.01f, 0.035f }) K.Visual(PrimitiveType.Sphere, k, new Vector3(x, 0.003f, 0.002f), Vector3.zero, new Vector3(0.034f, 0.018f, 0.018f), blood);
        }

        // ============================================================================ 12, 13: Tom

        private static void LastRoom(ObjectiveData done)
        {
            K.OX = 180f;
            Transform room = new GameObject("TomsRoom").transform;
            room.SetParent(root, false);
            Physics.SyncTransforms();
            Collider[] taken = Physics.OverlapBox(Scenes.At(6, 13.5f, 1.5f, 19.5f), new Vector3(3.2f, 1.3f, 2.2f), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore);
            if (taken.Length > 0) Debug.LogError("[Phase 28] Tom's room is not empty: " + string.Join(", ", taken.Select(c => c.name).Take(6)));
            Kit.Floor("TomsRoom", room, 10.1f, 17f, 17.1f, 21.95f, K.plateMat, K.ceilingMat, "Metal");
            P.WallX("Wall_TomN", room, 21.95f, 10.1f, 17.1f, 0f, 3f, K.wallMat);
            P.WallZ("Wall_TomE", room, 17.05f, 17.1f, 21.95f, 0f, 3f, K.wallMat);
            // the door, and a window onto the Core
            Carve(room, new Bounds(Scenes.At(6, 15f, 1.1f, 17.05f), new Vector3(1.1f, 2.2f, 0.6f)));
            Carve(room, new Bounds(Scenes.At(6, 10.05f, 1.75f, 19.6f), new Vector3(0.6f, 1.3f, 2.6f)));
            K.Visual(PrimitiveType.Cube, room, Scenes.At(6, 10.05f, 1.75f, 19.6f), Vector3.zero, new Vector3(0.03f, 1.3f, 2.6f), K.Glass()).AddComponent<BoxCollider>();
            for (int i = 0; i < 4; i++) K.Visual(PrimitiveType.Cube, room, Scenes.At(6, 10.05f, 1.75f, 18.55f + i * 0.7f), Vector3.zero, new Vector3(0.07f, 1.3f, 0.05f), K.rustMat);
            Door door = K.HingedDoor("Door_LastOverride", room, Scenes.At(6, 15f, 0f, 17.05f), 0f, DoorLock.Jammed, "Three heavy bolts hold it: west, east and south. Somebody has shut it from the inside.", false);
            P6.Set(door, ("requiredItem", krallsKey), ("lockedMessage", "The bolts are drawn, but it is locked."));
            K.Sign(room, "OVERRIDE THREE\nCLOSES FROM INSIDE", Scenes.At(6, 15f, 2.5f, 16.98f), 0f, 24, new Color(1f, 0.55f, 0.4f));
            for (int i = 0; i < 3; i++) K.Visual(PrimitiveType.Cylinder, room, Scenes.At(6, 15.75f, 0.6f + i * 0.6f, 16.95f), new Vector3(0f, 0f, 90f), new Vector3(0.07f, 0.16f, 0.07f), K.rustMat);

            // ---- the bolts release the door; the call button waits for the plate
            var gate = Object.FindObjectsByType<CounterGate>(FindObjectsInactive.Include).First(g => g.name == "ElevatorConsole");
            GameObject call = Scenes.Child(gate.transform, "CallButton"), dead = Scenes.Child(gate.transform, "CallButton_Dead");
            var free = new GameObject("BoltsDrawn");
            free.transform.SetParent(room, false);
            free.SetActive(false);
            P6.Set(free.AddComponent<ReleaseDoor>(), ("door", door));
            P6.SetArray(gate, "enableWhenComplete", new Object[] { free });
            P6.SetArray(gate, "disableWhenComplete", new Object[0]);

            // ---- Tom
            Vector3 at = Scenes.TomAt;
            Transform holding = Person(room, "F_TomPlate", at, 90f), rests = Person(room, "F_TomLetGo", at, 90f);
            holding.name = "Tom_Holding"; rests.name = "Tom_LetGo";
            rests.gameObject.SetActive(false);
            Vector3 palm = holding.Find("At_LeftHandMiddle1").position;
            // The plate is on the wall where he reaches it; then he is moved until his palm lies on it.
            (Transform plate, Renderer _) = PlateModel("Override_Three", room, new Vector3(palm.x, palm.y - 0.022f, 21.9f), 180f);
            PalmOn(holding, plate);
            rests.position = holding.position = new Vector3(holding.position.x, 0f, holding.position.z);
            at = holding.position;
            Debug.Log($"[Phase 28] Tom's palm {palm}, plate {plate.position}");
            var reach = plate.gameObject.AddComponent<BoxCollider>();
            reach.center = new Vector3(0f, 0f, 0.14f);
            reach.size = new Vector3(0.6f, 0.7f, 0.3f);

            var story = room.gameObject;
            Transform letter = new GameObject("Letter").transform;
            letter.SetParent(room, false);
            // On his leg, wherever that is: found by a ray from above.
            Vector3 lap = at + new Vector3(0.44f, 0.4f, -0.17f), up = Vector3.up;
            foreach (MeshFilter f in holding.GetComponentsInChildren<MeshFilter>())
            {
                var shape = f.gameObject.AddComponent<MeshCollider>();
                Physics.SyncTransforms();
                if (shape.Raycast(new Ray(new Vector3(lap.x, 0.62f, lap.z), Vector3.down), out RaycastHit leg, 0.6f)) { lap = leg.point + Vector3.up * 0.02f; up = leg.normal; }
                Object.DestroyImmediate(shape);
            }
            Debug.Log($"[Phase 28] The letter lies at {lap}.");
            letter.SetPositionAndRotation(lap, Quaternion.FromToRotation(Vector3.up, Vector3.Slerp(Vector3.up, up, 0.5f)) * Quaternion.Euler(0f, 20f, 0f));
            K.Visual(PrimitiveType.Cube, letter, Vector3.zero, Vector3.zero, new Vector3(0.21f, 0.003f, 0.29f), K.paperMat);
            for (int i = 0; i < 12; i++) K.Visual(PrimitiveType.Cube, letter, new Vector3(0f, 0.002f, 0.11f - i * 0.019f), Vector3.zero, new Vector3(0.16f - 0.025f * (i % 3), 0.0008f, 0.0028f), K.darkMat);
            letter.gameObject.AddComponent<BoxCollider>().size = new Vector3(0.3f, 0.1f, 0.36f);
            P6.Set(letter.gameObject.AddComponent<NotePickup>(), ("prompt", "Read Tom's letter"), ("note", AssetDatabase.LoadAssetAtPath<NoteData>("Assets/_Project/Settings/Notes/Note_L4_Tom.asset") ?? K.FindAll<NoteData>().First(n => n.name == "Note_L4_Tom")), ("pickupClip", SoundBuilder.Load("Items/Paper")));
            Phase15PolishBuilder.LabelNote(letter);
            Kit.Lamp(room, 13.6f, 19.6f, new Color(1f, 0.8f, 0.6f), 1.7f, 6f, true, true);
            Glow(room, at + new Vector3(-0.6f, 1.6f, -0.9f), Warm, 0.9f, 2.6f);
            Kit.Put(room, "Radio", 11.2f, 21.4f, 160f, 0f, 1f, false); Kit.Put(room, "Stool", 11.6f, 18f, 30f); Kit.Put(room, "GasMask", 12.3f, 20.9f, 60f, 0f, 1f, false);

            Cutscene tom = Scene("Scene_Tom", Scenes.Tom());
            Box(tom, Scenes.At(6, 15f, 1.2f, 18.2f), new Vector3(1.8f, 2.4f, 1.2f));

            Transform mine = Prop("Plate3_Hand");
            PalmOn(Person(mine, "F_DanPlate", plate.position, 0f), plate);
            Glow(mine, plate.position + new Vector3(0.6f, 0.75f, -0.9f), Warm, 0.35f, 2.4f);
            Cutscene opens = Scene("Scene_Plate3", Scenes.Plate3());
            var last = plate.gameObject.AddComponent<LastOverride>();
            P6.Set(last, ("prompt", "Lift Tom's hand off the plate"), ("holding", holding.gameObject), ("letGo", rests.gameObject), ("scene", opens), ("source", Kit.Speaker(plate.gameObject, 12f)), ("liftClip", HorrorSounds.Clip("Dirt_2")));
            P6.SetArray(last, "on", new Object[] { call });
            P6.SetArray(last, "off", new Object[] { dead });
            P.Completer(plate.gameObject, Kit.Event(last, "onOpened"), done);

            // ---- the ladder: nobody has to open it
            Transform ladder = new GameObject("Ladder").transform;
            ladder.SetParent(room, false);
            ladder.position = Scenes.At(6, 16.85f, 0f, 19.6f);
            foreach (float z in new[] { -0.23f, 0.23f }) K.Visual(PrimitiveType.Cylinder, ladder, new Vector3(0f, 1.6f, z), Vector3.zero, new Vector3(0.045f, 1.6f, 0.045f), K.rustMat);
            for (int i = 0; i < 10; i++) K.Visual(PrimitiveType.Cylinder, ladder, new Vector3(0f, 0.25f + i * 0.3f, 0f), new Vector3(90f, 0f, 0f), new Vector3(0.032f, 0.23f, 0.032f), K.rustMat);
            K.Visual(PrimitiveType.Cube, ladder, new Vector3(-0.1f, 2.965f, 0f), Vector3.zero, new Vector3(0.8f, 0.05f, 0.8f), K.darkMat);
            K.Sign(room, "EMERGENCY SHAFT\n902 m", Scenes.At(6, 16.97f, 2.1f, 20.45f), 90f, 20, new Color(0.7f, 1f, 0.75f));
            var climb = ladder.gameObject.AddComponent<BoxCollider>();
            climb.center = new Vector3(-0.05f, 1.4f, 0f);
            climb.size = new Vector3(0.3f, 2.6f, 0.6f);
            var leave = ladder.gameObject.AddComponent<LeaveChoice>();
            Cutscene bed = Scene("Scene_Ending_Bed", Scenes.BedSeventeen(), true), never = Scene("Scene_Ending_Never", Scenes.NeverAnswer(), true);
            P6.Set(leave, ("prompt", "Leave it closed, and climb back up"), ("letter", K.FindAll<NoteData>().First(n => n.name == "Note_L4_Tom")), ("plate", last), ("answered", bed), ("neverAnswered", never));
            Kit.Checkpoint(room, "sublevel6_tom", 15f, 18f, 0f, new Vector3(1.8f, 2.4f, 1.4f));
            K.OX = 60f;
        }

        // ============================================================================ 1, 14, 15

        private static void OpeningAndEnds()
        {
            Fill(screen, "shots", Scenes.Tape());
            Fill(screen, "waking", Scenes.Waking());
            Cutscene dawn = Scene("Scene_Ending", Scenes.Dawn(), true), tape = Scene("Scene_SecondTape", Scenes.SecondTape(), true);
            P6.Set(Object.FindAnyObjectByType<GameManager>(FindObjectsInactive.Include), ("endingScene", dawn), ("afterCreditsScene", tape));
        }

        // ============================================================================ in play

        private static void WardenSpeaks()
        {
            foreach (EnemyBrain w in Object.FindObjectsByType<EnemyBrain>(FindObjectsInactive.Include).Where(b => b.name.StartsWith("Warden_")))
            {
                AudioSource Mouth(string name, float range)
                {
                    var go = new GameObject(name);
                    go.transform.SetParent(w.transform, false);
                    go.transform.localPosition = new Vector3(0f, 2f, 0.3f);
                    return Kit.Speaker(go, range);
                }
                var v = w.gameObject.GetComponent<WardenVoices>() ?? w.gameObject.AddComponent<WardenVoices>();
                if (w.transform.Find("Counts") != null) Object.DestroyImmediate(w.transform.Find("Counts").gameObject);
                if (w.transform.Find("Whispers") != null) Object.DestroyImmediate(w.transform.Find("Whispers").gameObject);
                P6.Set(v, ("mouth", Mouth("Counts", 26f)), ("others", Mouth("Whispers", 13f)));
                P6.SetArray(v, "numbers", Counting().Cast<Object>().ToArray());
                Lines(v, "warnings", Warnings()); Lines(v, "pleas", Pleas()); Lines(v, "codes", w == Krall ? Codes() : Warnings()); Lines(v, "betrayals", Betrayals());
            }
        }

        private static void Humming()
        {
            foreach (EnemyData d in K.FindAll<EnemyData>())
            {
                bool listens = d.name.StartsWith("Crawler") || d.name.StartsWith("Howler");
                if (d.listens == listens) continue;
                d.listens = listens;
                EditorUtility.SetDirty(d);
            }
            var source = new GameObject("OwnVoice").AddComponent<AudioSource>();
            source.transform.SetParent(root, false);
            source.playOnAwake = false; source.spatialBlend = 1f; source.minDistance = 2f; source.maxDistance = 30f; source.dopplerLevel = 0f; source.volume = 0.8f;
            var calls = source.gameObject.AddComponent<OwnVoice>();
            P6.Set(calls, ("story", director), ("source", source));
            P6.SetArray(calls, "clips", OwnCalls().Append(Scenes.Hum("own")).Cast<Object>().ToArray());
        }

        /// <summary>On the player's prefab: the hum, and the prompt that waits for an answer.</summary>
        internal static void Patch(GameObject player, Transform hud)
        {
            Transform old = player.transform.Find("Hum");
            if (old != null) Object.DestroyImmediate(old.gameObject);
            foreach (PlayerHum h in player.GetComponents<PlayerHum>()) Object.DestroyImmediate(h);
            var source = new GameObject("Hum").AddComponent<AudioSource>();
            source.transform.SetParent(player.transform, false);
            source.playOnAwake = false; source.loop = true; source.spatialBlend = 0f; source.volume = 0f; source.clip = Scenes.Hum("dan");
            P6.Set(player.AddComponent<PlayerHum>(), ("input", player.GetComponentInChildren<PlayerInputHandler>(true)), ("health", player.GetComponent<Combat.Health>()), ("source", source));

            Transform before = hud.Find("ReplyPrompt");
            if (before != null) Object.DestroyImmediate(before.gameObject);
            RectTransform r = P6.Rect("ReplyPrompt", hud);
            r.SetSiblingIndex(hud.Find("Subtitles").GetSiblingIndex());
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0.5f, 0f);
            r.anchoredPosition = new Vector2(0f, 196f);
            r.sizeDelta = new Vector2(330f, 58f);
            var group = r.gameObject.AddComponent<CanvasGroup>();
            Image back = P6.UiImage("Back", r, new Color(0.02f, 0.03f, 0.03f, 0.72f), false);
            P6.Stretch(back.rectTransform);
            Text words = P6.Label("Words", r, 27, TextAnchor.MiddleCenter, new Color(0.88f, 0.95f, 0.9f));
            P6.Stretch(words.rectTransform);
            words.supportRichText = true;
            words.text = "<color=#8FD6A6>[T]</color>  Answer the radio";
            words.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(1.5f, -1.5f);
            Phase21Hud.Font(words, false);
            RectTransform line = P6.UiImage("Time", r, new Color(0.45f, 0.85f, 0.58f, 0.9f), false).rectTransform;
            line.anchorMin = new Vector2(0f, 0f); line.anchorMax = new Vector2(1f, 0f); line.pivot = new Vector2(0.5f, 0f);
            line.offsetMin = new Vector2(0f, 0f); line.offsetMax = new Vector2(0f, 4f);
            P6.Set(r.gameObject.AddComponent<ReplyPromptUI>(), ("group", group), ("time", line));
        }

        // ============================================================================ the voices in the Warden, and Dan's own

        private static readonly string[] Numbers = { "One.", "Two.", "Three.", "Four.", "Five.", "Six.", "Seven.", "Eight.", "Nine.", "Ten.", "Eleven.", "Twelve.", "Thirteen.", "Fourteen.", "Fifteen.", "Sixteen.", "Seventeen." };

        private static AudioClip[] Counting() => Numbers.Select(n => VoiceLines.Clip("krall", n, 0.4f)).ToArray();

        private static StoryLine Whisper(string who, string text, float mood) => Phase21Story.Say("A voice in him", who, text, mood);
        private static StoryLine[] Warnings() => new[]
        {
            Whisper("ilse", "Behind the curtain. Quick.", 0.7f), Whisper("ilse", "Don't run. He hates it when somebody runs.", 0.7f),
            Whisper("ilse", "Quiet, please. He's listening.", 0.6f), Whisper("ilse", "He isn't angry. He's only tired. Like us.", 0.6f), Whisper("ilse", "Get into the locker, little one. Hold your breath.", 0.7f),
        };
        private static StoryLine[] Pleas() => new[]
        {
            Whisper("peter", "Concrete. For God's sake. Fill it up with concrete.", 0.9f), Whisper("peter", "Is the shaft still open? Tell me they closed it!", 0.9f), Whisper("peter", "It's so warm in here. Pour it in. All of it.", 0.8f),
        };
        private static StoryLine[] Codes() => new[]
        {
            Whisper("ana", "Four. One. Seven. That's how many answer.", 0.5f), Whisper("ana", "The driver sleeps by the mirror. Then the four of us. The nurse has the last bed.", 0.6f), Whisper("ana", "The doctor's door opens when the charts are right.", 0.6f),
        };
        private static StoryLine[] Betrayals() => new[]
        {
            Whisper("marko", "He's here! Josef, he's right here!", 1.1f), Whisper("marko", "There! By the wall! There he is!", 1.1f), Whisper("marko", "I answered it. I only said hello. He's there, Josef! There!", 1f),
        };

        /// <summary>What calls from dark rooms once it has heard Dan hum.</summary>
        private static readonly string[] Calls = { "Hello? Is somebody there?", "Tom? I'm in here.", "Danny. Over here.", "I'm so tired. Can you help me?", "Don't leave me here." };
        private static AudioClip[] OwnCalls() => Calls.Select(t => VoiceLines.Clip("echo", t, 0.7f)).ToArray();

        internal static StoryLine Overheard() => new StoryLine { speaker = "Dan?", text = "Where... where am I? Oh God. My head.", clip = VoiceLines.Clip("echo", "Where... where am I? Oh God. My head.", 0.8f) };

        internal static void AllLines()
        {
            Counting(); Warnings(); Pleas(); Codes(); Betrayals(); OwnCalls(); Overheard();
        }
    }
}

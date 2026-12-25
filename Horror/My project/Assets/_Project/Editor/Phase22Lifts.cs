using System.Collections.Generic;
using System.Linq;
using HorrorGame.Core;
using HorrorGame.Interaction;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using K = HorrorGame.EditorTools.Phase11LevelBuilder;
using P6 = HorrorGame.EditorTools.Phase6GameLoopBuilder;

namespace HorrorGame.EditorTools
{
    /// <summary>
    /// Makes every lift ride visible: barred windows in the lift doors, the shaft that slides past them,
    /// a floor display in each cab, and the mine cage's landing at the start of Sublevel 3.
    /// </summary>
    public static class Phase22Lifts
    {
        private const string RootName = "Phase22_Lifts";
        private const float Section = 3f;
        internal static readonly Vector3 Landing = new Vector3(0f, 0f, -1.25f); // the arrival gate of the mine cage
        private static Transform root;
        private static readonly Color Digits = new Color(1f, 0.55f, 0.12f);

        internal static int Build()
        {
            GameObject old = GameObject.Find(RootName);
            if (old != null) Object.DestroyImmediate(old);
            root = new GameObject(RootName).transform;
            var made = new List<MeshRenderer>();
            LiftRide[] rides = Object.FindObjectsByType<LiftRide>(FindObjectsInactive.Include).OrderBy(r => r.transform.position.x).ToArray();
            foreach (LiftRide ride in rides)
            {
                bool cage = ride.GetComponentInParent<Transform>().root.name == "Phase22_Forest";
                // Without an arrival it belongs to a level that is about to be built again. The cage makes its own landing below.
                if (!cage && new SerializedObject(ride).FindProperty("arriveAnchor").objectReferenceValue == null) continue;
                var so = new SerializedObject(ride);
                Transform Anchor(string field) => (Transform)so.FindProperty(field).objectReferenceValue;
                var depart = Anchor("departAnchor");
                var arriveDoor = (Door)so.FindProperty("arriveDoor").objectReferenceValue;
                GameObject[] lights = null;
                if (cage)
                {
                    lights = CageLanding(out arriveDoor, out Transform landing);
                    Door gate = Gate("Door_CageGate", root, depart.position, depart.eulerAngles.y, DoorLock.Unlocked, "Raise the gate");
                    P6.Set(ride, ("departDoor", gate), ("arriveDoor", arriveDoor), ("arriveAnchor", landing), ("stuckTime", 3.2f), ("diesOnArrival", true),
                        ("stuckClip", HorrorSounds.Clip("Lift_Stuck")), ("arriveClip", SoundBuilder.Load("Events/LiftArrive")));
                    P6.SetArray(ride, "cabLights", lights.Cast<Object>().ToArray());
                }
                else
                {
                    Window((Door)so.FindProperty("departDoor").objectReferenceValue);
                    Window(arriveDoor);
                }
                so = new SerializedObject(ride);
                string from = cage ? "0" : Floors(ride.name).from, to = cage ? "3" : Floors(ride.name).to;
                Transform arrive = Anchor("arriveAnchor");
                float reach = cage ? -0.24f : -0.13f;
                LiftShaft shaft = Shaft(ride.name + "_Shaft", cage ? 11 : 9, cage, reach, made);
                shaft.gameObject.SetActive(false);
                Text display = Display(arrive, to, cage);
                if (cage) P6.SetArray(ride, "cabLights", lights.Append(display.transform.parent.gameObject).Cast<Object>().ToArray());
                P6.Set(ride, ("shaft", shaft), ("fromFloor", from), ("toFloor", to), ("departDisplay", Display(depart, from, cage)), ("arriveDisplay", display));
            }
            BoxUvMesher.Apply("Phase1_Test_Lifts", made.Concat(root.GetComponentsInChildren<MeshRenderer>(true).Where(r => r.GetComponent<BoxCollider>() != null)));
            return rides.Length;
        }

        /// <summary>The Ward and the 1987 drift are between the numbered levels, and on no plan.</summary>
        private static (string from, string to) Floors(string ride)
        {
            switch (ride)
            {
                case "LiftRide_2to3": return ("4", "4B");
                case "LiftRide_Ward": return ("4B", "5");
                case "LiftRide_3to4": return ("5", "5B");
                case "LiftRide_Drift": return ("5B", "6");
                default: return ("3", "4");
            }
        }

        /// <summary>Four digits' worth of lit glass over the door, facing into the cab.</summary>
        private static Text Display(Transform anchor, string floor, bool cage)
        {
            Transform d = K.Node("FloorDisplay", root, anchor.TransformPoint(new Vector3(0f, cage ? 2.36f : 2.29f, cage ? 0.12f : 0.075f)));
            d.rotation = anchor.rotation;
            K.Visual(PrimitiveType.Cube, d, Vector3.zero, Vector3.zero, new Vector3(0.36f, 0.16f, 0.03f), K.darkMat);
            Text t = K.WorldText("Floor", d, d.TransformPoint(new Vector3(0f, 0f, 0.018f)), anchor.rotation * Quaternion.Euler(0f, 180f, 0f), 0.0016f, 80, Digits);
            t.fontStyle = FontStyle.Bold;
            t.text = floor;
            return t;
        }

        // ============================================================================ doors you can see through

        /// <summary>Turns the solid panel of a lift door into a steel door with a barred window.</summary>
        private static void Window(Door door)
        {
            if (door == null) return;
            Transform slider = door.transform.Find("Slider"), panel = slider.Find("Panel");
            Vector3 size = panel.localScale;
            foreach (MeshRenderer r in slider.GetComponentsInChildren<MeshRenderer>(true)) r.enabled = false; // the panel's collider stays
            Transform g = Fresh(slider);
            float w = size.x, h = size.y, low = 0.92f, high = 2.02f, stile = 0.11f;
            void Part(float x, float y, float sx, float sy, float sz, Material m) => K.Visual(PrimitiveType.Cube, g, new Vector3(x, y, 0f), Vector3.zero, new Vector3(sx, sy, sz), m);
            Part(0f, low * 0.5f + 0.01f, w, low, 0.06f, K.liftMat);
            Part(0f, (high + h) * 0.5f + 0.01f, w, h - high, 0.06f, K.liftMat);
            foreach (float s in new[] { -1f, 1f }) Part(s * (w - stile) * 0.5f, (low + high) * 0.5f, stile, high - low, 0.06f, K.liftMat);
            for (int i = 1; i <= 6; i++) Part(-w * 0.5f + stile + (w - 2f * stile) * i / 7f, (low + high) * 0.5f, 0.018f, high - low, 0.018f, K.rustMat);
            Part(0f, (low + high) * 0.5f, w - stile, 0.022f, 0.022f, K.rustMat);
            Part(0f, 0.42f, w * 0.72f, 0.05f, 0.075f, K.rustMat);
        }

        /// <summary>The mesh gate of the mine cage. It goes straight up.</summary>
        private static Door Gate(string name, Transform parent, Vector3 at, float yaw, DoorLock locked, string prompt)
        {
            const float w = 2.3f, h = 2.3f;
            Door door = K.SlidingDoor(name, parent, at, yaw, w, h, new Vector3(0f, h + 0.02f, 0f), locked, "The gate won't move.", prompt, "Doors/Slide", 1.6f);
            Transform slider = door.transform.Find("Slider");
            slider.localPosition = new Vector3(0f, 0f, -0.09f);
            slider.Find("Panel").GetComponent<MeshRenderer>().enabled = false;
            Transform g = Fresh(slider);
            void Part(float x, float y, float sx, float sy, float sz) => K.Visual(PrimitiveType.Cube, g, new Vector3(x, y, 0f), Vector3.zero, new Vector3(sx, sy, sz), K.rustMat);
            foreach (float y in new[] { 0.05f, 0.78f, 1.52f, h - 0.05f }) Part(0f, y, w, 0.06f, 0.04f);
            for (int i = 0; i <= 14; i++) Part(-w * 0.5f + 0.02f + (w - 0.04f) * i / 14f, h * 0.5f, i % 14 == 0 ? 0.06f : 0.02f, h - 0.06f, 0.025f);
            return door;
        }

        private static Transform Fresh(Transform slider)
        {
            Transform old = slider.Find("Grille");
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var g = new GameObject("Grille").transform;
            g.SetParent(slider, false);
            return g;
        }

        // ============================================================================ the shaft

        /// <summary>Everything is built round an anchor at the origin: +z is into the cab.</summary>
        private static LiftShaft Shaft(string name, int count, bool open, float front, List<MeshRenderer> made)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            var strip = new GameObject("Strip").transform;
            strip.SetParent(go.transform, false);
            float w = open ? 3.1f : 1.5f, back = front - 0.5f, side = w * 0.5f;
            var sections = new Transform[count];
            for (int i = 0; i < count; i++)
            {
                Transform s = sections[i] = new GameObject("Section_" + i).transform;
                s.SetParent(strip, false);
                s.localPosition = new Vector3(0f, -i * Section, 0f);
                void Part(Vector3 at, Vector3 size, Material m) => made.Add(K.Visual(PrimitiveType.Cube, s, at, Vector3.zero, size, m).GetComponent<MeshRenderer>());
                float mid = -Section * 0.5f;
                if (open && i >= 3 && i % 2 == 1) SideTunnel(s, Part, w, back, i);
                else Part(new Vector3(0f, mid, back), new Vector3(w, Section, 0.08f), K.wallMat);
                foreach (float x in new[] { -side, side }) Part(new Vector3(x, mid, (front + back) * 0.5f), new Vector3(0.06f, Section, 0.5f), K.wallMat);
                Part(new Vector3(0f, -0.12f, front - 0.16f), new Vector3(w, 0.24f, 0.3f), i == 0 ? K.floorMat : K.rustMat); // the edge of the floor you leave, then a girder each section
                Part(new Vector3(0f, -1.62f, front - 0.3f), new Vector3(w, 0.1f, 0.12f), K.rustMat);
                foreach (float x in new[] { -0.36f, 0.36f }) Part(new Vector3(x * w / 1.5f, mid, front - 0.38f), new Vector3(0.06f, Section, 0.08f), K.pipeMat); // guide rails
                if (i == count - 1) Part(new Vector3(0f, -Section + 0.1f, front - 0.16f), new Vector3(w, 0.2f, 0.3f), K.wallMat);
                if (open) // the mine cage has bars all round
                {
                    foreach (float x in new[] { -1.62f, 1.62f })
                    {
                        Part(new Vector3(x, mid, 1.2f), new Vector3(0.08f, Section, 2.9f), K.wallMat);
                        Part(new Vector3(x * 0.95f, -0.12f, 1.2f), new Vector3(0.1f, 0.24f, 2.9f), K.woodMat);
                        Part(new Vector3(x * 0.95f, mid, 1.2f), new Vector3(0.1f, Section, 0.2f), K.woodMat);
                    }
                    Part(new Vector3(0f, mid, 2.68f), new Vector3(3.3f, Section, 0.08f), K.wallMat);
                    Part(new Vector3(0f, -0.12f, 2.6f), new Vector3(3.3f, 0.24f, 0.1f), K.woodMat);
                }
                if (i % 2 == 1)
                {
                    float x = (i % 4 == 1 ? 1f : -1f) * w * 0.3f;
                    K.NoShadow(K.Visual(PrimitiveType.Cube, s, new Vector3(x, -0.85f, back + 0.07f), Vector3.zero, new Vector3(0.12f, 0.2f, 0.07f), K.amberGlow));
                    Light l = K.Lamp("ShaftLamp", s, Vector3.zero, new Color(1f, 0.66f, 0.32f), 2.6f, 4.5f, false, false, false);
                    l.transform.localPosition = new Vector3(x, -0.85f, back + 0.22f);
                }
                else if (i > 0)
                {
                    Text t = K.WorldText("Depth", s, Vector3.zero, Quaternion.identity, 0.004f, 60, new Color(0.85f, 0.8f, 0.66f));
                    t.transform.parent.localPosition = new Vector3(0f, -0.95f, back + 0.05f);
                    t.transform.parent.localRotation = Quaternion.Euler(0f, 180f, 0f);
                    t.text = "- " + i * 30 + " m";
                }
            }
            var shaft = go.AddComponent<LiftShaft>();
            P6.Set(shaft, ("strip", strip), ("sectionHeight", Section));
            P6.SetArray(shaft, "sections", sections.Cast<Object>().ToArray());
            return shaft;
        }

        /// <summary>An opening in the shaft with a lamp beside it. In each one the monsters stand a little closer. In the last one there is nobody.</summary>
        private static void SideTunnel(Transform s, System.Action<Vector3, Vector3, Material> part, float w, float back, int i)
        {
            const float low = -2.86f, high = -0.62f, half = 0.78f, deep = 5f;
            float centre = i % 4 == 1 ? -0.42f : 0.42f, l = centre - half, r = centre + half; // the lamp is on the other side
            part(new Vector3((-w * 0.5f + l) * 0.5f, -Section * 0.5f, back), new Vector3(l + w * 0.5f, Section, 0.08f), K.wallMat);
            part(new Vector3((w * 0.5f + r) * 0.5f, -Section * 0.5f, back), new Vector3(w * 0.5f - r, Section, 0.08f), K.wallMat);
            part(new Vector3(centre, high * 0.5f, back), new Vector3(half * 2f, -high, 0.08f), K.wallMat);
            part(new Vector3(centre, (low - Section) * 0.5f, back), new Vector3(half * 2f, Section + low, 0.08f), K.wallMat);
            float mid = back - deep * 0.5f;
            part(new Vector3(centre, low - 0.04f, mid), new Vector3(half * 2f, 0.08f, deep), K.floorMat);
            part(new Vector3(centre, high + 0.04f, mid), new Vector3(half * 2f, 0.08f, deep), K.wallMat);
            foreach (float x in new[] { l - 0.04f, r + 0.04f }) part(new Vector3(x, (low + high) * 0.5f, mid), new Vector3(0.08f, high - low, deep), K.wallMat);
            part(new Vector3(centre, (low + high) * 0.5f, back - deep), new Vector3(half * 2f, high - low, 0.08f), K.darkMat);
            Light lamp = K.Lamp("TunnelLamp", s, Vector3.zero, new Color(1f, 0.66f, 0.32f), i == 9 ? 2.2f : 1.5f, 5f, false, false, false);
            lamp.transform.localPosition = new Vector3(centre, high - 0.25f, back - (i == 9 ? 1.4f : 0.5f));
            float near = i == 3 ? 3.3f : i == 5 ? 2.1f : 0.75f;
            string[] who = i == 3 ? new[] { "F_WatchMiner", "F_WatchOfficer" } : i == 5 ? new[] { "F_WatchOfficer", "F_WatchHowler", "F_WatchMiner" } : i == 7 ? new[] { "F_WatchHowler", "F_WatchMiner", "F_WatchOfficer" } : new string[0];
            for (int k = 0; k < who.Length; k++)
            {
                var body = (GameObject)PrefabUtility.InstantiatePrefab(ArtImporter.Prefab(who[k]), s);
                body.transform.localPosition = new Vector3(centre + (k == 0 ? -0.33f : k == 1 ? 0.33f : 0.02f), low, back - near - (k == 2 ? 0.55f : 0.12f * k));
                body.transform.localRotation = Quaternion.Euler(0f, k == 0 ? 6f : -8f, 0f); // all of them look into the cage
                body.transform.localScale = Vector3.one * (0.97f + 0.04f * k);
            }
        }

        // ============================================================================ the foot of the mine shaft

        /// <summary>The cage's landing behind the corridor's first wall. Returns what goes dark when the cage dies.</summary>
        private static GameObject[] CageLanding(out Door gate, out Transform anchor)
        {
            Transform wall = GameObject.Find("Level").transform.Find("Wall_Start");
            if (wall != null) wall.gameObject.SetActive(false); // kept, switched off: other builders look for it
            void Solid(string name, float x, float y, float z, float sx, float sy, float sz, Material m, string tag = null)
            {
                GameObject go = K.Block(name, root, new Vector3(x, y, z), new Vector3(sx, sy, sz), m, tag);
                go.isStatic = false;
            }
            const float gap = 2.4f, z0 = -1.05f, c = -2.45f; // c = the middle of the cage
            foreach (float s in new[] { -1f, 1f }) Solid("Landing_Side", s * (gap * 0.5f + 0.3f), 1.6f, z0, 0.6f, 3.2f, 0.1f, K.wallMat);
            Solid("Landing_Top", 0f, 2.8f, z0, gap, 0.8f, 0.1f, K.wallMat);
            // the pit
            Solid("Pit_Floor", 0f, -0.05f, -2.6f, 3.6f, 0.1f, 3f, K.floorMat, "Concrete");
            foreach (float s in new[] { -1f, 1f }) Solid("Pit_Side", s * 1.75f, 1.6f, -2.6f, 0.1f, 3.3f, 3f, K.wallMat);
            Solid("Pit_Back", 0f, 1.6f, -4.1f, 3.6f, 3.3f, 0.1f, K.wallMat);
            Solid("Pit_Roof", 0f, 3.2f, -2.6f, 3.6f, 0.1f, 3f, K.darkMat);
            // the cage, the same as the one up in the mine
            Solid("Cage_Floor", 0f, 0.03f, c, 2.4f, 0.06f, 2.4f, K.plateMat, "Metal");
            Solid("Cage_Roof", 0f, 2.5f, c, 2.4f, 0.06f, 2.4f, K.plateMat, "Metal");
            foreach (float s in new[] { -1.2f, 1.2f })
            {
                foreach (float z in new[] { -1.15f, 1.15f }) Solid("Cage_Post", s, 1.25f, c + z, 0.09f, 2.5f, 0.09f, K.rustMat, "Metal");
                for (int i = 0; i < 9; i++) Solid("Cage_Bar", s, 1.25f, c - 0.95f + i * 0.24f, 0.03f, 2.4f, 0.03f, K.rustMat, "Metal");
            }
            Light lamp = K.Lamp("CageLamp", root, new Vector3(0f, 2.3f, c), new Color(1f, 0.6f, 0.3f), 2.4f, 4f, false, false, false);
            K.Sign(root, "CAGE  -  MAX 12 MEN", new Vector3(0f, 2.7f, z0 + 0.06f), 180f, 22, new Color(0.95f, 0.8f, 0.3f));
            // A tired lamp over the landing, so there is something to walk towards when the cage goes dark.
            K.Lamp("LandingLamp", root, new Vector3(0.9f, 2.75f, 0.6f), new Color(1f, 0.55f, 0.3f), 1.3f, 5f, false, true, true);

            anchor = K.Node("CageLandingAnchor", root, Landing);
            anchor.rotation = Quaternion.Euler(0f, 180f, 0f);
            gate = Gate("Door_ArrivalCage", root, Landing, 180f, DoorLock.Jammed, "Raise the gate");
            return new[] { lamp.gameObject };
        }
    }
}

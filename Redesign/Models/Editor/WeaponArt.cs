using System.Collections.Generic;
using System.Linq;
using HorrorGame.Weapons;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace HorrorGame.EditorTools
{
    /// <summary>
    /// Puts the downloaded weapon models into the game: in the player's hands (with arms, moving
    /// parts and grips) and as pickups. All positions are in the gun's own space: +z is the barrel,
    /// +y up, metres.
    /// </summary>
    public static class WeaponArt
    {
        /// <summary>Rendering layer of everything held in first person: it has its own soft light.</summary>
        public const uint ViewLayer = 4u;

        private const string LooseDir = "Assets/_Project/Materials/ViewModels";
        private static readonly Dictionary<string, Material> loose = new Dictionary<string, Material>();

        private static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        /// <summary>True when the model has been imported (otherwise the builders fall back to the simple shapes).</summary>
        public static bool Has(string weapon) => ArtImporter.Prefab(weapon) != null;

        // ============================================================================ first person

        /// <summary>Everything about one weapon in the hands.</summary>
        private sealed class Setup
        {
            public Transform weapon, model, gun;
            public ViewArms arms;
            public SkinnedMeshRenderer skin;
            public HandPoser right, left;
            public HandPose rightGrip, leftGrip, leftReload = new HandPose(), leftRack = new HandPose();
            public Transform P(string name) => gun.Find(name);
        }

        public static ViewModelKit.Spec Build(string weapon, Transform model)
        {
            for (int i = model.childCount - 1; i >= 0; i--)
                if (model.GetChild(i).name != "Muzzle") Object.DestroyImmediate(model.GetChild(i).gameObject);
            Transform holder = model.parent;
            Transform oldArms = holder.Find("Arms");
            if (oldArms != null) Object.DestroyImmediate(oldArms.gameObject);
            // Built at the world's origin, so gun space and world space are the same; put back afterwards.
            Vector3 holderPosition = holder.position;
            Quaternion holderRotation = holder.rotation;
            holder.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            model.localPosition = Vector3.zero;
            model.localRotation = Quaternion.identity;

            var s = new Setup { weapon = holder, model = model };
            s.gun = Copy(ArtImporter.Prefab(weapon=="Pistol" ? "RescuePistol" : weapon), model, "Gun");
            AddArms(s);
            if (weapon=="Rifle")
            {
                var scope=Copy(ArtImporter.Prefab("NewSight"),s.gun,"RescueOptic");
                foreach(int i in new[]{4,6,26}) Object.DestroyImmediate(scope.Find("Part"+i).gameObject);
                scope.localScale=Vector3.one*.0102f;
                scope.localRotation=Quaternion.Euler(0,180,0);
                scope.localPosition=V(.00004f,.083f,.109f);
                var dot=GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Object.DestroyImmediate(dot.GetComponent<Collider>());
                dot.name="Emitter";dot.transform.SetParent(s.gun,false);
                dot.transform.localPosition=V(0,.12861f,.105f);dot.transform.localScale=Vector3.one*.0016f;
                string path="Assets/_Project/Art/Models/Emitter.mat";
                var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
                if(!mat){mat=new Material(Shader.Find("Universal Render Pipeline/Unlit"));mat.SetColor("_BaseColor",new Color(5f,.08f,.015f));AssetDatabase.CreateAsset(mat,path);}
                dot.GetComponent<MeshRenderer>().sharedMaterial=mat;
            }

            ViewModelKit.Spec spec;
            WeaponAction action = WeaponAction.Melee;
            Transform slide = null, magazine = null, swing = null;
            float travel = 0f;
            switch (weapon)
            {
                case "Pistol":
                    action = WeaponAction.SlidePistol;
                    Object.DestroyImmediate(s.P("Round").gameObject);
                    slide = s.P("Slide"); travel = 0.032f;
                    magazine = s.P("Magazine");
                    magazine.localPosition = V(0f, -0.001f, -0.002f);
                    RightOnGrip(s, V(0f, -0.018f, -0.012f), -8f);
                    LeftAround(s, V(0f, -0.03f, 0.0f));
                    s.leftReload = s.left.Grip("Hand_LReload", magazine, V(0f, -0.055f, -0.004f), V(0.55f, 0.1f, 0.8f), V(-0.45f, -0.9f, 0f), On(magazine), false);
                    s.leftRack = s.left.Grip("Hand_LRack", slide, V(0f, 0.066f, 0.0f), V(0.75f, 0.1f, 0.6f), V(-0.35f, 0.9f, 0f), On(slide), false);
                    spec = new ViewModelKit.Spec { rest = V(0.085f, -0.105f, 0.36f), muzzle = V(0f, 0.062f, 0.124f), sightHeight = 0.078f, euler = V(0f, -8f, 0f), aimPull = -0.04f };
                    break;

                case "Revolver":
                {
                    action = WeaponAction.Revolver;
                    swing = s.P("Cylinder");
                    RightOnGrip(s, V(0f, -0.03f, -0.038f), -4f);
                    LeftAround(s, V(0f, -0.042f, -0.026f));
                    magazine = Loose(s.gun, V(-0.0238f, 0.0076f, 0.006f), 0.0052f, 0.03f, 6, 0.0105f, "VM_Brass");
                    s.leftReload = s.left.Grip("Hand_LReload", magazine, magazine.position, V(0.7f, 0.25f, 0.65f), V(-0.6f, -0.65f, -0.3f), On(magazine), false);
                    spec = new ViewModelKit.Spec { rest = V(0.085f, -0.088f, 0.37f), muzzle = V(0f, 0.04f, 0.178f), sightHeight = 0.0595f, euler = V(0f, -8f, 0f), aimPull = -0.04f };
                    break;
                }

                case "SMG":
                    action = WeaponAction.OpenBolt;
                    slide = s.P("Bolt"); travel = 0.045f;
                    magazine = s.P("Magazine");
                    RightOnGrip(s, V(0f, -0.034f, -0.007f), 0f);
                    s.leftGrip = s.left.Grip("Hand_LGrip", s.gun, V(0f, 0.03f, 0.15f), V(0.62f, 0.12f, 0.75f), V(-0.55f, -0.8f, 0f), On(s.gun), false);
                    s.leftReload = s.left.Grip("Hand_LReload", magazine, V(0f, -0.115f, -0.007f), V(0.6f, 0.1f, 0.75f), V(-0.75f, -0.6f, 0f), On(magazine), false);
                    spec = new ViewModelKit.Spec { rest = V(0.11f, -0.135f, 0.36f), muzzle = V(0f, 0.05f, 0.29f), sightHeight = 0.0826f, euler = V(0f, -5f, 0f), aimPull = 0.03f };
                    break;

                case "Rifle":
                    action = WeaponAction.OpenBolt;
                    slide = s.P("Bolt"); travel = 0.05f;
                    magazine = s.P("Magazine");
                    RightOnGrip(s, V(0f, -0.05f, -0.02f), 10f);
                    s.leftGrip = s.left.Grip("Hand_LGrip", s.gun, V(0f, 0.012f, 0.3f), V(0.62f, 0.1f, 0.75f), V(-0.5f, -0.85f, 0f), On(s.gun), false);
                    s.leftReload = s.left.Grip("Hand_LReload", magazine, V(0f, -0.12f, 0.15f), V(0.6f, 0.1f, 0.75f), V(-0.75f, -0.6f, 0f), On(magazine), false);
                    spec = new ViewModelKit.Spec { rest = V(0.12f, -0.155f, 0.3f), muzzle = V(0f, 0.041f, 0.6f), sightHeight = .12861f, euler = V(0f, -4f, 0f), aimPull = 0f };
                    break;

                case "FlareGun":
                {
                    action = WeaponAction.BreakOpen;
                    swing = s.P("Barrel");
                    RightOnGrip(s, V(0f, -0.034f, -0.015f), 8f);
                    LeftAround(s, V(0f, -0.045f, -0.002f));
                    magazine = Loose(s.gun, V(0f, 0.076f, 0.034f), 0.012f, 0.06f, 1, 0f, "VM_ShellRed");
                    magazine.localRotation = Quaternion.Euler(48f, 0f, 0f);
                    s.leftReload = s.left.Grip("Hand_LReload", magazine, magazine.position, V(0.8f, 0.1f, 0.6f), V(-0.4f, 0.85f, -0.3f), On(magazine), false);
                    spec = new ViewModelKit.Spec { rest = V(0.09f, -0.095f, 0.38f), muzzle = V(0f, 0.035f, 0.17f), sightHeight = 0.068f, euler = V(0f, -5f, 0f), aimPull = -0.04f };
                    break;
                }

                case "Shotgun":
                {
                    action = WeaponAction.Pump;
                    slide = s.P("Pump"); travel = 0.085f;
                    s.P("Bolt").SetParent(slide, true); // the bolt is driven by the pump
                    RightOnGrip(s, V(0f, -0.042f, -0.09f), 12f);
                    s.leftGrip = s.left.Grip("Hand_LGrip", slide, V(0f, -0.004f, 0.31f), V(0.62f, 0.05f, 0.78f), V(-0.45f, -0.88f, 0f), On(s.gun), false);
                    magazine = Loose(s.gun, V(0f, -0.028f, 0.03f), 0.0098f, 0.058f, 1, 0f, "VM_ShellRed");
                    s.leftReload = s.left.Grip("Hand_LReload", magazine, magazine.position, V(0.75f, 0.15f, 0.65f), V(-0.4f, -0.9f, 0f), On(magazine), false);
                    spec = new ViewModelKit.Spec { rest = V(0.115f, -0.125f, 0.35f), muzzle = V(0f, 0.029f, 0.675f), sightHeight = 0.06f, euler = V(0f, -4f, 0f), aimPull = -0.06f };
                    break;
                }

                case "FireAxe":
                    ShaftGrip(s, true, 0.1f, 18f);
                    ShaftGrip(s, false, -0.2f, 8f);
                    spec = Hold(holder, MeleeStyle.TwoHands, 0.1f);
                    break;

                case "Pipe":
                    ShaftGrip(s, true, -0.2f, 18f);
                    s.leftGrip = null;
                    spec = Hold(holder, MeleeStyle.OneHand, -0.2f);
                    break;

                default:
                    throw new System.ArgumentException("No setup for " + weapon);
            }

            // One-handed: the other arm hangs out of sight.
            if (s.leftGrip == null)
            {
                var idle = new GameObject("Hand_LIdle").transform;
                idle.SetParent(holder, false);
                idle.localPosition = V(-0.2f, -0.62f, 0.15f);
                idle.localRotation = Quaternion.LookRotation(V(0.1f, -0.3f, 1f), V(-0.8f, 0.4f, 0f));
                idle.SetParent(model, true);
                s.leftGrip = new HandPose { target = idle, fingers = s.arms.Left.fingers.Select(f => f.localRotation).ToArray() };
            }

            var rig = holder.GetComponent<WeaponRig>();
            if (rig == null) rig = holder.gameObject.AddComponent<WeaponRig>();
            var so = new SerializedObject(rig);
            so.FindProperty("action").intValue = (int)action;
            so.FindProperty("arms").objectReferenceValue = s.arms;
            so.FindProperty("slide").objectReferenceValue = slide;
            so.FindProperty("magazine").objectReferenceValue = magazine;
            so.FindProperty("hammer").objectReferenceValue = s.P("Hammer");
            so.FindProperty("trigger").objectReferenceValue = s.P("Trigger");
            so.FindProperty("swing").objectReferenceValue = swing;
            so.FindProperty("slideTravel").floatValue = travel;
            Write(so, "rightGrip", s.rightGrip);
            Write(so, "leftGrip", s.leftGrip);
            Write(so, "leftReload", s.leftReload);
            Write(so, "leftRack", s.leftRack);
            so.ApplyModifiedPropertiesWithoutUndo();

            CasingBuilder.Fit(weapon, holder.gameObject, s.gun);
            if (magazine != null && magazine.name == "Loose") magazine.gameObject.SetActive(false);
            foreach (Renderer r in holder.GetComponentsInChildren<Renderer>(true))
            {
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.reflectionProbeUsage = ReflectionProbeUsage.BlendProbes;
                r.renderingLayerMask = 1u | ViewLayer;
            }
            model.localPosition = spec.rest;
            model.localRotation = Quaternion.Euler(spec.euler);
            holder.SetPositionAndRotation(holderPosition, holderRotation);
            rig.Preview(-1f);
            return spec;
        }

        private static HandPoser.Surface On(Transform t) => new HandPoser.Surface().Add(t);

        /// <summary>The firing hand: palm on the right-rear of the grip, index finger along the trigger.</summary>
        private static void RightOnGrip(Setup s, Vector3 at, float down)
        {
            Vector3 fingers = Quaternion.Euler(down, 22f, 0f) * Vector3.forward;
            Vector3 back = Quaternion.Euler(0f, 22f, 0f) * Vector3.right;
            s.rightGrip = s.right.Grip("Hand_RGrip", s.gun, at, fingers, back, On(s.gun), true, true, HandPoser.Thumb.Across);
        }

        /// <summary>
        /// The support hand of a handgun: it cups the firing hand from below and the left, so the player
        /// sees the back of the right hand, its thumb on the gun, and the left hand under it.
        /// </summary>
        private static void LeftAround(Setup s, Vector3 at)
        {
            HandPoser.Surface both = On(s.gun).AddHand(s.skin, s.arms.Right);
            Vector3 fingers = V(0.62f, -0.02f, 0.78f);
            Vector3 back = V(-0.62f, -0.78f, 0.1f);
            s.leftGrip = s.left.Grip("Hand_LGrip", s.gun, at + V(-0.009f, -0.029f, -0.006f), fingers, back, both, false, true, HandPoser.Thumb.Along);
            for (int f=1;f<5;f++){
                var fingersPose=s.leftGrip.fingers;
                fingersPose[f*3]=Quaternion.Euler(28f,0,0);
                fingersPose[f*3+1]=Quaternion.Euler(64f,0,0);
                fingersPose[f*3+2]=Quaternion.Euler(41f,0,0);
            }
        }

        /// <summary>The resting pose of a melee weapon, and the grip its swings turn around.</summary>
        private static ViewModelKit.Spec Hold(Transform holder, MeleeStyle style, float gripHeight)
        {
            Vector3 grip = V(0f, gripHeight, 0f);
            var weapon = holder.GetComponent<MeleeWeapon>();
            if (weapon != null)
            {
                var so = new SerializedObject(weapon);
                so.FindProperty("style").intValue = (int)style;
                so.FindProperty("grip").vector3Value = grip;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            MeleeMotion.Rest(style, grip, out Vector3 rest, out Quaternion turn);
            return new ViewModelKit.Spec { rest = rest, euler = turn.eulerAngles };
        }

        /// <summary>A fist around a handle that runs along the gun object's y axis, at the given height.</summary>
        private static void ShaftGrip(Setup s, bool right, float height, float towardsHead)
        {
            // The middle of the handle at that height, from the mesh itself (handles are curved).
            Mesh mesh = s.P("Body").GetComponent<MeshFilter>().sharedMesh;
            Bounds b = default;
            bool any = false;
            foreach (Vector3 v in mesh.vertices)
            {
                if (Mathf.Abs(v.y - height) > 0.05f) continue;
                if (any) b.Encapsulate(v); else { b = new Bounds(v, Vector3.zero); any = true; }
            }
            Transform g = s.gun;
            Vector3 at = g.TransformPoint(new Vector3(b.center.x, height, b.center.z));
            Vector3 fingers = g.TransformDirection(Quaternion.Euler(-towardsHead, 0f, 0f) * Vector3.forward);
            Vector3 back = g.TransformDirection(right ? V(1f, 0f, -0.35f) : V(-1f, 0f, -0.35f));
            if (right) s.rightGrip = s.right.Grip("Hand_RGrip", g, at, fingers, back, On(g), false);
            else s.leftGrip = s.left.Grip("Hand_LGrip", g, at, fingers, back, On(g), false);
        }

        private static void AddArms(Setup s)
        {
            Transform root = Copy(ArtImporter.Prefab("RescueHands"), s.weapon, "Arms");
            s.skin = root.GetComponentInChildren<SkinnedMeshRenderer>();
            s.skin.localBounds = new Bounds(Vector3.zero, Vector3.one * 3f);
            s.arms = root.gameObject.AddComponent<ViewArms>();
            var so = new SerializedObject(s.arms);
            WriteArm(so.FindProperty("left"), root, "L", V(-0.18f, -0.28f, -0.02f), V(-0.6f, -1f, 0f));
            WriteArm(so.FindProperty("right"), root, "R", V(0.23f, -0.3f, -0.08f), V(1f, -0.8f, 0f));
            so.ApplyModifiedPropertiesWithoutUndo();
            s.right = new HandPoser(s.arms.Right, true);
            s.left = new HandPoser(s.arms.Left, false);
        }

        private static void WriteArm(SerializedProperty p, Transform root, string side, Vector3 shoulder, Vector3 hint)
        {
            Transform[] all = root.GetComponentsInChildren<Transform>(true);
            Transform upper = all.First(t => t.name == side + "_arm"), lower = all.First(t => t.name == side + "_elbow"), wrist = all.First(t => t.name == side + "_wrist");
            p.FindPropertyRelative("upper").objectReferenceValue = upper;
            p.FindPropertyRelative("lower").objectReferenceValue = lower;
            p.FindPropertyRelative("wrist").objectReferenceValue = wrist;
            Transform[] fingers = HandPoser.Fingers(root, side);
            SerializedProperty list = p.FindPropertyRelative("fingers");
            list.arraySize = fingers.Length;
            for (int i = 0; i < fingers.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = fingers[i];
            p.FindPropertyRelative("shoulder").vector3Value = shoulder;
            p.FindPropertyRelative("elbowHint").vector3Value = hint;
            // How the bones are rolled in the model, relative to the plane the arm bends in.
            Vector3 bend = Vector3.ProjectOnPlane(lower.position - upper.position, wrist.position - upper.position).normalized;
            p.FindPropertyRelative("upperBind").quaternionValue = Quaternion.Inverse(Quaternion.LookRotation(lower.position - upper.position, bend)) * upper.rotation;
            p.FindPropertyRelative("lowerBind").quaternionValue = Quaternion.Inverse(Quaternion.LookRotation(wrist.position - lower.position, bend)) * lower.rotation;
            p.FindPropertyRelative("upperLength").floatValue = Vector3.Distance(upper.position, lower.position);
            p.FindPropertyRelative("lowerLength").floatValue = Vector3.Distance(lower.position, wrist.position);
        }

        private static void Write(SerializedObject so, string field, HandPose pose)
        {
            SerializedProperty p = so.FindProperty(field);
            p.FindPropertyRelative("target").objectReferenceValue = pose?.target;
            SerializedProperty list = p.FindPropertyRelative("fingers");
            list.arraySize = pose?.fingers?.Length ?? 0;
            for (int i = 0; i < list.arraySize; i++) list.GetArrayElementAtIndex(i).quaternionValue = pose.fingers[i];
        }

        /// <summary>Rounds held in the reloading hand: one shell, or a ring of cartridges. They lie along z.</summary>
        private static Transform Loose(Transform gun, Vector3 at, float radius, float length, int count, float ring, string bodyMaterial)
        {
            var root = new GameObject("Loose").transform;
            root.SetParent(gun, false);
            root.localPosition = at;
            for (int i = 0; i < count; i++)
            {
                float a = i * Mathf.PI * 2f / count;
                Vector3 c = V(Mathf.Cos(a) * ring, Mathf.Sin(a) * ring, 0f);
                Cylinder(root, c + V(0f, 0f, length * 0.1f), radius, length * 0.8f, bodyMaterial);
                Cylinder(root, c - V(0f, 0f, length * 0.38f), radius * 1.07f, length * 0.22f, "VM_Brass");
            }
            return root;
        }

        private static void Cylinder(Transform parent, Vector3 at, float radius, float length, string material)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            go.transform.localScale = V(radius * 2f, length * 0.5f, radius * 2f);
            if (!loose.TryGetValue(material, out Material m) || m == null)
                loose[material] = m = AssetDatabase.LoadAssetAtPath<Material>($"{LooseDir}/{material}.mat");
            go.GetComponent<MeshRenderer>().sharedMaterial = m;
        }

        /// <summary>A plain copy (not a linked prefab: parts get moved around and the player is a prefab itself).</summary>
        private static Transform Copy(GameObject prefab, Transform parent, string name)
        {
            GameObject go = Object.Instantiate(prefab, parent, false);
            go.name = name;
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            return go.transform;
        }

        // ============================================================================ pickups

        /// <summary>
        /// The weapon as an item in the level. Lying: on its side, resting on the pickup's origin.
        /// Otherwise the axe and pipe hang by the handle's middle, tilted as in the hands.
        /// </summary>
        public static void BuildPickup(string weapon, Transform model, bool lying)
        {
            for (int i = model.childCount - 1; i >= 0; i--) Object.DestroyImmediate(model.GetChild(i).gameObject);
            Transform gun = Copy(ArtImporter.Prefab(weapon=="Pistol" ? "RescuePistol" : weapon), model, "Gun");
            Transform round = gun.Find("Round");
            if (round != null) Object.DestroyImmediate(round.gameObject);
            Transform magazine = gun.Find("Magazine");
            if (weapon == "Pistol" && magazine != null) magazine.localPosition = V(0f, -0.001f, -0.002f);
            if (!lying)
            {
                gun.localRotation = Quaternion.Euler(55f, 0f, 0f);
                return;
            }
            model.localRotation = Quaternion.Euler(0f, 0f, 90f);
            model.localPosition = Vector3.zero;
            Bounds b = default;
            bool any = false;
            Transform root = model.parent;
            foreach (MeshFilter f in gun.GetComponentsInChildren<MeshFilter>())
                foreach (Vector3 v in f.sharedMesh.vertices)
                {
                    Vector3 p = root.InverseTransformPoint(f.transform.TransformPoint(v));
                    if (any) b.Encapsulate(p); else { b = new Bounds(p, Vector3.zero); any = true; }
                }
            model.localPosition = new Vector3(-b.center.x, -b.min.y + 0.002f, -b.center.z);
        }
    }
}

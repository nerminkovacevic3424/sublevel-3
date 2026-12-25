using System.Collections.Generic;
using System.Linq;
using HorrorGame.Events;
using HorrorGame.Interaction;
using HorrorGame.Items;
using HorrorGame.Saving;
using UnityEditor;
using UnityEngine;
using UnityEngine.Events;
using K = HorrorGame.EditorTools.Phase11LevelBuilder;
using P = HorrorGame.EditorTools.Phase12StoryBuilder;
using P6 = HorrorGame.EditorTools.Phase6GameLoopBuilder;

namespace HorrorGame.EditorTools
{
    /// <summary>What the two new levels are built with. All positions are in metres from the level's own origin (K.OX).</summary>
    internal static class Phase25Kit
    {
        internal const float H = 3f;

        /// <summary>A door hole for the wall helpers.</summary>
        internal static Vector3 D(float at) => new Vector3(at, 1.1f, 2.2f);

        internal static void X(string name, Transform p, float z, float x0, float x1, Material m, params Vector3[] holes) => P.WallX("Wall_" + name, p, z, x0, x1, 0f, H, m, holes);
        internal static void Z(string name, Transform p, float x, float z0, float z1, Material m, params Vector3[] holes) => P.WallZ("Wall_" + name, p, x, z0, z1, 0f, H, m, holes);

        internal static void Floor(string name, Transform p, float x0, float x1, float z0, float z1, Material floor, Material ceiling, string tag = null)
        {
            K.Block("Floor_" + name, p, K.V((x0 + x1) * 0.5f, -0.05f, (z0 + z1) * 0.5f), new Vector3(x1 - x0, 0.1f, z1 - z0), floor, tag);
            K.Block("Ceiling_" + name, p, K.V((x0 + x1) * 0.5f, H + 0.05f, (z0 + z1) * 0.5f), new Vector3(x1 - x0, 0.1f, z1 - z0), ceiling);
        }

        /// <summary>A hinged door in a wall that runs along x (or along z).</summary>
        internal static Door Hinge(string name, Transform p, float x, float z, bool alongZ, DoorLock locked = DoorLock.Unlocked, string message = "")
        {
            Door door = K.HingedDoor("Door_" + name, p, K.V(x, 0f, z), alongZ ? 90f : 0f, locked, message, true);
            return door;
        }

        internal static Light Lamp(Transform p, float x, float z, Color c, float intensity, float range, bool flicker = false, bool shadows = false, float y = 2.75f, bool fixture = true) =>
            K.Lamp("Light_" + p.name, p, K.V(x, y, z), c, intensity, range, shadows, flicker, fixture);

        private static readonly Dictionary<string, Bounds> sizes = new Dictionary<string, Bounds>();
        private static Bounds Size(string model)
        {
            if (!sizes.TryGetValue(model, out Bounds b)) sizes[model] = b = Phase21Furniture.Size(model);
            return b;
        }

        /// <summary>Furniture. Solid things get one box round them.</summary>
        internal static Transform Put(Transform p, string model, float x, float z, float yaw, float y = 0f, float scale = 1f, bool solid = true, bool still = true)
        {
            GameObject prefab = ArtImporter.Prefab("F_" + model);
            if (prefab == null) { Debug.LogError("[Phase 25] No model " + model); return new GameObject(model).transform; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, p);
            go.transform.SetPositionAndRotation(K.V(x, y, z), Quaternion.Euler(0f, yaw, 0f));
            go.transform.localScale = Vector3.one * scale;
            if (solid && go.GetComponentInChildren<Collider>() == null)
            {
                Bounds b = Size(model);
                var box = go.AddComponent<BoxCollider>();
                box.center = b.center;
                box.size = b.size;
            }
            if (still) foreach (Transform t in go.GetComponentsInChildren<Transform>()) t.gameObject.isStatic = true;
            return go.transform;
        }

        internal static Transform PutWorld(Transform root, string model, Vector3 at, float yaw)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(ArtImporter.Prefab("F_" + model), root);
            go.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
            foreach (Transform t in go.GetComponentsInChildren<Transform>()) t.gameObject.isStatic = true;
            return go.transform;
        }

        internal static GameObject Trigger(string name, Transform p, Vector3 centre, Vector3 size)
        {
            var go = new GameObject(name) { layer = 2 };
            go.transform.SetParent(p, false);
            go.transform.position = centre;
            var box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = size;
            return go;
        }

        internal static AudioSource Speaker(GameObject go, float range, float spatial = 1f)
        {
            var s = go.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.spatialBlend = spatial;
            s.minDistance = 2f;
            s.maxDistance = range;
            s.dopplerLevel = 0f;
            return s;
        }

        /// <summary>Lamps or props that are off until something switches them on (and stay so in the save).</summary>
        internal static GameObject Switched(string name, Transform p, bool on)
        {
            var go = new GameObject(name);
            go.transform.SetParent(p, false);
            go.AddComponent<SavedSwitch>();
            go.SetActive(on);
            return go;
        }

        /// <summary>An item lying on whatever is under the point.</summary>
        internal static GameObject Item(string name, Transform p, float x, float z, ItemData item, string model, float yaw, float scale = 1f, float from = 1.6f)
        {
            Physics.SyncTransforms();
            Vector3 at = K.V(x, from, z);
            if (Physics.Raycast(at, Vector3.down, out RaycastHit hit, 3f, 1, QueryTriggerInteraction.Ignore)) at = hit.point; else Debug.LogError("[Phase 25] Nothing under " + name);
            var go = new GameObject(name);
            go.transform.SetParent(p, false);
            go.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
            var art = (GameObject)PrefabUtility.InstantiatePrefab(ArtImporter.Prefab("F_" + model), go.transform);
            art.transform.localScale = Vector3.one * scale;
            Bounds b = Size(model);
            var box = go.AddComponent<BoxCollider>();
            box.center = b.center * scale;
            box.size = Vector3.Max(b.size * scale, new Vector3(0.3f, 0.2f, 0.3f));
            Light glow = K.Lamp("Glow", go.transform, at + Vector3.up * 0.35f, new Color(1f, 0.8f, 0.5f), 0.7f, 1.6f, false, false, false);
            glow.name = "Glow";
            P6.Set(go.AddComponent<ItemPickup>(), ("item", item), ("prompt", "Take the " + item.displayName.ToLower()), ("pickupClip", SoundBuilder.Load("Items/Keycard")));
            return go;
        }

        internal static void Note(Transform p, NoteData note, float x, float z, float yaw, float from = 1.6f)
        {
            Physics.SyncTransforms();
            if (!Physics.Raycast(K.V(x, from, z), Vector3.down, out RaycastHit hit, from + 1.4f, ~0, QueryTriggerInteraction.Ignore)) { Debug.LogError("[Phase 25] Nothing under " + note.name); return; }
            K.NoteFlat(note.name, p, hit.point + Vector3.up * 0.006f, yaw, note);
            Phase15PolishBuilder.LabelNote(p.Find(note.name));
        }

        internal static ChaseRun Chase(string name, Transform p, AI.EnemyBrain[] hunters, Transform[] starts, float headStart, Door slam, string shout, float between = 1.5f)
        {
            var go = new GameObject(name);
            go.transform.SetParent(p, false);
            var chase = go.AddComponent<ChaseRun>();
            P6.Set(chase, ("headStart", headStart), ("between", between), ("slam", slam), ("source", Speaker(go, 60f, 0f)), ("startClip", HorrorSounds.Clip("Shriek_1")),
                ("poundClip", SoundBuilder.Load("Doors/Bash")), ("shout", shout));
            P6.SetArray(chase, "hunters", hunters);
            P6.SetArray(chase, "startPoints", starts);
            return chase;
        }

        internal static void ChaseEnd(ChaseRun chase, Transform p, Vector3 centre, Vector3 size, bool ends = true)
        {
            GameObject go = Trigger(chase.name + (ends ? "_End" : "_Begin"), p, centre, size);
            P6.Set(go.AddComponent<ChaseTrigger>(), ("chase", chase), ("ends", ends));
        }

        /// <summary>A narrow gap in a wall along x at z. The rock or wall around it must leave a hole 0.5 m wide.</summary>
        internal static Squeeze Gap(string name, Transform p, float x, float z, float reach, bool alongX, float height)
        {
            var go = new GameObject(name);
            go.transform.SetParent(p, false);
            go.transform.position = K.V(x, 0f, z);
            var box = go.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, height * 0.5f, 0f);
            box.size = alongX ? new Vector3(0.3f, height, 0.62f) : new Vector3(0.62f, height, 0.3f);
            Vector3 way = alongX ? Vector3.right : Vector3.forward;
            Transform a = K.Node("SideA", go.transform, K.V(x, 0.02f, z) - way * reach), b = K.Node("SideB", go.transform, K.V(x, 0.02f, z) + way * reach);
            var s = go.AddComponent<Squeeze>();
            P6.Set(s, ("prompt", "Squeeze through"), ("sideA", a), ("sideB", b), ("source", Speaker(go, 14f)));
            P6.SetArray(s, "scrapes", HorrorSounds.Clips("Scrape"));
            return s;
        }

        internal static void Checkpoint(Transform p, string id, float x, float z, float yaw, Vector3 size) => K.AddCheckpoint(p, id, K.V(x, 0.02f, z), yaw, size);

        internal static UnityEvent Event(Object target, string field) => P6.GetEvent(target, field);

        /// <summary>A dark pool under somebody.</summary>
        internal static void Blood(Transform p, Vector3 at, float size)
        {
            var m = AssetDatabase.FindAssets("Blood t:Material", new[] { "Assets/_Project" }).Select(AssetDatabase.GUIDToAssetPath).OrderBy(x => x).Select(AssetDatabase.LoadAssetAtPath<Material>).FirstOrDefault(x => x.shader.name.Contains("Decal"));
            if (m == null) return;
            var d = new GameObject("BloodDecal").AddComponent<UnityEngine.Rendering.Universal.DecalProjector>();
            d.transform.SetParent(p, false);
            d.transform.SetPositionAndRotation(at + Vector3.up * 0.3f, Quaternion.Euler(90f, at.x * 97f % 360f, 0f));
            d.material = m;
            d.size = new Vector3(size * 1.4f, size * 1.4f, 0.8f);
            d.pivot = Vector3.zero;
        }

        /// <summary>Dust or smoke that is thrown out once.</summary>
        internal static ParticleSystem Dust(string name, Transform p, Vector3 at, float size, float seconds, Color c, bool playOnAwake)
        {
            var go = new GameObject(name);
            go.transform.SetParent(p, false);
            go.transform.position = at;
            go.transform.rotation = Quaternion.Euler(-90f, 0f, 0f);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule main = ps.main;
            main.loop = false; main.playOnAwake = playOnAwake; main.duration = 1f; main.maxParticles = 120;
            main.startLifetime = new ParticleSystem.MinMaxCurve(seconds * 0.6f, seconds);
            main.startSpeed = new ParticleSystem.MinMaxCurve(size * 0.4f, size * 1.6f);
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.5f, size * 1.4f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f);
            main.startColor = c;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            ParticleSystem.EmissionModule emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 50), new ParticleSystem.Burst(0.25f, 25) });
            ParticleSystem.ShapeModule shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Hemisphere;
            shape.radius = size * 0.4f;
            ParticleSystem.LimitVelocityOverLifetimeModule slow = ps.limitVelocityOverLifetime;
            slow.enabled = true; slow.limit = size * 0.2f; slow.dampen = 0.12f;
            ParticleSystem.ColorOverLifetimeModule fade = ps.colorOverLifetime;
            fade.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.12f), new GradientAlphaKey(0f, 1f) });
            fade.color = g;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = Smoke();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return ps;
        }

        private static Material Smoke()
        {
            const string path = "Assets/_Project/Art/Materials/P25_Smoke.mat", picture = "Assets/_Project/Textures/UI/P25_Puff.png";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m != null) return m;
            const int n = 128;
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false);
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = new Vector2(x - n / 2f, y - n / 2f).magnitude / (n / 2f), noise = Mathf.PerlinNoise(x * 0.05f, y * 0.05f) * 0.6f + Mathf.PerlinNoise(x * 0.13f + 9f, y * 0.13f) * 0.4f;
                    t.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(1f - d) * Mathf.Clamp01(noise * 1.5f - 0.1f)));
                }
            System.IO.File.WriteAllBytes(picture, t.EncodeToPNG());
            Object.DestroyImmediate(t);
            AssetDatabase.ImportAsset(picture);
            var im = (TextureImporter)AssetImporter.GetAtPath(picture);
            im.alphaIsTransparency = true;
            im.SaveAndReimport();
            m = new Material(Shader.Find("Universal Render Pipeline/Particles/Simple Lit"));
            m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(picture));
            m.SetFloat("_Surface", 1f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = 3000;
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        internal static void Finish(Transform root, string mesh)
        {
            var hd = new HashSet<Material> { K.floorMat, K.wallMat, K.tileMat, K.ceilingMat, K.plateMat, K.rustMat, K.paintMat, K.woodMat, K.liftMat, K.doorMat, K.pipeMat, Phase25Drift.Timber };
            BoxUvMesher.Apply(mesh, root.GetComponentsInChildren<MeshRenderer>(true).Where(r => hd.Contains(r.sharedMaterial)));
        }
    }
}

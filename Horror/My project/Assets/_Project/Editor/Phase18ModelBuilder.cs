using System.Linq;
using HorrorGame.Player;
using HorrorGame.Weapons;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace HorrorGame.EditorTools
{
    /// <summary>
    /// Phase 18: real models for the weapons, hands and the player. The weapons themselves are placed by
    /// phases 10 and 15 (through WeaponArt); this adds the body and sorts out its shadow.
    /// Running it rebuilds everything before it too.
    /// </summary>
    public static class Phase18ModelBuilder
    {
        private const string Title = "Phase 18 - Player and weapon models";
        private const uint WorldLayer = 1u;       // the default rendering layer
        private const uint BodyShadowLayer = 2u;  // only the player's own shadow

        [MenuItem("Horror/Build Phase 18 (Everything)")]
        public static void Build()
        {
            if (Run()) EditorUtility.DisplayDialog(Title, "Done. Open the MainMenu scene and press Play.", "OK");
        }

        public static bool Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog(Title, "Stop Play mode first, then run the builder again.", "OK");
                return false;
            }
            ArtImporter.Import();
            if (!Phase16GraphicsBuilder.Run()) return false;
            AddBody();
            Scene scene = EditorSceneManager.OpenScene(Phase6GameLoopBuilder.GameScenePath, OpenSceneMode.Single);
            int lights = LetLightsSeeBody();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            EditorSceneManager.OpenScene(Phase6GameLoopBuilder.MenuScenePath, OpenSceneMode.Single);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Phase 18] Models: player body added, {lights} lights cast its shadow.");
            return true;
        }

        private static void AddBody()
        {
            GameObject prefab = ArtImporter.Prefab("Body");
            if (prefab == null) { Debug.LogWarning("[Phase 18] No body model."); return; }
            GameObject player = PrefabUtility.LoadPrefabContents(Phase6GameLoopBuilder.PlayerPrefabPath);
            try
            {
                Transform old = player.transform.Find("Body");
                if (old != null) Object.DestroyImmediate(old.gameObject);
                GameObject body = Object.Instantiate(prefab, player.transform, false);
                body.name = "Body";
                Phase6GameLoopBuilder.SetLayerRecursively(body, player.layer);
                Transform[] all = body.GetComponentsInChildren<Transform>(true);
                Transform B(string name) => all.First(t => t.name == name);

                body.transform.Find("Shadow").GetComponent<SkinnedMeshRenderer>().renderingLayerMask = BodyShadowLayer;
                body.transform.Find("View").GetComponent<SkinnedMeshRenderer>().renderingLayerMask = WorldLayer | WeaponArt.ViewLayer;
                var c = body.AddComponent<PlayerBody>();
                var so = new SerializedObject(c);
                void Ref(string field, Object value) => so.FindProperty(field).objectReferenceValue = value;
                Ref("motor", player.GetComponent<PlayerMotor>());
                Ref("death", player.GetComponentInChildren<PlayerDeath>(true));
                Ref("cameraRoot", player.transform.Find("CameraRoot"));
                Ref("weapons", player.GetComponentInChildren<WeaponController>(true));
                Ref("viewMesh", body.transform.Find("View").gameObject);
                Ref("hips", B("Hips"));
                Ref("spine", B("Spine"));
                Ref("head", B("Head"));
                void Limb(string field, string upper, string lower, string end)
                {
                    SerializedProperty p = so.FindProperty(field);
                    p.FindPropertyRelative("upper").objectReferenceValue = B(upper);
                    p.FindPropertyRelative("lower").objectReferenceValue = B(lower);
                    p.FindPropertyRelative("end").objectReferenceValue = B(end);
                }
                Limb("leftLeg", "LeftUpLeg", "LeftLeg", "LeftFoot");
                Limb("rightLeg", "RightUpLeg", "RightLeg", "RightFoot");
                Limb("leftArm", "LeftArm", "LeftForeArm", "LeftHand");
                Limb("rightArm", "RightArm", "RightForeArm", "RightHand");
                so.FindProperty("groundMask").intValue = ~((1 << player.layer) | (1 << 2) | LayerMask.GetMask("Enemy", "Corpse", "UI"));
                so.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(player, Phase6GameLoopBuilder.PlayerPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(player);
            }
        }

        /// <summary>
        /// The body's shadow is on its own rendering layer. The level's lights are told to include it;
        /// the flashlight is not, because it shines from inside the body and would see only that.
        /// </summary>
        private static int LetLightsSeeBody()
        {
            int count = 0;
            foreach (Light light in Object.FindObjectsByType<Light>(FindObjectsInactive.Include))
            {
                if (light.shadows == LightShadows.None || light.GetComponentInParent<PlayerMotor>(true) != null) continue;
                UniversalAdditionalLightData data = light.GetUniversalAdditionalLightData();
                data.customShadowLayers = true;
                data.shadowRenderingLayers = WorldLayer | BodyShadowLayer;
                EditorUtility.SetDirty(data);
                count++;
            }
            return count;
        }
    }
}

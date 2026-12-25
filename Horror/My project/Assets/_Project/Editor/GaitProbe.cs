using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Playables;

namespace HorrorGame.EditorTools
{
    /// <summary>
    /// Measures every walk, run and crawl clip on the bodies that use it: how far it travels (which is
    /// how fast the monster should move), and whether the body stays in its place when the game plays it.
    /// </summary>
    public static class GaitProbe
    {
        public static void Run()
        {
            foreach (string name in new[] { "Crawler", "Brute", "Stalker", "Infected" })
            {
                var go = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Project/Prefabs/Enemies/Monsters/{name}.prefab"));
                var anim = go.GetComponentInChildren<Animator>(true);
                float scale = anim.humanScale * anim.transform.localScale.y;
                foreach (AnimationClip clip in anim.runtimeAnimatorController.animationClips.Distinct().Where(c => c.isLooping).OrderBy(c => c.name))
                    Debug.Log($"[Gait] {name} {clip.name}: {clip.length:0.00}s, clip {new Vector2(clip.averageSpeed.x, clip.averageSpeed.z) * scale:F2} m/s, covers {Travel(anim, clip):0.00} m/s, middle strays {Stray(anim, clip):0.00} m");
                Object.DestroyImmediate(go);
            }
        }

        /// <summary>How far the hips get from where the monster is said to be, sideways or along.</summary>
        private static float Stray(Animator anim, AnimationClip clip)
        {
            Transform hips = anim.GetBoneTransform(HumanBodyBones.Hips);
            float far = 0f;
            anim.applyRootMotion = false;
            anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            AnimationPlayableUtilities.PlayClip(anim, clip, out PlayableGraph graph);
            graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            graph.Evaluate(0f);
            for (int i = 0; i <= 80; i++)
            {
                graph.Evaluate(clip.length / 40f);
                Vector3 p = anim.transform.InverseTransformPoint(hips.position) * anim.transform.localScale.y;
                far = Mathf.Max(far, new Vector2(p.x, p.z).magnitude);
            }
            graph.Destroy();
            return far;
        }

        /// <summary>Metres per second the body covers in one loop of the clip (sampling a clip shows its travel).</summary>
        internal static float Travel(Animator anim, AnimationClip clip)
        {
            Transform hips = anim.GetBoneTransform(HumanBodyBones.Hips);
            clip.SampleAnimation(anim.gameObject, 0f);
            Vector3 from = hips.position;
            clip.SampleAnimation(anim.gameObject, clip.length);
            Vector3 way = hips.position - from;
            way.y = 0f;
            return way.magnitude / clip.length;
        }
    }
}

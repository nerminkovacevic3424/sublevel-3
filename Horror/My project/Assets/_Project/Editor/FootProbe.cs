using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Playables;

namespace HorrorGame.EditorTools
{
    /// <summary>How far each monster's lowest point is from the floor while it stands, walks and runs. Zero is on the floor.</summary>
    public static class FootProbe
    {
        public static void Run()
        {
            foreach (string name in new[] { "Infected", "Soldier", "Stalker", "Howler", "Brute", "Overseer", "Warden", "Crawler" })
            {
                var go = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Project/Prefabs/Enemies/Monsters/{name}.prefab"));
                var anim = go.GetComponentInChildren<Animator>();
                anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                var states = ((AnimatorController)anim.runtimeAnimatorController).layers[0].stateMachine.states;
                string text = "";
                foreach (var state in states.Where(s => s.state.name.StartsWith("Locomotion")).Select(s => s.state))
                    foreach (AnimationClip clip in ((BlendTree)state.motion).children.Take(3).Select(c => (AnimationClip)c.motion))
                    {
                        AnimationPlayableUtilities.PlayClip(anim, clip, out PlayableGraph graph);
                        graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
                        float low = 9f, high = -9f, toes = 9f;
                        for (int i = 0; i < 12; i++)
                        {
                            graph.GetRootPlayable(0).SetTime(clip.length * i / 12f);
                            graph.Evaluate(0f);
                            float y = 9f;
                            foreach (string b in new[] { "LeftToeBase", "RightToeBase", "LeftFoot", "RightFoot", "LeftHand", "RightHand" })
                                foreach (Transform t in anim.GetComponentsInChildren<Transform>().Where(t => t.name.EndsWith(":" + b))) y = Mathf.Min(y, t.position.y - go.transform.position.y);
                            toes = Mathf.Min(toes, anim.GetComponentsInChildren<Transform>().Where(t => t.name.EndsWith("ToeBase")).Min(t => t.position.y)); low = Mathf.Min(low, y); high = Mathf.Max(high, y);
                        }
                        text += $" {low:0.00}..{high:0.00} ({toes:0.00})";
                        graph.Destroy();
                    }
                Transform toe = anim.GetComponentsInChildren<Transform>().First(t => t.name.EndsWith(":LeftToeBase"));
                Debug.Log($"[Feet] {name}: scale {anim.transform.localScale.y:0.00}, model y {anim.transform.localPosition.y:0.00}, lowest joint and (toe){text}");
                Object.DestroyImmediate(go);
            }
        }
    }
}

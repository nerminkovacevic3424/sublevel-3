using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.SceneManagement;
using System.Linq;

namespace HorrorGame.EditorTools
{
    /// <summary>Pictures of every monster in every kind of pose, played through its own Animator: Temp/Photos/M_...</summary>
    public static class MonsterPhotos
    {
        public static void Run()
        {
            foreach (string name in new[] { "Infected", "Howler", "Soldier", "Overseer", "Crawler", "Stalker", "Brute", "Warden" })
                using (var stage = new ModelPhotos.Stage(420, 420))
                {
                    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Project/Prefabs/Enemies/Monsters/{name}.prefab");
                    var go = Object.Instantiate(prefab);
                    SceneManager.MoveGameObjectToScene(go, stage.Scene);
                    foreach (Light l in go.GetComponentsInChildren<Light>()) l.enabled = false;
                    var anim = go.GetComponentInChildren<Animator>();
                    anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                    stage.Camera.transform.position = new Vector3(1.9f, 1.3f, 3f);
                    stage.Camera.transform.LookAt(new Vector3(0f, name == "Crawler" ? 0.6f : 1.05f, 0f));
                    stage.Camera.fieldOfView = 46f;
                    var c = (AnimatorController)anim.runtimeAnimatorController;
                    var states = c.layers[0].stateMachine.states;
                    var tree = (BlendTree)states.First(s => s.state.name == "Locomotion0").state.motion;
                    var attack = (AnimationClip)states.First(s => s.state.name == "Attack0").state.motion;
                    int shot = 0;
                    foreach ((AnimationClip clip, float at) in new[] { ((AnimationClip)tree.children[0].motion, 0.2f), ((AnimationClip)tree.children[1].motion, 0.3f), ((AnimationClip)tree.children[2].motion, 0.35f), (attack, 0.42f) })
                    {
                        AnimationPlayableUtilities.PlayClip(anim, clip, out PlayableGraph graph);
                        graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
                        graph.Evaluate(clip.length * at);
                        stage.Save($"M_{name}_{shot++}");
                        foreach (SkinnedMeshRenderer s in go.GetComponentsInChildren<SkinnedMeshRenderer>()) s.forceRenderingOff = false;
                        graph.Destroy();
                    }
                }
        }
    }
}

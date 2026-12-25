using System.Collections.Generic;
using System.IO;
using System.Linq;
using HorrorGame.Events;
using HorrorGame.Story;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HorrorGame.EditorTools
{
    /// <summary>Photographs every shot of the scenes without playing (Temp/Shots): one picture a third of the way in. Changes nothing.</summary>
    public static class ScenePhotos
    {
        private const string Folder = "Temp/Shots";

        public static void All() => Take("");

        /// <summary>Only scenes whose name contains one of the words in Temp/shots.txt.</summary>
        public static void Some() => Take(File.ReadAllText("Temp/shots.txt").Trim());

        private static void Take(string only)
        {
            EditorSceneManager.OpenScene(Phase6GameLoopBuilder.GameScenePath, OpenSceneMode.Single);
            Directory.CreateDirectory(Folder);
            var list = new List<(string, Object, string)> { ("Intro", Object.FindAnyObjectByType<IntroSequence>(FindObjectsInactive.Include), "waking") };
            foreach (Cutscene c in Object.FindObjectsByType<Cutscene>(FindObjectsInactive.Include).OrderBy(c => c.name)) list.Add((c.name, c, "shots"));

            var go = new GameObject("PhotoCam") { hideFlags = HideFlags.HideAndDontSave };
            var cam = go.AddComponent<Camera>();
            cam.nearClipPlane = 0.02f;
            var target = new RenderTexture(640, 360, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
            cam.targetTexture = target;
            var tex = new Texture2D(640, 360, TextureFormat.RGB24, false);
            GameObject self = Object.FindAnyObjectByType<Player.PlayerMotor>().gameObject;
            self.SetActive(false); // the game hides the player during a scene
            foreach ((string name, Object from, string field) in list)
            {
                if (only.Length > 0 && !only.Split(' ').Any(name.Contains)) continue;
                SerializedProperty shots = new SerializedObject(from).FindProperty(field);
                for (int i = 0; i < shots.arraySize; i++)
                {
                    var s = (IntroSequence.Shot)shots.GetArrayElementAtIndex(i).boxedValue;
                    if (!s.showWorld) continue;
                    const float k = 0.35f;
                    foreach (GameObject g in s.show) if (g != null) { g.SetActive(true); Pose(g, s.seconds * k); }
                    Vector3 at = Vector3.Lerp(s.from, s.to, k), look = Vector3.Lerp(s.lookFrom, s.lookTo, k);
                    go.transform.SetPositionAndRotation(at, Quaternion.LookRotation(look - at) * Quaternion.Euler(0f, 0f, s.roll));
                    cam.fieldOfView = s.fieldOfView > 0f ? s.fieldOfView : 60f;
                    cam.Render();
                    RenderTexture.active = target;
                    tex.ReadPixels(new Rect(0, 0, 640, 360), 0, 0);
                    RenderTexture.active = null;
                    File.WriteAllBytes($"{Folder}/{name}_{i:00}.png", tex.EncodeToPNG());
                    foreach (GameObject g in s.show) if (g != null) g.SetActive(false);
                }
            }
            Object.DestroyImmediate(go);
            Object.DestroyImmediate(target);
            Object.DestroyImmediate(tex);
            EditorSceneManager.OpenScene(Phase6GameLoopBuilder.GameScenePath, OpenSceneMode.Single); // as it was
        }

        /// <summary>What stands close to the first look of the game (written to the log).</summary>
        public static void Near()
        {
            EditorSceneManager.OpenScene(Phase6GameLoopBuilder.GameScenePath, OpenSceneMode.Single);
            Debug.Log("[Shots] " + string.Join(" | ", Object.FindObjectsByType<Renderer>().Where(r => r.bounds.SqrDistance(Phase22Forest.WakeEye) < 6f).Select(r => $"{r.transform.root.name}/{r.transform.parent?.name}/{r.name} {r.bounds.center}")));
        }

        /// <summary>Where a walking figure has got to by then, in the middle of a step.</summary>
        private static void Pose(GameObject g, float time)
        {
            if (!g.TryGetComponent(out WalkingFigure w)) return;
            var so = new SerializedObject(w);
            Vector3 from = so.FindProperty("from").vector3Value, to = so.FindProperty("to").vector3Value;
            float speed = so.FindProperty("speed").floatValue, gone = Mathf.Max(0f, time - so.FindProperty("wait").floatValue) * speed;
            g.transform.position = Vector3.MoveTowards(from, to, gone);
            if ((to - from).sqrMagnitude > 0.01f) g.transform.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(to - from, Vector3.up));
            bool walks = gone > 0f && gone < Vector3.Distance(from, to);
            var animator = g.GetComponentInChildren<Animator>();
            if (animator == null || animator.runtimeAnimatorController == null) return;
            AnimationClip[] clips = animator.runtimeAnimatorController.animationClips;
            AnimationClip clip = clips.FirstOrDefault(c => c.name.ToLower().Contains(walks ? "walk" : "idle")) ?? clips.FirstOrDefault();
            if (clip == null) return;
            Vector3 p = animator.transform.localPosition;
            Quaternion r = animator.transform.localRotation;
            clip.SampleAnimation(animator.gameObject, Mathf.Repeat(time, clip.length));
            animator.transform.localPosition = p;
            animator.transform.localRotation = r;
        }
    }
}

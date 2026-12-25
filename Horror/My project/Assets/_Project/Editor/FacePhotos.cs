using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HorrorGame.EditorTools
{
    /// <summary>Close-ups of every monster's face from the front and the side, to check that the glowing eyes sit in it: Temp/Photos/E_...</summary>
    public static class FacePhotos
    {
        public static void Run()
        {
            foreach (string name in new[] { "Infected", "Soldier", "Stalker", "Crawler", "Brute", "Howler", "Overseer", "Warden" })
                using (var stage = new ModelPhotos.Stage(420, 420))
                {
                    var go = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Project/Prefabs/Enemies/Monsters/{name}.prefab"));
                    SceneManager.MoveGameObjectToScene(go, stage.Scene);
                    foreach (Light l in go.GetComponentsInChildren<Light>()) l.enabled = false;
                    Transform[] eyes = go.GetComponentsInChildren<Transform>().Where(t => t.name == "Eye_L" || t.name == "Eye_R").ToArray();
                    Vector3 middle = (eyes[0].position + eyes[1].position) * 0.5f;
                    Vector3 up = eyes[0].parent.up, side = (eyes[1].position - eyes[0].position).normalized, front = Vector3.Cross(side, up).normalized;
                    if (Vector3.Dot(front, middle - eyes[0].parent.position) < 0f) front = -front;
                    int n = 0;
                    foreach (Vector3 from in new[] { front, side })
                    {
                        stage.Camera.transform.position = middle + from * 0.9f;
                        stage.Camera.transform.LookAt(middle, up);
                        stage.Camera.fieldOfView = 34f;
                        stage.Save($"E_{name}_{n++}");
                    }
                }
        }
    }
}

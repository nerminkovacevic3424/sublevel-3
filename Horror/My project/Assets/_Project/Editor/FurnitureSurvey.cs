using System.IO;
using System.Text;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HorrorGame.EditorTools
{
    /// <summary>Writes a list of every box-shaped object in the game scene to Temp/survey.txt (path, centre, size, material).</summary>
    public static class FurnitureSurvey
    {
        public static void Run()
        {
            EditorSceneManager.OpenScene(Phase6GameLoopBuilder.GameScenePath, OpenSceneMode.Single);
            var text = new StringBuilder();
            foreach (MeshRenderer r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include))
            {
                Bounds b = r.bounds;
                string path = r.name;
                for (Transform t = r.transform.parent; t != null; t = t.parent) path = t.name + "/" + path;
                text.AppendLine($"{path}|{b.center.x:0.00},{b.center.y:0.00},{b.center.z:0.00}|{b.size.x:0.00},{b.size.y:0.00},{b.size.z:0.00}|{(r.sharedMaterial != null ? r.sharedMaterial.name : "-")}|{(r.GetComponent<Collider>() != null ? "C" : "-")}{(r.enabled && r.gameObject.activeInHierarchy ? "" : "off")}");
            }
            File.WriteAllText("Temp/survey.txt", text.ToString());
        }
    }
}

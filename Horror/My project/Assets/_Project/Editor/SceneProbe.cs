using System.Linq;
using HorrorGame.Interaction;
using HorrorGame.Player;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HorrorGame.EditorTools
{
    /// <summary>Prints what stands near a point: used to chase misplaced objects.</summary>
    public static class SceneProbe
    {
        public static void Near()
        {
            EditorSceneManager.OpenScene(Phase6GameLoopBuilder.GameScenePath);
            Transform door = Object.FindObjectsByType<Door>(FindObjectsInactive.Include).First(d => d.name == "Door_Generator").transform;
            Dump("generator door", door.position + Vector3.up * 1.2f, 1.6f, 0f);
            Dump("storeroom crawler", new Vector3(-5.8f, 0.3f, 19.2f), 1.3f, 0f);
            Dump("cage crawler", new Vector3(75.5f, 0.3f, 6.3f), 1.1f, 0f);
            foreach (Light l in Object.FindAnyObjectByType<PlayerMotor>().GetComponentsInChildren<Light>(true))
                Debug.Log($"[Probe] light {Path(l.transform)} {l.type} pos {l.transform.position - Camera.main.transform.position} angle {l.spotAngle}/{l.innerSpotAngle} int {l.intensity} range {l.range}");
        }

        /// <summary>Rooms, doors, hiding places, lamps and scares with their positions.</summary>
        public static void Layout()
        {
            EditorSceneManager.OpenScene(Phase6GameLoopBuilder.GameScenePath);
            var map = UnityEditor.AssetDatabase.LoadAssetAtPath<Map.MapData>("Assets/_Project/Settings/MapData.asset");
            foreach (var level in map.levels)
            {
                Debug.Log($"[Lay] == {level.name}");
                for (int r = 1; r <= level.rooms.Length; r++)
                {
                    float x0 = 999f, x1 = -999f, z0 = 999f, z1 = -999f;
                    for (float x = level.origin.x; x < level.origin.x + 42f; x += 0.2f)
                        for (float z = level.origin.y; z < level.origin.y + 42f; z += 0.2f)
                            if (map.RoomAt(System.Array.IndexOf(map.levels, level), new Vector3(x, 0f, z)) == r)
                            { x0 = Mathf.Min(x0, x); x1 = Mathf.Max(x1, x); z0 = Mathf.Min(z0, z); z1 = Mathf.Max(z1, z); }
                    Debug.Log($"[Lay] room {level.rooms[r - 1].name}: x {x0:0.0}..{x1:0.0} z {z0:0.0}..{z1:0.0}");
                }
            }
            foreach (Door d in Object.FindObjectsByType<Door>(FindObjectsInactive.Include)) Debug.Log($"[Lay] door {d.name} {d.transform.position:F1}");
            foreach (HidingSpot h in Object.FindObjectsByType<HidingSpot>()) Debug.Log($"[Lay] hide {h.name} {h.transform.position:F1} facing {h.transform.forward:F0}");
            foreach (Events.ScareEvent s in Object.FindObjectsByType<Events.ScareEvent>(FindObjectsInactive.Include)) Debug.Log($"[Lay] scare {s.name} {s.transform.position:F1}");
            foreach (AI.EnemyBrain s in Object.FindObjectsByType<AI.EnemyBrain>(FindObjectsInactive.Include)) Debug.Log($"[Lay] monster {s.name} {s.transform.position:F1} {s.gameObject.activeSelf}");
            foreach (Light l in Object.FindObjectsByType<Light>()) if (l.shadows != LightShadows.None && l.type != LightType.Directional) Debug.Log($"[Lay] lamp {Path(l.transform)} {l.transform.position:F1}");
            Debug.Log($"[Lay] player {Object.FindAnyObjectByType<PlayerMotor>().transform.position} {Object.FindAnyObjectByType<PlayerMotor>().transform.eulerAngles.y}");
        }

        private static void Dump(string label, Vector3 at, float radius, float minY)
        {
            foreach (Renderer r in Object.FindObjectsByType<Renderer>())
                if (r.bounds.SqrDistance(at) < radius * radius && r.bounds.size.magnitude < 9f)
                    Debug.Log($"[Probe] {label}: {Path(r.transform)} {r.bounds.center:F2} size {r.bounds.size:F2} col {r.GetComponentInParent<Collider>() != null}");
        }

        private static string Path(Transform t) => t.parent == null ? t.name : Path(t.parent) + "/" + t.name;
    }
}

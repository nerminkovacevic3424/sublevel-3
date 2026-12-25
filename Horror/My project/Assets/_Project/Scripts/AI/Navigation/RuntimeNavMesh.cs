using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace HorrorGame.AI
{
    /// <summary>
    /// Builds the walkable NavMesh for everything inside its box when the scene starts (a few
    /// milliseconds for this level), using Unity's built-in AI module: no package needed.
    /// Only static level colliders count: triggers, moving physics objects and doors (anything
    /// with a NavMeshObstacle) are skipped.
    /// Agent size here is what fits through gaps: height 1.0 lets enemies squeeze through
    /// the 1.2 m vent. Select it to see the box in the Scene view.
    /// For bigger levels later you can swap this for the AI Navigation package's NavMeshSurface.
    /// </summary>
    [DefaultExecutionOrder(-500)]
    public class RuntimeNavMesh : MonoBehaviour
    {
        [Tooltip("Size of the box (centred on this object) to build in.")]
        [SerializeField] private Vector3 size = new Vector3(12f, 3.4f, 38f);
        [Tooltip("Layers whose colliders are walkable ground or obstacles. Usually just Default.")]
        [SerializeField] private LayerMask includeLayers = 1;
        [SerializeField] private float agentRadius = 0.35f;
        [Tooltip("Lowest gap enemies can pass under.")]
        [SerializeField] private float agentHeight = 1f;
        [Tooltip("Highest step enemies can climb.")]
        [SerializeField] private float stepHeight = 0.35f;
        [SerializeField] private float maxSlope = 45f;

        [Tooltip("0 = fine enough for rooms. Large open ground can use 0.2 and builds much faster.")]
        [SerializeField] private float voxelSize;

        private NavMeshDataInstance instance;

        private void Awake() => Build();

        private void OnDestroy()
        {
            if (instance.valid) instance.Remove();
        }

        private void Build()
        {
            var bounds = new Bounds(transform.position, size);
            var sources = new List<NavMeshBuildSource>();
            NavMeshBuilder.CollectSources(bounds, includeLayers, NavMeshCollectGeometry.PhysicsColliders, 0,
                new List<NavMeshBuildMarkup>(), sources);

            // Skip triggers (pickups, checkpoints) and things that get knocked around (crates).
            sources.RemoveAll(source =>
            {
                var collider = source.component as Collider;
                if (collider == null) return false;
                if (collider.isTrigger) return true;
                // Doors carve their own hole while locked (NavMeshObstacle), so the floor under them stays walkable.
                if (collider.GetComponentInParent<NavMeshObstacle>(true) != null) return true;
                Rigidbody body = collider.attachedRigidbody;
                return body != null && !body.isKinematic;
            });

            // Furniture: in the way, but never something to stand on.
            for (int i = 0; i < sources.Count; i++)
            {
                NavMeshBuildSource source = sources[i];
                if (source.component == null || source.component.GetComponentInParent<NotWalkable>() == null) continue;
                source.area = 1; // Unity's built-in "Not Walkable"
                sources[i] = source;
            }

            NavMeshBuildSettings settings = NavMesh.GetSettingsByID(0);
            settings.agentRadius = agentRadius;
            settings.agentHeight = agentHeight;
            settings.agentClimb = stepHeight;
            settings.agentSlope = maxSlope;
            if (voxelSize > 0f) { settings.overrideVoxelSize = true; settings.voxelSize = voxelSize; }

            var localBounds = new Bounds(Vector3.zero, size);
            NavMeshData data = NavMeshBuilder.BuildNavMeshData(settings, sources, localBounds, transform.position, Quaternion.identity);
            if (data == null)
            {
                Debug.LogWarning("RuntimeNavMesh: building failed (nothing walkable in the box?).", this);
                return;
            }
            instance = NavMesh.AddNavMeshData(data, transform.position, Quaternion.identity);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.2f, 0.6f, 1f, 0.5f);
            Gizmos.DrawWireCube(transform.position, size);
        }
    }
}

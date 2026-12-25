using System.Collections.Generic;
using System.Linq;
using HorrorGame.Healing;
using HorrorGame.Interaction;
using HorrorGame.Lighting;
using HorrorGame.Weapons;
using UnityEditor;
using UnityEngine;

namespace HorrorGame.EditorTools
{
    /// <summary>
    /// Makes every pickup lie on what is under it: out of crates and tables it was sunk into,
    /// down from thin air. Runs last in the builder chain, when the final models are in place.
    /// Wall-mounted things (the fire axe, notes pinned to walls) are left alone.
    /// </summary>
    internal static class PickupSettler
    {
        private const float MaxLift = 1.5f, MaxDrop = 2.5f;

        internal static int Run()
        {
            Physics.SyncTransforms();
            int moved = 0;
            foreach (Transform t in All())
            {
                if (!ModelBounds(t, out Bounds b) || (IsWallMounted(t, b))) continue;
                List<Collider> own = t.GetComponentsInChildren<Collider>(true).Where(c => c.enabled).ToList();
                foreach (Collider c in own) c.enabled = false;
                Physics.SyncTransforms();

                // Climb out of anything solid, then find the surface below.
                Vector3 from = b.center;
                float top = from.y + MaxLift;
                while (from.y < top && Physics.CheckSphere(from, 0.015f, ~0, QueryTriggerInteraction.Ignore)) from.y += 0.03f;
                if (Physics.Raycast(from, Vector3.down, out RaycastHit hit, MaxDrop, ~0, QueryTriggerInteraction.Ignore))
                {
                    float delta = hit.point.y + 0.002f - b.min.y;
                    if (Mathf.Abs(delta) > 0.008f)
                    {
                        t.position += Vector3.up * delta;
                        moved++;
                        if (Mathf.Abs(delta) > 0.05f) Debug.Log($"[Settle] {t.name} moved {delta:+0.00;-0.00} m onto {hit.collider.name} at {t.position}.");
                    }
                }
                else Debug.LogWarning($"[Settle] Nothing under {t.name} at {t.position}.");
                foreach (Collider c in own) c.enabled = true;
                WidenTouch(t);
                EditorUtility.SetDirty(t);
            }
            Physics.SyncTransforms();
            return moved;
        }

        /// <summary>Walk-over pickups: within arm's reach is close enough, also from the edge of a table.</summary>
        private static void WidenTouch(Transform t)
        {
            var box = t.GetComponent<BoxCollider>();
            if (box == null || !box.isTrigger || t.GetComponent<Interactable>() != null) return;
            Vector3 s = t.lossyScale;
            box.size = new Vector3(1.2f / s.x, 0.8f / s.y, 1.2f / s.z);
            box.center = new Vector3(0f, 0.2f / s.y, 0f);
            EditorUtility.SetDirty(box);
        }

        private static IEnumerable<Transform> All()
        {
            foreach (System.Type type in new[] { typeof(WeaponPickup), typeof(ItemPickup), typeof(NotePickup), typeof(AmmoPickup), typeof(MedkitPickup), typeof(BatteryPickup) })
                foreach (Object o in Object.FindObjectsByType(type, FindObjectsInactive.Include))
                    yield return ((Component)o).transform;
        }

        private static bool ModelBounds(Transform t, out Bounds bounds)
        {
            bounds = default;
            bool any = false;
            foreach (MeshRenderer r in t.GetComponentsInChildren<MeshRenderer>())
            {
                if (!r.enabled) continue;
                if (any) bounds.Encapsulate(r.bounds);
                else bounds = r.bounds;
                any = true;
            }
            return any;
        }

        private static bool IsWallMounted(Transform t, Bounds b) =>
            t.name.Contains("Axe") || (t.GetComponent<NotePickup>() != null && b.size.y > 0.15f);
    }
}

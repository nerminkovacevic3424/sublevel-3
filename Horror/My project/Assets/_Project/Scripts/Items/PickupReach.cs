using UnityEngine;

namespace HorrorGame.Items
{
    /// <summary>
    /// Walk-over pickups have a trigger wide enough to grab things off a table. This check keeps
    /// that from working through walls and doors: the player's head must have a clear line to the item.
    /// </summary>
    public static class PickupReach
    {
        public static bool Clear(Vector3 item, Collider player)
        {
            Vector3 head = player.bounds.center;
            head.y = player.bounds.max.y - 0.2f; // follows crouching
            return ClearFrom(head, item, player.transform.root);
        }

        public static bool ClearFrom(Vector3 head, Vector3 item, Transform ignoreRoot = null) =>
            !Physics.Linecast(head, item + Vector3.up * 0.1f, out RaycastHit hit, ~0, QueryTriggerInteraction.Ignore)
            || (ignoreRoot != null && hit.transform.IsChildOf(ignoreRoot));
    }
}

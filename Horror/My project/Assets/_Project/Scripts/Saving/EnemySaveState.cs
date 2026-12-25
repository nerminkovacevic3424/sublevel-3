using HorrorGame.AI;
using HorrorGame.Core;
using UnityEngine;

namespace HorrorGame.Saving
{
    /// <summary>
    /// Makes killed enemies stay dead across checkpoints and saves: when the enemy dies it tells
    /// the GameManager, which then saves this entity as removed (the corpse may be cleaned up
    /// later, so the death is remembered at the moment it happens). Needs a SaveableEntity.
    /// </summary>
    [RequireComponent(typeof(SaveableEntity))]
    public class EnemySaveState : MonoBehaviour
    {
        [SerializeField] private EnemyBrain brain;
        [SerializeField] private SaveableEntity entity;

        private bool reported;

        private void Awake()
        {
            if (brain == null) brain = GetComponent<EnemyBrain>();
            if (entity == null) entity = GetComponent<SaveableEntity>();
        }

        private void Update()
        {
            // A cheap bool check; the component switches itself off once the death is reported.
            if (reported || brain == null || !brain.IsDead) return;
            reported = true;
            if (GameManager.Instance != null) GameManager.Instance.MarkRemoved(entity.Id);
            enabled = false;
        }
    }
}

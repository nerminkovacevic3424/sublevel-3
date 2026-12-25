using System;
using System.Collections;
using HorrorGame.AI;
using HorrorGame.Combat;
using HorrorGame.Interaction;
using HorrorGame.Lighting;
using HorrorGame.Weapons;
using UnityEngine;

namespace HorrorGame.Player
{
    /// <summary>
    /// Climbs into and out of hiding spots. While hidden the player can only look around a little;
    /// monsters can't see them, unless one watched them go in: it comes and drags them out.
    /// </summary>
    public class PlayerHiding : MonoBehaviour
    {
        [SerializeField] private PlayerMotor motor;
        [SerializeField] private PlayerLook look;
        [SerializeField] private HeadBob headBob;
        [SerializeField] private CharacterController controller;
        [SerializeField] private WeaponController weapons;
        [SerializeField] private Flashlight flashlight;
        [SerializeField] private PlayerInteractor interactor;
        [SerializeField] private Health health;
        [SerializeField] private Transform cameraRoot;

        [Header("Feel")]
        [SerializeField] private float moveTime = 0.55f;
        [Tooltip("A monster that saw the player within this many seconds knows where they went.")]
        [SerializeField] private float witnessTime = 0.8f;
        [SerializeField] private float dragDamage = 25f;
        [SerializeField] private float dragShake = 0.9f;
        [SerializeField] private AudioSource voice;
        [SerializeField] private AudioClip dragClip;

        private bool busy;
        private float standingEye;

        /// <summary>The spot the player is in, or null.</summary>
        public HidingSpot Spot { get; private set; }
        public bool IsHidden => Spot != null && !busy;
        /// <summary>0-1: how far into the spot the view is (for the screen overlay).</summary>
        public float Blend { get; private set; }
        public event Action<bool> HiddenChanged;

        private void OnEnable() => health.Died += OnDied;
        private void OnDisable() => health.Died -= OnDied;

        public void Enter(HidingSpot spot)
        {
            if (busy || Spot != null || spot == null || !health.IsAlive || !motor.enabled) return;
            StartCoroutine(EnterRoutine(spot));
        }

        public void Leave()
        {
            if (busy || Spot == null) return;
            StartCoroutine(LeaveRoutine(moveTime));
        }

        /// <summary>Found: hauled out of the spot, hurt, in front of the monster.</summary>
        public void DragOut(GameObject by)
        {
            if (busy || Spot == null) return;
            if (voice != null && dragClip != null) voice.PlayOneShot(dragClip);
            look.AddShake(dragShake);
            Vector3 direction = Spot.Exit.position - transform.position;
            health.TakeDamage(new DamageInfo(dragDamage * Core.Difficulty.Damage, transform.position + Vector3.up, direction.normalized, direction.normalized, 0f, by));
            if (Spot != null && health.IsAlive) StartCoroutine(LeaveRoutine(0.25f));
        }

        private void Update()
        {
            if (Spot == null) return;
            // Healing and menus lower and raise the weapons themselves; keep them down in here.
            if (!weapons.IsBlocked) weapons.SetBlocked(true);
            if (flashlight.IsOn) flashlight.SetCharge(flashlight.Charge, false);
        }

        private IEnumerator EnterRoutine(HidingSpot spot)
        {
            busy = true;
            Spot = spot;
            spot.Occupied = true;
            interactor.Hold(spot);
            motor.Halt();
            motor.enabled = false;
            controller.enabled = false;
            if (headBob != null) headBob.enabled = false;
            weapons.SetBlocked(true);
            standingEye = cameraRoot.localPosition.y;

            spot.Swing(true, 0.3f);
            yield return Move(spot.Inside.position, spot.Inside.eulerAngles.y, spot.EyeHeight, moveTime, 1f);
            spot.Swing(false, 0.25f);
            if (spot.Slats) spot.ShowDoors(false);
            look.SetLimits(spot.Inside.eulerAngles.y, spot.LookRange, spot.Slats ? 14f : 10f);

            // Whoever was watching saw it.
            var monsters = EnemyRegistry.All;
            for (int i = 0; i < monsters.Count; i++)
            {
                EnemyBrain m = monsters[i];
                if (m != null && !m.IsDead && m.Perception.Awareness >= 1f && Time.time - m.Perception.LastSeenTime < witnessTime + moveTime)
                    m.Perception.SawHiding = true;
            }
            busy = false;
            HiddenChanged?.Invoke(true);
        }

        private IEnumerator LeaveRoutine(float time)
        {
            busy = true;
            HidingSpot spot = Spot;
            spot.ShowDoors(true);
            spot.Swing(true, time * 0.5f);
            look.ClearLimits();
            Vector3 to = spot.Exit.position;
            yield return Move(to, look.transform.eulerAngles.y, standingEye, time, 0f);
            spot.Swing(false, 0.6f);
            Release(spot);
            motor.enabled = true;
            if (headBob != null) headBob.enabled = true;
            weapons.SetBlocked(false);
        }

        private void Release(HidingSpot spot)
        {
            controller.enabled = true;
            spot.Occupied = false;
            interactor.Hold(null);
            Spot = null;
            busy = false;
            Blend = 0f;
            var monsters = EnemyRegistry.All;
            for (int i = 0; i < monsters.Count; i++)
                if (monsters[i] != null) monsters[i].Perception.SawHiding = false;
            HiddenChanged?.Invoke(false);
        }

        private IEnumerator Move(Vector3 position, float yaw, float eye, float time, float blend)
        {
            Vector3 fromPosition = transform.position;
            float fromYaw = transform.eulerAngles.y, fromPitch = look.Pitch, fromEye = cameraRoot.localPosition.y, fromBlend = Blend;
            for (float t = 0f; t < 1f;)
            {
                t = Mathf.Min(1f, t + Time.deltaTime / Mathf.Max(time, 0.01f));
                float s = Mathf.SmoothStep(0f, 1f, t);
                transform.position = Vector3.Lerp(fromPosition, position, s);
                look.SetView(Mathf.LerpAngle(fromYaw, yaw, s), Mathf.Lerp(fromPitch, 0f, s));
                Vector3 p = cameraRoot.localPosition;
                p.y = Mathf.Lerp(fromEye, eye, s);
                cameraRoot.localPosition = p;
                Blend = Mathf.Lerp(fromBlend, blend, s);
                yield return null;
            }
        }

        private void OnDied()
        {
            if (Spot == null) return;
            StopAllCoroutines();
            HidingSpot spot = Spot;
            spot.ShowDoors(true);
            spot.Swing(true, 0.2f);
            look.ClearLimits();
            transform.position = spot.Exit.position;
            Release(spot);
        }
    }
}

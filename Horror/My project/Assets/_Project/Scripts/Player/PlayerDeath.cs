using System;
using System.Collections;
using HorrorGame.Combat;
using HorrorGame.Healing;
using HorrorGame.Weapons;
using UnityEngine;

namespace HorrorGame.Player
{
    /// <summary>
    /// What happens when the player's Health hits zero: input and movement stop, the weapon
    /// drops away and the camera falls to the floor with a tilt. The DeathScreenUI listens to
    /// Died and handles the fade and the "Load last checkpoint" button.
    /// </summary>
    public class PlayerDeath : MonoBehaviour
    {
        [SerializeField] private VitalsSettings settings;
        [SerializeField] private Health health;
        [SerializeField] private PlayerInputHandler input;
        [SerializeField] private PlayerMotor motor;
        [SerializeField] private PlayerLook look;
        [SerializeField] private HeadBob headBob;
        [SerializeField] private WeaponController weapons;
        [SerializeField] private PlayerMedkits medkits;
        [Tooltip("CameraRoot: lowered to the floor on death.")]
        [SerializeField] private Transform cameraRoot;
        [SerializeField] private AudioSource audioSource;
        [Tooltip("Camera height above the player's feet once it has fallen.")]
        [SerializeField] private float fallenEyeHeight = 0.25f;
        [SerializeField] private float fallDuration = 0.9f;

        /// <summary>Raised once when the player dies (after controls are disabled).</summary>
        public event Action Died;

        public bool IsDead { get; private set; }

        private void OnEnable() => health.Died += OnDied;
        private void OnDisable() => health.Died -= OnDied;

        private void OnDied()
        {
            if (IsDead) return;
            IsDead = true;

            if (medkits != null) medkits.Cancel();
            if (weapons != null) weapons.SetBlocked(true);
            input.SetInputEnabled(false);
            // Disabled so they stop writing to the camera rig while it falls.
            motor.enabled = false;
            look.enabled = false;
            if (headBob != null) headBob.enabled = false;

            if (settings.deathClip != null && audioSource != null) audioSource.PlayOneShot(settings.deathClip);

            StartCoroutine(FallRoutine());
            Died?.Invoke();
        }

        private IEnumerator FallRoutine()
        {
            Vector3 startPos = cameraRoot.localPosition;
            Quaternion startRot = cameraRoot.localRotation;
            Vector3 endPos = new Vector3(startPos.x, fallenEyeHeight, startPos.z);
            // Fall sideways and look slightly up, like collapsing onto your side.
            Quaternion endRot = Quaternion.Euler(-20f, startRot.eulerAngles.y, 75f);

            for (float t = 0f; t < 1f; t += Time.deltaTime / Mathf.Max(fallDuration, 0.01f))
            {
                float ease = t * t; // accelerate like gravity
                cameraRoot.localPosition = Vector3.Lerp(startPos, endPos, ease);
                cameraRoot.localRotation = Quaternion.Slerp(startRot, endRot, ease);
                yield return null;
            }
            cameraRoot.localPosition = endPos;
            cameraRoot.localRotation = endRot;
        }
    }
}

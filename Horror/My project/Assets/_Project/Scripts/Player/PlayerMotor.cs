using System;
using UnityEngine;

namespace HorrorGame.Player
{
    /// <summary>
    /// CharacterController-based movement: slow walk by default, stamina-limited
    /// sprint, crouch (hold or toggle), jump, gravity and a sphere ground check.
    /// Other scripts (head bob, footsteps, later the AI hearing system) read its
    /// public state instead of recalculating it.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    [RequireComponent(typeof(PlayerInputHandler))]
    [RequireComponent(typeof(PlayerStamina))]
    public class PlayerMotor : MonoBehaviour
    {
        [SerializeField] private PlayerSettings settings;

        [Tooltip("Empty child at eye height. Its height follows crouching; PlayerLook pitches it.")]
        [SerializeField] private Transform cameraRoot;

        [Tooltip("Layers the player can stand on. Exclude the Player layer.")]
        [SerializeField] private LayerMask groundMask = ~0;

        [Tooltip("Off = hold to crouch. On = press to toggle.")]
        [SerializeField] private bool crouchIsToggle = false;

        public bool IsGrounded { get; private set; }
        public bool IsSprinting { get; private set; }
        public bool IsCrouching { get; private set; }
        /// <summary>Set by WeaponController: aiming slows the walk and stops sprinting.</summary>
        public bool IsAiming { get; set; }
        public bool IsMoving => HorizontalSpeed > 0.1f;
        public float HorizontalSpeed { get; private set; }
        public Vector3 HorizontalVelocity => horizontalVelocity;

        /// <summary>Raised when the player touches down. Argument: downward speed at impact (m/s, positive).</summary>
        public event Action<float> Landed;
        public event Action Jumped;

        private CharacterController controller;
        private PlayerInputHandler input;
        private PlayerStamina stamina;

        private Vector3 horizontalVelocity;
        private float verticalVelocity;
        private float currentHeight;
        private bool wantsCrouch;

        // Falling out of the level: no drop in the game is anywhere near this deep.
        private const float LostDepth = 15f;
        private const float SafeInterval = 0.5f;
        private Vector3 safeSpot, newerSpot; // two samples, so the one used is never the moment something went wrong
        private bool hasSafeSpot;
        private float nextSafeSample;

        private const float MonsterPushSpeed = 1.5f;

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            input = GetComponent<PlayerInputHandler>();
            stamina = GetComponent<PlayerStamina>();

            currentHeight = settings.standingHeight;
            ApplyHeight(currentHeight);

            // The limbs of living monsters are moving colliders. Solid ones squeeze the player out in any
            // direction, even down through the floor, so KeepOutOfMonsters does it sideways instead.
            int player = LayerMask.NameToLayer("Player"), enemy = LayerMask.NameToLayer("Enemy");
            if (player >= 0 && enemy >= 0) Physics.IgnoreLayerCollision(player, enemy, true);
        }

        private void Update()
        {
            float dt = Time.deltaTime;

            UpdateGroundCheck();
            UpdateCrouch(dt);
            UpdateHorizontal(dt);
            UpdateVertical(dt);

            Vector3 motion = KeepOutOfMonsters(horizontalVelocity) + Vector3.up * verticalVelocity;
            CollisionFlags flags = controller.Move(motion * dt);

            // Bonk: stop rising when the head hits a ceiling.
            if ((flags & CollisionFlags.Above) != 0 && verticalVelocity > 0f)
                verticalVelocity = 0f;

            Vector3 v = controller.velocity;
            HorizontalSpeed = new Vector2(v.x, v.z).magnitude;
            CatchFall();
        }

        /// <summary>Dead stop, for when something else takes over the player (hiding).</summary>
        public void Halt()
        {
            horizontalVelocity = Vector3.zero;
            verticalVelocity = 0f;
            HorizontalSpeed = 0f;
            IsSprinting = false;
        }

        /// <summary>Stops the player walking through living monsters, and eases them apart if they overlap.</summary>
        private Vector3 KeepOutOfMonsters(Vector3 velocity)
        {
            var monsters = AI.EnemyRegistry.All;
            Vector3 here = transform.position;
            for (int i = 0; i < monsters.Count; i++)
            {
                AI.EnemyBrain monster = monsters[i];
                if (monster == null || monster.IsDead) continue;
                Vector3 to = monster.transform.position - here;
                if (Mathf.Abs(to.y) > currentHeight) continue;
                to.y = 0f;
                float room = controller.radius + monster.Agent.radius;
                float distance = to.magnitude;
                if (distance >= room) continue;
                Vector3 direction = distance > 0.01f ? to / distance : transform.forward;
                float into = Vector3.Dot(velocity, direction);
                if (into > 0f) velocity -= direction * into;
                velocity -= direction * Mathf.Min((room - distance) * 5f, MonsterPushSpeed);
            }
            return velocity;
        }

        /// <summary>Safety net: whoever ends up below the level is put back where they last stood.</summary>
        private void CatchFall()
        {
            if (IsGrounded && Time.time >= nextSafeSample)
            {
                nextSafeSample = Time.time + SafeInterval;
                safeSpot = hasSafeSpot ? newerSpot : transform.position;
                newerSpot = transform.position;
                hasSafeSpot = true;
            }
            if (!hasSafeSpot || transform.position.y > safeSpot.y - LostDepth) return;

            Debug.LogWarning($"[Player] Fell out of the level at {transform.position}, back to {safeSpot}.");
            controller.enabled = false;
            transform.position = safeSpot + Vector3.up * 0.1f;
            controller.enabled = true;
            newerSpot = safeSpot;
            verticalVelocity = 0f;
            horizontalVelocity = Vector3.zero;
        }

        private void UpdateGroundCheck()
        {
            bool wasGrounded = IsGrounded;

            // Only count as grounded while not moving upwards, otherwise a jump
            // would be cancelled by the sphere still touching the floor.
            if (verticalVelocity > 0f)
            {
                IsGrounded = false;
            }
            else
            {
                Vector3 sphereCentre = transform.position +
                    Vector3.up * (settings.groundCheckRadius - settings.groundCheckDistance);
                IsGrounded = controller.isGrounded ||
                    Physics.CheckSphere(sphereCentre, settings.groundCheckRadius, groundMask, QueryTriggerInteraction.Ignore);
            }

            if (IsGrounded && !wasGrounded)
                Landed?.Invoke(-verticalVelocity);
        }

        private void UpdateCrouch(float dt)
        {
            if (crouchIsToggle)
            {
                if (input.CrouchPressedThisFrame) wantsCrouch = !wantsCrouch;
            }
            else
            {
                wantsCrouch = input.CrouchHeld;
            }

            if (wantsCrouch) IsCrouching = true;
            else if (IsCrouching && HasHeadroomToStand()) IsCrouching = false;

            float targetHeight = IsCrouching ? settings.crouchHeight : settings.standingHeight;
            if (!Mathf.Approximately(currentHeight, targetHeight))
            {
                currentHeight = Mathf.MoveTowards(currentHeight, targetHeight, settings.crouchTransitionSpeed * dt);
                ApplyHeight(currentHeight);
            }
        }

        private void UpdateHorizontal(float dt)
        {
            Vector2 moveInput = Vector2.ClampMagnitude(input.Move, 1f);
            Vector3 wishDirection = transform.right * moveInput.x + transform.forward * moveInput.y;

            bool movingForward = moveInput.y > 0.1f;
            IsSprinting = input.SprintHeld && movingForward && !IsCrouching && !IsAiming && stamina.CanSprint;

            float targetSpeed = IsCrouching ? settings.crouchSpeed
                              : IsSprinting ? settings.sprintSpeed
                              : settings.walkSpeed;
            if (IsAiming) targetSpeed *= 0.65f;

            float accel = IsGrounded ? settings.acceleration : settings.acceleration * settings.airControl;
            horizontalVelocity = Vector3.MoveTowards(horizontalVelocity, wishDirection * targetSpeed, accel * dt);

            stamina.SetSprinting(IsSprinting && HorizontalSpeed > 0.5f);
        }

        private void UpdateVertical(float dt)
        {
            if (IsGrounded && input.JumpPressedThisFrame && !IsCrouching &&
                stamina.TryConsume(settings.jumpStaminaCost))
            {
                verticalVelocity = Mathf.Sqrt(settings.jumpHeight * -2f * settings.gravity);
                IsGrounded = false;
                Jumped?.Invoke();
                return;
            }

            if (IsGrounded && verticalVelocity < 0f)
                verticalVelocity = settings.groundedStickVelocity;
            else
                verticalVelocity += settings.gravity * dt;
        }

        /// <summary>Checks the space above the crouched capsule so we don't stand up into a vent ceiling.</summary>
        private bool HasHeadroomToStand()
        {
            float radius = controller.radius * 0.95f;
            Vector3 origin = transform.position + Vector3.up * (currentHeight - radius);
            float distance = settings.standingHeight - currentHeight + 0.05f;
            return !Physics.SphereCast(origin, radius, Vector3.up, out _, distance, groundMask, QueryTriggerInteraction.Ignore);
        }

        private void ApplyHeight(float height)
        {
            controller.height = height;
            controller.center = Vector3.up * (height * 0.5f);

            if (cameraRoot != null)
            {
                float t = Mathf.InverseLerp(settings.crouchHeight, settings.standingHeight, height);
                Vector3 p = cameraRoot.localPosition;
                p.y = Mathf.Lerp(settings.crouchEyeHeight, settings.standingEyeHeight, t);
                cameraRoot.localPosition = p;
            }
        }

#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            if (settings == null) return;
            Gizmos.color = IsGrounded ? Color.green : Color.red;
            Vector3 c = transform.position + Vector3.up * (settings.groundCheckRadius - settings.groundCheckDistance);
            Gizmos.DrawWireSphere(c, settings.groundCheckRadius);
        }
#endif
    }
}

using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HorrorGame.Player
{
    /// <summary>
    /// Owns the player's input actions (new Input System) and exposes them as
    /// simple properties and events. Other player scripts read from here instead
    /// of touching the Input System directly, so rebinding or pausing input later
    /// only needs changes in this one class.
    /// </summary>
    public class PlayerInputHandler : MonoBehaviour
    {
        // Continuous values, polled each frame by the scripts that need them.
        public Vector2 Move => moveAction.ReadValue<Vector2>();
        public Vector2 LookDelta => lookAction.ReadValue<Vector2>();
        /// <summary>True when the last look input came from a gamepad stick (needs deltaTime scaling).</summary>
        public bool LookIsGamepad => lookAction.activeControl?.device is Gamepad;

        public bool SprintHeld => sprintAction.IsPressed();
        public bool CrouchHeld => crouchAction.IsPressed();
        public bool CrouchPressedThisFrame => crouchAction.WasPressedThisFrame();
        public bool JumpPressedThisFrame => jumpAction.WasPressedThisFrame();

        /// <summary>Raised once when the flashlight button is pressed.</summary>
        public event Action FlashlightToggled;

        private InputActionMap map;
        private InputAction moveAction;
        private InputAction lookAction;
        private InputAction jumpAction;
        private InputAction sprintAction;
        private InputAction crouchAction;
        private InputAction flashlightAction;

        private void Awake()
        {
            map = new InputActionMap("Player");

            moveAction = map.AddAction("Move", InputActionType.Value, expectedControlLayout: "Vector2");
            moveAction.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w")
                .With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a")
                .With("Right", "<Keyboard>/d");
            moveAction.AddBinding("<Gamepad>/leftStick");

            // PassThrough so mouse delta is read raw every frame without disambiguation.
            lookAction = map.AddAction("Look", InputActionType.PassThrough, expectedControlLayout: "Vector2");
            lookAction.AddBinding("<Mouse>/delta");
            lookAction.AddBinding("<Gamepad>/rightStick");

            jumpAction = map.AddAction("Jump", InputActionType.Button);
            jumpAction.AddBinding("<Keyboard>/space");
            jumpAction.AddBinding("<Gamepad>/buttonSouth");

            sprintAction = map.AddAction("Sprint", InputActionType.Button);
            sprintAction.AddBinding("<Keyboard>/leftShift");
            sprintAction.AddBinding("<Gamepad>/leftStickPress");

            crouchAction = map.AddAction("Crouch", InputActionType.Button);
            crouchAction.AddBinding("<Keyboard>/leftCtrl");
            crouchAction.AddBinding("<Keyboard>/c");
            crouchAction.AddBinding("<Gamepad>/buttonEast");

            flashlightAction = map.AddAction("Flashlight", InputActionType.Button);
            flashlightAction.AddBinding("<Keyboard>/f");
            flashlightAction.AddBinding("<Gamepad>/dpad/up");
            flashlightAction.performed += OnFlashlightPerformed;
        }

        private void OnEnable() => map.Enable();
        private void OnDisable() => map.Disable();

        private void OnDestroy()
        {
            flashlightAction.performed -= OnFlashlightPerformed;
            map.Dispose();
        }

        /// <summary>Turns all gameplay input on or off (used later by the pause menu and death screen).</summary>
        public void SetInputEnabled(bool enabled)
        {
            if (enabled) map.Enable();
            else map.Disable();
        }

        private void OnFlashlightPerformed(InputAction.CallbackContext _) => FlashlightToggled?.Invoke();
    }
}

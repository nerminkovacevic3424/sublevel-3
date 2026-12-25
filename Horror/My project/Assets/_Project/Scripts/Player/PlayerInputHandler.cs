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
        public Vector2 Move => TestMove != Vector2.zero ? TestMove : moveAction.ReadValue<Vector2>();
        public Vector2 LookDelta => lookAction.ReadValue<Vector2>();
        /// <summary>True when the last look input came from a gamepad stick (needs deltaTime scaling).</summary>
        public bool LookIsGamepad => lookAction.activeControl?.device is Gamepad;

        public bool SprintHeld => sprintAction.IsPressed() || TestSprint;
        public bool CrouchHeld => crouchAction.IsPressed() || TestCrouch;
        public bool CrouchPressedThisFrame => crouchAction.WasPressedThisFrame();
        public bool JumpPressedThisFrame => jumpAction.WasPressedThisFrame();

        // Weapons (Phase 2)
        public bool FireHeld => fireAction.IsPressed();
        public bool FirePressedThisFrame => fireAction.WasPressedThisFrame();
        public bool AimHeld => aimAction.IsPressed() || TestAim;
        /// <summary>Lets the automated test raise the sights without a mouse.</summary>
        internal bool TestAim { get; set; }
        internal bool TestCrouch { get; set; }
        internal bool TestSprint { get; set; }
        internal Vector2 TestMove { get; set; }
        /// <summary>Mouse wheel this frame: positive = up, negative = down, 0 = none.</summary>
        public float ScrollDelta => scrollAction.ReadValue<float>();

        /// <summary>Raised once when the flashlight button is pressed.</summary>
        public event Action FlashlightToggled;
        public event Action ReloadPressed;
        /// <summary>Raised with the slot index (0 = key 1).</summary>
        public event Action<int> WeaponSlotPressed;
        /// <summary>Gamepad "next weapon" button.</summary>
        public event Action NextWeaponPressed;
        /// <summary>Use a medkit (Phase 3).</summary>
        public event Action HealPressed;
        /// <summary>Use what you're looking at (Phase 5).</summary>
        public event Action InteractPressed;
        /// <summary>Open the inventory (Phase 5).</summary>
        public event Action InventoryPressed;
        /// <summary>Open the pause menu (Phase 6).</summary>
        public event Action PausePressed;
        public event Action MapPressed;
        public event Action NightVisionPressed;
        /// <summary>The button of the radio.</summary>
        public event Action ReplyPressed;
        public bool HumHeld => humAction.IsPressed() || TestHum;
        /// <summary>For the automatic test.</summary>
        public bool TestHum { get; set; }

        // Menu controls: a separate map that stays on while gameplay input is off (notes, inventory).
        public event Action UIBackPressed;
        public event Action UISubmitPressed;
        /// <summary>-1 = up, +1 = down.</summary>
        public event Action<int> UINavigatePressed;

        private InputActionMap map;
        private InputAction moveAction;
        private InputAction lookAction;
        private InputAction jumpAction;
        private InputAction sprintAction;
        private InputAction crouchAction;
        private InputAction flashlightAction;
        private InputAction fireAction, replyAction, humAction;
        private InputAction aimAction;
        private InputAction reloadAction;
        private InputAction scrollAction;
        private InputAction nextWeaponAction;
        private InputAction healAction;
        private InputAction interactAction;
        private InputAction inventoryAction;
        private InputAction pauseAction;
        private InputAction mapAction;
        private InputAction nightVisionAction;
        private InputAction[] slotActions;

        private InputActionMap uiMap;
        private InputAction uiBack, uiSubmit, uiUp, uiDown;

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

            fireAction = map.AddAction("Fire", InputActionType.Button);
            fireAction.AddBinding("<Mouse>/leftButton");
            fireAction.AddBinding("<Gamepad>/rightTrigger");

            aimAction = map.AddAction("Aim", InputActionType.Button);
            aimAction.AddBinding("<Mouse>/rightButton");
            aimAction.AddBinding("<Gamepad>/leftTrigger");

            reloadAction = map.AddAction("Reload", InputActionType.Button);
            reloadAction.AddBinding("<Keyboard>/r");
            reloadAction.AddBinding("<Gamepad>/buttonWest");
            reloadAction.performed += OnReloadPerformed;

            scrollAction = map.AddAction("Scroll", InputActionType.PassThrough, expectedControlLayout: "Axis");
            scrollAction.AddBinding("<Mouse>/scroll/y");

            nextWeaponAction = map.AddAction("NextWeapon", InputActionType.Button);
            nextWeaponAction.AddBinding("<Gamepad>/buttonNorth");
            nextWeaponAction.performed += OnNextWeaponPerformed;

            healAction = map.AddAction("Heal", InputActionType.Button);
            healAction.AddBinding("<Keyboard>/h");
            healAction.AddBinding("<Gamepad>/dpad/down");
            healAction.performed += OnHealPerformed;

            interactAction = map.AddAction("Interact", InputActionType.Button);
            interactAction.AddBinding("<Keyboard>/e");
            interactAction.AddBinding("<Gamepad>/rightShoulder");
            interactAction.performed += OnInteractPerformed;

            inventoryAction = map.AddAction("Inventory", InputActionType.Button);
            inventoryAction.AddBinding("<Keyboard>/tab");
            inventoryAction.AddBinding("<Keyboard>/i");
            inventoryAction.AddBinding("<Gamepad>/select");
            inventoryAction.performed += OnInventoryPerformed;

            pauseAction = map.AddAction("Pause", InputActionType.Button);
            pauseAction.AddBinding("<Keyboard>/escape");
            pauseAction.AddBinding("<Gamepad>/start");
            pauseAction.performed += OnPausePerformed;

            mapAction = map.AddAction("Map", InputActionType.Button);
            mapAction.AddBinding("<Keyboard>/m");
            mapAction.AddBinding("<Gamepad>/dpad/left");
            mapAction.performed += OnMapPerformed;

            nightVisionAction = map.AddAction("NightVision", InputActionType.Button);
            nightVisionAction.AddBinding("<Keyboard>/n");
            nightVisionAction.AddBinding("<Gamepad>/dpad/right");
            nightVisionAction.performed += OnNightVisionPerformed;

            replyAction = map.AddAction("Reply", InputActionType.Button);
            replyAction.AddBinding("<Keyboard>/t");
            replyAction.AddBinding("<Gamepad>/leftShoulder");
            replyAction.performed += OnReplyPerformed;

            humAction = map.AddAction("Hum", InputActionType.Button);
            humAction.AddBinding("<Keyboard>/v");
            humAction.AddBinding("<Gamepad>/rightStickPress");

            uiMap = new InputActionMap("UI");
            uiBack = AddUIAction("Back", "<Keyboard>/escape", "<Keyboard>/tab", "<Keyboard>/i", "<Keyboard>/m", "<Gamepad>/buttonEast",
                "<Gamepad>/select", "<Gamepad>/start");
            uiSubmit = AddUIAction("Submit", "<Keyboard>/e", "<Keyboard>/enter", "<Keyboard>/space", "<Gamepad>/buttonSouth");
            uiUp = AddUIAction("Up", "<Keyboard>/w", "<Keyboard>/upArrow", "<Gamepad>/dpad/up");
            uiDown = AddUIAction("Down", "<Keyboard>/s", "<Keyboard>/downArrow", "<Gamepad>/dpad/down");
            uiBack.performed += OnUIBack;
            uiSubmit.performed += OnUISubmit;
            uiUp.performed += OnUIUp;
            uiDown.performed += OnUIDown;

            slotActions = new InputAction[8]; // keys 1-8
            for (int i = 0; i < slotActions.Length; i++)
            {
                int slot = i; // captured once here, not per press
                slotActions[i] = map.AddAction("Weapon" + (i + 1), InputActionType.Button);
                slotActions[i].AddBinding("<Keyboard>/" + (i + 1));
                slotActions[i].performed += _ => WeaponSlotPressed?.Invoke(slot);
            }
        }

        private InputAction AddUIAction(string name, params string[] bindings)
        {
            InputAction action = uiMap.AddAction(name, InputActionType.Button);
            foreach (string binding in bindings) action.AddBinding(binding);
            return action;
        }

        private void OnEnable()
        {
            map.Enable();
            uiMap.Enable();
        }

        private void OnDisable()
        {
            map.Disable();
            uiMap.Disable();
        }

        private void OnDestroy()
        {
            flashlightAction.performed -= OnFlashlightPerformed;
            reloadAction.performed -= OnReloadPerformed;
            nextWeaponAction.performed -= OnNextWeaponPerformed;
            healAction.performed -= OnHealPerformed;
            interactAction.performed -= OnInteractPerformed;
            inventoryAction.performed -= OnInventoryPerformed;
            pauseAction.performed -= OnPausePerformed;
            mapAction.performed -= OnMapPerformed;
            nightVisionAction.performed -= OnNightVisionPerformed;
            replyAction.performed -= OnReplyPerformed;
            uiBack.performed -= OnUIBack;
            uiSubmit.performed -= OnUISubmit;
            uiUp.performed -= OnUIUp;
            uiDown.performed -= OnUIDown;
            map.Dispose(); // also drops the slot lambdas
            uiMap.Dispose();
        }

        public bool GameplayInputEnabled => map.enabled;

        /// <summary>Turns gameplay input on or off (menus, notes, death). Menu controls stay on.</summary>
        public void SetInputEnabled(bool enabled)
        {
            if (enabled) map.Enable();
            else map.Disable();
        }

        private void OnFlashlightPerformed(InputAction.CallbackContext _) => FlashlightToggled?.Invoke();
        private void OnReloadPerformed(InputAction.CallbackContext _) => ReloadPressed?.Invoke();
        private void OnNextWeaponPerformed(InputAction.CallbackContext _) => NextWeaponPressed?.Invoke();
        private void OnHealPerformed(InputAction.CallbackContext _) => HealPressed?.Invoke();
        private void OnInteractPerformed(InputAction.CallbackContext _) => InteractPressed?.Invoke();
        private void OnInventoryPerformed(InputAction.CallbackContext _) => InventoryPressed?.Invoke();
        private void OnPausePerformed(InputAction.CallbackContext _) => PausePressed?.Invoke();
        private void OnMapPerformed(InputAction.CallbackContext _) => MapPressed?.Invoke();
        private void OnReplyPerformed(InputAction.CallbackContext _) => ReplyPressed?.Invoke();
        private void OnNightVisionPerformed(InputAction.CallbackContext _) => NightVisionPressed?.Invoke();
        private void OnUIBack(InputAction.CallbackContext _) => UIBackPressed?.Invoke();
        private void OnUISubmit(InputAction.CallbackContext _) => UISubmitPressed?.Invoke();
        private void OnUIUp(InputAction.CallbackContext _) => UINavigatePressed?.Invoke(-1);
        private void OnUIDown(InputAction.CallbackContext _) => UINavigatePressed?.Invoke(1);
    }
}

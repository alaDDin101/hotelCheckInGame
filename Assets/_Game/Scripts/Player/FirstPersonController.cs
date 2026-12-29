using CheckoutAtDawn.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CheckoutAtDawn.Player
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class FirstPersonController : MonoBehaviour
    {
        public Transform cameraPivot;
        public float Stamina { get; private set; }
        public bool Crouching { get; private set; }
        public bool Sprinting { get; private set; }
        public bool Locked { get; set; }
        public bool LandedThisFrame { get; private set; }
        bool airborne;

        CharacterController controller;
        float pitch;
        float verticalVelocity;
        float staminaLockTimer;
        bool sprintLocked;
        bool wasGrounded = true;
        bool sprintToggleOn;
        bool crouchToggleOn;
        float bobTime;
        float stepTimer;

        void Awake()
        {
            controller = GetComponent<CharacterController>();
            Stamina = GameConfig.Current.player.staminaMax;
        }

        void Update()
        {
            LandedThisFrame = false;
            if (Locked)
            {
                Sprinting = false;
                return;
            }

            var cfg = GameConfig.Current;
            var player = cfg.player;
            Look(player);
            Move(cfg, player);
        }

        void Look(PlayerSettings player)
        {
            var mouse = Mouse.current;
            var pad = Gamepad.current;
            if (cameraPivot == null || (mouse == null && pad == null))
            {
                return;
            }

            var delta = mouse != null ? mouse.delta.ReadValue() : Vector2.zero;
            if (pad != null)
            {
                delta += pad.rightStick.ReadValue() * 8f;
            }

            var save = SaveStore.Load();
            var sensitivity = save.mouseSensitivity > 0f ? save.mouseSensitivity : player.mouseSensitivity;
            transform.Rotate(0f, delta.x * sensitivity, 0f);
            pitch = Mathf.Clamp(pitch - delta.y * sensitivity, -85f, 85f);
            cameraPivot.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }

        void Move(GameConfig cfg, PlayerSettings player)
        {
            var keyboard = Keyboard.current;
            var pad = Gamepad.current;
            var save = SaveStore.Load();
            var input = Vector2.zero;
            if (keyboard != null)
            {
                if (KeyBindings.Held(keyboard, "moveForward")) input.y += 1f;
                if (KeyBindings.Held(keyboard, "moveBack")) input.y -= 1f;
                if (KeyBindings.Held(keyboard, "moveRight")) input.x += 1f;
                if (KeyBindings.Held(keyboard, "moveLeft")) input.x -= 1f;
            }

            if (pad != null)
            {
                input += pad.leftStick.ReadValue();
            }

            input = Vector2.ClampMagnitude(input, 1f);
            if (save.crouchToggle)
            {
                if (KeyBindings.Pressed(keyboard, "crouch") || (pad != null && pad.buttonEast.wasPressedThisFrame))
                {
                    crouchToggleOn = !crouchToggleOn;
                }

                Crouching = crouchToggleOn;
            }
            else
            {
                Crouching = KeyBindings.Held(keyboard, "crouch") || (pad != null && pad.buttonEast.isPressed);
            }

            var sprintHeld = KeyBindings.Held(keyboard, "sprint") || (pad != null && pad.leftStickButton.isPressed);
            if (save.sprintToggle)
            {
                if (KeyBindings.Pressed(keyboard, "sprint") || (pad != null && pad.leftStickButton.wasPressedThisFrame))
                {
                    sprintToggleOn = !sprintToggleOn;
                }

                sprintHeld = sprintToggleOn;
            }

            var wantsSprint = sprintHeld && !Crouching && input.y > 0.1f;
            Sprinting = wantsSprint && !sprintLocked && Stamina > 0f;

            var speed = RunModifiers.WalkSpeed;
            if (Crouching) speed = cfg.speeds.crouch;
            else if (Sprinting) speed = RunModifiers.SprintSpeed;

            if (Sprinting)
            {
                Stamina = Mathf.Max(0f, Stamina - RunModifiers.StaminaDrain * Time.deltaTime);
                staminaLockTimer = player.staminaRegenDelay;
                if (Stamina <= 0f)
                {
                    sprintLocked = true;
                }
            }
            else
            {
                staminaLockTimer -= Time.deltaTime;
                if (staminaLockTimer <= 0f)
                {
                    Stamina = Mathf.Min(player.staminaMax, Stamina + RunModifiers.StaminaRegen * Time.deltaTime);
                }

                if (sprintLocked && Stamina >= player.staminaUnlock)
                {
                    sprintLocked = false;
                }
            }

            var height = Crouching ? player.crouchHeight : player.capsuleHeight;
            controller.height = height;
            controller.center = new Vector3(0f, height * 0.5f, 0f);
            if (cameraPivot != null)
            {
                var eye = Crouching ? player.crouchEyeHeight : player.eyeHeight;
                var bob = 0f;
                if (save.headBob && input.sqrMagnitude > 0.01f && controller.isGrounded)
                {
                    bobTime += Time.deltaTime * (Sprinting ? 12f : 8f);
                    bob = Mathf.Sin(bobTime) * 0.035f;
                }

                cameraPivot.localPosition = new Vector3(0f, eye + bob, 0f);
            }

            var grounded = controller.isGrounded;
            if (grounded && verticalVelocity < 0f)
            {
                verticalVelocity = -2f;
            }

            if (!grounded)
            {
                airborne = true;
            }
            else if (airborne)
            {
                LandedThisFrame = true;
                airborne = false;
            }

            var jump = KeyBindings.Pressed(keyboard, "jump") || (Gamepad.current != null && Gamepad.current.buttonSouth.wasPressedThisFrame);
            if (grounded && jump && !Crouching)
            {
                verticalVelocity = Mathf.Sqrt(player.jumpHeight * -2f * player.gravity);
            }

            verticalVelocity += player.gravity * Time.deltaTime;
            var motion = transform.right * input.x + transform.forward * input.y;
            motion *= speed;
            motion.y = verticalVelocity;
            controller.Move(motion * Time.deltaTime);
            if (grounded && input.sqrMagnitude > 0.01f && !Crouching)
            {
                stepTimer -= Time.deltaTime;
                if (stepTimer <= 0f)
                {
                    stepTimer = Sprinting ? player.stepSeconds * 0.7f : player.stepSeconds;
                    CheckoutAtDawn.UI.AudioDirector.Instance?.Play("step");
                }
            }

            wasGrounded = grounded;
        }
    }
}

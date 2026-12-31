using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace WarTable.UI
{
    /// <summary>The few inputs that do not come through the EventSystem. Works with either input backend.</summary>
    public static class GameInput
    {
        /// <summary>True after gamepad or keyboard navigation, false after a touch or a mouse move.</summary>
        public static bool IsNavigating { get; private set; }
        /// <summary>Esc, Android Back, gamepad B / Circle.</summary>
        public static bool BackPressed { get; private set; }
        /// <summary>Gamepad X / Square: select what is under the reticle.</summary>
        public static bool MapSelectPressed { get; private set; }
        public static Vector2 MapPan { get; private set; }
        public static float MapZoom { get; private set; }

        /// <summary>
        /// The default UI actions use both sticks for navigation. The right one moves the map here, so it is unbound from the UI.
        /// </summary>
        public static void ReserveRightStick()
        {
#if ENABLE_INPUT_SYSTEM
            var eventSystem = UnityEngine.EventSystems.EventSystem.current;
            if (eventSystem == null) return;
            if (!eventSystem.TryGetComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>(out var module)) return;
            if (module.move == null) return;

            var move = module.move.action;
            for (var i = 0; i < move.bindings.Count; i++)
            {
                var path = move.bindings[i].path;
                if (path != null && path.Contains("rightStick")) move.ApplyBindingOverride(i, string.Empty);
            }
#endif
        }

        public static void Tick()
        {
            BackPressed = false;
            MapSelectPressed = false;
            MapPan = Vector2.zero;
            MapZoom = 0;
            bool navigated;
            bool pointed;

#if ENABLE_INPUT_SYSTEM
            var keyboard = Keyboard.current;
            var gamepad = Gamepad.current;
            var mouse = Mouse.current;
            var touch = Touchscreen.current;

            navigated = keyboard != null && (keyboard.tabKey.wasPressedThisFrame ||
                keyboard.upArrowKey.wasPressedThisFrame || keyboard.downArrowKey.wasPressedThisFrame ||
                keyboard.leftArrowKey.wasPressedThisFrame || keyboard.rightArrowKey.wasPressedThisFrame);
            pointed = mouse != null && mouse.delta.ReadValue().sqrMagnitude > 4f ||
                touch != null && touch.primaryTouch.press.wasPressedThisFrame;

            if (keyboard != null) BackPressed = keyboard.escapeKey.wasPressedThisFrame;
            if (gamepad != null)
            {
                BackPressed |= gamepad.buttonEast.wasPressedThisFrame;
                MapSelectPressed = gamepad.buttonWest.wasPressedThisFrame;
                MapPan = gamepad.rightStick.ReadValue();
                MapZoom = gamepad.rightTrigger.ReadValue() - gamepad.leftTrigger.ReadValue();
                navigated |= gamepad.leftStick.ReadValue().sqrMagnitude > 0.25f || MapPan.sqrMagnitude > 0.05f ||
                    gamepad.dpad.ReadValue().sqrMagnitude > 0.25f || gamepad.buttonSouth.wasPressedThisFrame;
            }
#else
            BackPressed = Input.GetKeyDown(KeyCode.Escape);
            navigated = Input.GetKeyDown(KeyCode.Tab) || Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.DownArrow) ||
                Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.RightArrow);
            pointed = Input.GetMouseButtonDown(0) || Input.touchCount > 0;
#endif
            if (navigated) IsNavigating = true;
            else if (pointed) IsNavigating = false;
        }
    }
}

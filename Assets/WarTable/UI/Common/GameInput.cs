using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace WarTable.UI
{
    public static class GameInput
    {
        public static bool IsNavigating { get; private set; }
        /// <summary>Esc, Android Back, gamepad B.</summary>
        public static bool BackPressed { get; private set; }
        /// <summary>Gamepad X.</summary>
        public static bool MapSelectPressed { get; private set; }
        /// <summary>Gamepad Y.</summary>
        public static bool MapOrderPressed { get; private set; }
        public static Vector2 MapPan { get; private set; }
        public static float MapZoom { get; private set; }
        public static int PageStep { get; private set; }
        /// <summary>Seconds since the last touch, click, key or stick movement.</summary>
        public static float IdleTime { get; private set; }

        /// <summary>The default UI actions navigate with both sticks, but here the right one moves the map.</summary>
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
            MapOrderPressed = false;
            MapPan = Vector2.zero;
            MapZoom = 0;
            PageStep = 0;
            bool navigated;
            bool pointed;
            bool held;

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
            held = touch != null && touch.primaryTouch.press.isPressed || keyboard != null && keyboard.anyKey.isPressed ||
                mouse != null && (mouse.press.isPressed || mouse.scroll.ReadValue().sqrMagnitude > 0);

            if (keyboard != null)
            {
                BackPressed = keyboard.escapeKey.wasPressedThisFrame;
                if (keyboard.pageUpKey.wasPressedThisFrame) PageStep = -1;
                if (keyboard.pageDownKey.wasPressedThisFrame) PageStep = 1;
            }
            if (gamepad != null)
            {
                BackPressed |= gamepad.buttonEast.wasPressedThisFrame;
                MapSelectPressed = gamepad.buttonWest.wasPressedThisFrame;
                MapOrderPressed = gamepad.buttonNorth.wasPressedThisFrame;
                MapPan = gamepad.rightStick.ReadValue();
                MapZoom = gamepad.rightTrigger.ReadValue() - gamepad.leftTrigger.ReadValue();
                navigated |= gamepad.leftStick.ReadValue().sqrMagnitude > 0.25f || MapPan.sqrMagnitude > 0.05f ||
                    gamepad.dpad.ReadValue().sqrMagnitude > 0.25f || gamepad.buttonSouth.wasPressedThisFrame;
                held |= MapZoom != 0;
            }
#else
            BackPressed = Input.GetKeyDown(KeyCode.Escape);
            if (Input.GetKeyDown(KeyCode.PageUp)) PageStep = -1;
            if (Input.GetKeyDown(KeyCode.PageDown)) PageStep = 1;
            navigated = Input.GetKeyDown(KeyCode.Tab) || Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.DownArrow) ||
                Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.RightArrow);
            pointed = Input.GetMouseButtonDown(0) || Input.touchCount > 0;
            held = Input.anyKey || Input.mouseScrollDelta != Vector2.zero;
#endif
            if (navigated) IsNavigating = true;
            else if (pointed) IsNavigating = false;

            var isIdle = !navigated && !pointed && !held && !BackPressed && !MapSelectPressed && !MapOrderPressed;
            IdleTime = isIdle ? IdleTime + Time.unscaledDeltaTime : 0;
        }
    }
}

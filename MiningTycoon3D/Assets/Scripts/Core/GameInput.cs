using UnityEngine;
using UnityEngine.InputSystem;

namespace DeepCore.Core
{
    /// <summary>
    /// Unified input helper using Unity InputSystem (Keyboard.current / Mouse.current)
    /// with safe legacy Input fallback when Active Input Handling = Both.
    /// </summary>
    public static class GameInput
    {
        public static Vector2 GetMoveAxis()
        {
            var kb = Keyboard.current;
            if (kb != null)
            {
                float x = (kb.dKey.isPressed ? 1f : 0f) - (kb.aKey.isPressed ? 1f : 0f);
                float y = (kb.wKey.isPressed ? 1f : 0f) - (kb.sKey.isPressed ? 1f : 0f);
                Vector2 v = new Vector2(x, y);
                return v.sqrMagnitude > 1f ? v.normalized : v;
            }
            return new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
        }

        public static Vector2 GetLookDelta()
        {
            var mouse = Mouse.current;
            if (mouse != null)
                return mouse.delta.ReadValue() * 0.12f;
            return new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y"));
        }

        public static bool IsSprintHeld()
        {
            var kb = Keyboard.current;
            return kb != null ? kb.leftShiftKey.isPressed : Input.GetKey(KeyCode.LeftShift);
        }

        public static bool WasJumpPressed()
        {
            var kb = Keyboard.current;
            return kb != null ? kb.spaceKey.wasPressedThisFrame : Input.GetKeyDown(KeyCode.Space);
        }

        public static bool WasPrimaryAttackPressed()
        {
            var mouse = Mouse.current;
            return mouse != null ? mouse.leftButton.wasPressedThisFrame : Input.GetMouseButtonDown(0);
        }

        public static bool WasInteractPressed()
        {
            var kb = Keyboard.current;
            return kb != null ? kb.eKey.wasPressedThisFrame : Input.GetKeyDown(KeyCode.E);
        }

        public static bool WasDashPressed()
        {
            var kb = Keyboard.current;
            return kb != null ? kb.qKey.wasPressedThisFrame : Input.GetKeyDown(KeyCode.Q);
        }

        public static bool DashPressed() => WasDashPressed();

        public static bool WasHotbar1Pressed() => WasDigitPressed(1);
        public static bool WasHotbar2Pressed() => WasDigitPressed(2);
        public static bool WasHotbar3Pressed() => WasDigitPressed(3);

        public static bool WasDigitPressed(int digit)
        {
            var kb = Keyboard.current;
            if (kb != null)
            {
                return digit switch
                {
                    1 => kb.digit1Key.wasPressedThisFrame,
                    2 => kb.digit2Key.wasPressedThisFrame,
                    3 => kb.digit3Key.wasPressedThisFrame,
                    4 => kb.digit4Key.wasPressedThisFrame,
                    5 => kb.digit5Key.wasPressedThisFrame,
                    6 => kb.digit6Key.wasPressedThisFrame,
                    7 => kb.digit7Key.wasPressedThisFrame,
                    8 => kb.digit8Key.wasPressedThisFrame,
                    _ => false
                };
            }

            return digit switch
            {
                1 => Input.GetKeyDown(KeyCode.Alpha1),
                2 => Input.GetKeyDown(KeyCode.Alpha2),
                3 => Input.GetKeyDown(KeyCode.Alpha3),
                4 => Input.GetKeyDown(KeyCode.Alpha4),
                5 => Input.GetKeyDown(KeyCode.Alpha5),
                6 => Input.GetKeyDown(KeyCode.Alpha6),
                7 => Input.GetKeyDown(KeyCode.Alpha7),
                8 => Input.GetKeyDown(KeyCode.Alpha8),
                _ => false
            };
        }

        public static bool WasBuildModePressed()
        {
            var kb = Keyboard.current;
            return kb != null ? kb.bKey.wasPressedThisFrame : Input.GetKeyDown(KeyCode.B);
        }

        public static bool WasDemolishPressed()
        {
            var kb = Keyboard.current;
            return kb != null ? kb.xKey.wasPressedThisFrame : Input.GetKeyDown(KeyCode.X);
        }

        public static bool IsRecallHeld()
        {
            var kb = Keyboard.current;
            return kb != null ? kb.hKey.isPressed : Input.GetKey(KeyCode.H);
        }

        public static bool WasRecallPressed()
        {
            var kb = Keyboard.current;
            return kb != null ? kb.hKey.wasPressedThisFrame : Input.GetKeyDown(KeyCode.H);
        }

        public static bool WasShopTogglePressed()
        {
            var kb = Keyboard.current;
            return kb != null ? kb.tabKey.wasPressedThisFrame : Input.GetKeyDown(KeyCode.Tab);
        }

        public static bool WasPausePressed()
        {
            var kb = Keyboard.current;
            return kb != null ? kb.escapeKey.wasPressedThisFrame : Input.GetKeyDown(KeyCode.Escape);
        }

        public static bool WasHelpPressed()
        {
            var kb = Keyboard.current;
            return kb != null ? kb.f1Key.wasPressedThisFrame : Input.GetKeyDown(KeyCode.F1);
        }

        public static float GetScrollDeltaY()
        {
            var mouse = Mouse.current;
            return mouse != null ? mouse.scroll.ReadValue().y : Input.mouseScrollDelta.y;
        }
    }
}

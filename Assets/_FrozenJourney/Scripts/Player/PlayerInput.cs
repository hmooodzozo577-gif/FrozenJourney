using UnityEngine;
using UnityEngine.InputSystem;

namespace FrozenJourney
{
    /// <summary>Input abstraction so gameplay can be driven by the keyboard, a gamepad or the QA autopilot.</summary>
    public interface IPlayerInput
    {
        /// <summary>x = left/right (-1..1), y = forward (+1) / backward (-1). Walking back is slower (GameBalance.backwardSpeedFactor).</summary>
        Vector2 Move { get; }
        bool JumpPressed { get; }
        bool SlideHeld { get; }
        bool AttackPressed { get; }
    }

    /// <summary>Default controls: W forward, S back (slower), A/D sideways, Space jump, Left Shift slide, E or left mouse peck, Esc pause.</summary>
    public class KeyboardPlayerInput : IPlayerInput
    {
        public Vector2 Move
        {
            get
            {
                float x = 0f, y = 0f;
                var k = Keyboard.current;
                if (k != null)
                {
                    if (k.aKey.isPressed || k.leftArrowKey.isPressed) x -= 1f;
                    if (k.dKey.isPressed || k.rightArrowKey.isPressed) x += 1f;
                    if (k.wKey.isPressed || k.upArrowKey.isPressed) y += 1f;
                    if (k.sKey.isPressed || k.downArrowKey.isPressed) y -= 1f;
                }
                var g = Gamepad.current;
                if (g != null)
                {
                    Vector2 st = g.leftStick.ReadValue();
                    if (Mathf.Abs(st.x) > 0.2f) x += st.x;
                    if (Mathf.Abs(st.y) > 0.2f) y += st.y;
                }
                return new Vector2(Mathf.Clamp(x, -1f, 1f), Mathf.Clamp(y, -1f, 1f));
            }
        }

        public bool JumpPressed
        {
            get
            {
                var k = Keyboard.current; var g = Gamepad.current;
                return (k != null && k.spaceKey.wasPressedThisFrame) || (g != null && g.buttonSouth.wasPressedThisFrame);
            }
        }

        public bool SlideHeld
        {
            get
            {
                var k = Keyboard.current; var g = Gamepad.current;
                return (k != null && k.leftShiftKey.isPressed) || (g != null && (g.rightTrigger.isPressed || g.buttonEast.isPressed));
            }
        }

        public bool AttackPressed
        {
            get
            {
                var k = Keyboard.current; var m = Mouse.current; var g = Gamepad.current;
                return (k != null && k.eKey.wasPressedThisFrame) || (m != null && m.leftButton.wasPressedThisFrame) || (g != null && g.buttonWest.wasPressedThisFrame);
            }
        }

        public static bool PausePressed
        {
            get
            {
                var k = Keyboard.current; var g = Gamepad.current;
                return (k != null && k.escapeKey.wasPressedThisFrame) || (g != null && g.startButton.wasPressedThisFrame);
            }
        }
    }

    /// <summary>Input written by code (QA autopilot, Play Mode tests). One-frame presses clear after being read.</summary>
    public class ScriptedPlayerInput : IPlayerInput
    {
        public Vector2 move;
        public bool slide;
        bool _jump, _attack;

        public void PressJump() => _jump = true;
        public void PressAttack() => _attack = true;

        public Vector2 Move => new Vector2(Mathf.Clamp(move.x, -1f, 1f), Mathf.Clamp(move.y, -1f, 1f));
        public bool SlideHeld => slide;
        public bool JumpPressed { get { bool j = _jump; _jump = false; return j; } }
        public bool AttackPressed { get { bool a = _attack; _attack = false; return a; } }
    }
}

using UnityEngine;
using UnityEngine.InputSystem;

namespace LawnEmpire.Input
{
    public sealed class KeyboardMovementInputSource : MonoBehaviour, IMovementInputSource
    {
        public Vector2 ReadMovement()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null)
            {
                return Vector2.zero;
            }

            float horizontal = 0f;
            float vertical = 0f;

            if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed)
            {
                horizontal -= 1f;
            }

            if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed)
            {
                horizontal += 1f;
            }

            if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed)
            {
                vertical -= 1f;
            }

            if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed)
            {
                vertical += 1f;
            }

            Vector2 value = new Vector2(horizontal, vertical);
            return value.sqrMagnitude > 1f ? value.normalized : value;
        }
    }
}

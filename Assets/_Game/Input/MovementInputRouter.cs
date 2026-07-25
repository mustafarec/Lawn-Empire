using UnityEngine;

namespace LawnEmpire.Input
{
    public sealed class MovementInputRouter : MonoBehaviour, IMovementInputSource
    {
        [SerializeField] private KeyboardMovementInputSource keyboard;
        [SerializeField] private VirtualJoystickInputSource virtualJoystick;
        [SerializeField, Range(0f, 0.95f)] private float deadZone = 0.12f;

        public bool IsConfigured => keyboard != null && virtualJoystick != null;

        public void Configure(KeyboardMovementInputSource keyboardSource, VirtualJoystickInputSource joystickSource, float inputDeadZone)
        {
            keyboard = keyboardSource;
            virtualJoystick = joystickSource;
            deadZone = Mathf.Clamp(inputDeadZone, 0f, 0.95f);
        }

        public Vector2 ReadMovement()
        {
            Vector2 keyboardValue = keyboard == null ? Vector2.zero : keyboard.ReadMovement();
            Vector2 joystickValue = virtualJoystick == null ? Vector2.zero : virtualJoystick.ReadMovement();
            Vector2 value = joystickValue.sqrMagnitude > keyboardValue.sqrMagnitude ? joystickValue : keyboardValue;

            float magnitude = value.magnitude;
            if (magnitude <= deadZone)
            {
                return Vector2.zero;
            }

            float scaledMagnitude = Mathf.InverseLerp(deadZone, 1f, Mathf.Min(1f, magnitude));
            return value.normalized * scaledMagnitude;
        }
    }
}

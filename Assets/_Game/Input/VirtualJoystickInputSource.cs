using UnityEngine;
using UnityEngine.EventSystems;

namespace LawnEmpire.Input
{
    public sealed class VirtualJoystickInputSource : MonoBehaviour, IMovementInputSource, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [SerializeField] private RectTransform background;
        [SerializeField] private RectTransform handle;
        [SerializeField, Min(1f)] private float movementRange = 75f;

        private Vector2 _value;

        public bool IsConfigured => background != null && handle != null;

        public void Configure(RectTransform joystickBackground, RectTransform joystickHandle, float range)
        {
            background = joystickBackground;
            handle = joystickHandle;
            movementRange = Mathf.Max(1f, range);
        }

        public Vector2 ReadMovement()
        {
            return _value;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            OnDrag(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (!IsConfigured)
            {
                return;
            }

            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(background, eventData.position, eventData.pressEventCamera, out Vector2 localPoint))
            {
                return;
            }

            Vector2 radius = background.rect.size * 0.5f;
            if (radius.x <= 0f || radius.y <= 0f)
            {
                _value = Vector2.zero;
                return;
            }

            Vector2 normalized = new Vector2(localPoint.x / radius.x, localPoint.y / radius.y);
            _value = Vector2.ClampMagnitude(normalized, 1f);
            handle.anchoredPosition = _value * movementRange;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            _value = Vector2.zero;
            if (handle != null)
            {
                handle.anchoredPosition = Vector2.zero;
            }
        }

        private void OnDisable()
        {
            _value = Vector2.zero;
            if (handle != null)
            {
                handle.anchoredPosition = Vector2.zero;
            }
        }
    }
}

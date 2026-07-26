using UnityEngine;
using UnityEngine.EventSystems;

namespace LawnEmpire.Input
{
    public sealed class VirtualJoystickInputSource : MonoBehaviour, IMovementInputSource, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [SerializeField] private RectTransform background;
        [SerializeField] private RectTransform handle;
        [SerializeField] private CanvasGroup visualGroup;
        [SerializeField, Min(1f)] private float movementRange = 75f;
        [SerializeField, Range(0f, 1f)] private float idleOpacity = 0.52f;
        [SerializeField, Range(0f, 1f)] private float activeOpacity = 0.95f;

        private Vector2 _value;
        private bool _presentationVisible = true;

        public bool IsConfigured => background != null && handle != null && visualGroup != null;
        public bool IsActivePresentation { get; private set; }
        public bool IsPresentationVisible => _presentationVisible;
        public float IdleOpacity => idleOpacity;
        public float ActiveOpacity => activeOpacity;

        public void Configure(
            RectTransform joystickBackground,
            RectTransform joystickHandle,
            CanvasGroup group,
            float range,
            float idleAlpha,
            float activeAlpha)
        {
            background = joystickBackground;
            handle = joystickHandle;
            visualGroup = group;
            movementRange = Mathf.Max(1f, range);
            idleOpacity = Mathf.Clamp01(idleAlpha);
            activeOpacity = Mathf.Clamp(activeAlpha, idleOpacity, 1f);
        }

        public Vector2 ReadMovement()
        {
            return _value;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            SetActivePresentation(true);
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

            SetActivePresentation(true);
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
            SetActivePresentation(false);
            if (handle != null)
            {
                handle.anchoredPosition = Vector2.zero;
            }
        }

        public void SetPresentationVisible(bool visible)
        {
            _presentationVisible = visible;
            if (!visible)
            {
                _value = Vector2.zero;
                IsActivePresentation = false;
                if (handle != null)
                {
                    handle.anchoredPosition = Vector2.zero;
                }
            }

            if (visualGroup != null)
            {
                visualGroup.alpha = visible ? (IsActivePresentation ? activeOpacity : idleOpacity) : 0f;
                visualGroup.blocksRaycasts = visible;
                visualGroup.interactable = visible;
            }
        }

        private void OnDisable()
        {
            _value = Vector2.zero;
            SetActivePresentation(false);
            if (handle != null)
            {
                handle.anchoredPosition = Vector2.zero;
            }
        }

        private void SetActivePresentation(bool active)
        {
            IsActivePresentation = active;
            if (visualGroup != null)
            {
                visualGroup.alpha = _presentationVisible ? (active ? activeOpacity : idleOpacity) : 0f;
            }
        }
    }
}

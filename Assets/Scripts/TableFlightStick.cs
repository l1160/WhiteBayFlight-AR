using UnityEngine;
using UnityEngine.EventSystems;

namespace WhiteBayAR
{
    public sealed class TableFlightStick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public RectTransform Knob;
        public Vector2 Axis { get; private set; }

        private int? finger;

        public void OnPointerDown(PointerEventData eventData)
        {
            if (finger.HasValue) return;
            finger = eventData.pointerId;
            OnDrag(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (finger != eventData.pointerId) return;
            var bounds = (RectTransform)transform;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(bounds, eventData.position,
                    eventData.pressEventCamera, out Vector2 point)) return;
            float radius = bounds.rect.width * 0.37f;
            Axis = Vector2.ClampMagnitude(point / radius, 1f);
            Knob.anchoredPosition = Axis * radius;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (finger == eventData.pointerId) ResetStick();
        }

        private void OnDisable() => ResetStick();

        private void ResetStick()
        {
            finger = null;
            Axis = Vector2.zero;
            if (Knob != null) Knob.anchoredPosition = Vector2.zero;
        }
    }
}

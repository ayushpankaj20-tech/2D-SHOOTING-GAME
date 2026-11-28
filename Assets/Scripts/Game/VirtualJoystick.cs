using UnityEngine;
using UnityEngine.EventSystems;

namespace ZS
{
    /// <summary>
    /// Floating on-screen stick. Put it on a big invisible touch zone: the stick jumps to where the thumb lands
    /// and returns to its resting spot (a fixed offset from a screen corner) when released. Value is -1..1.
    /// </summary>
    public class VirtualJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public RectTransform baseRect, knob;
        public float radius = 110f;
        public Vector2 screenAnchor;      // (0,0) bottom-left, (1,0) bottom-right
        public Vector2 cornerOffset;      // resting spot from that corner, in canvas units
        public Vector2 Value { get; private set; }
        public bool Active { get; private set; }

        Vector2 home;
        CanvasGroup group;

        void Start()
        {
            group = baseRect.GetComponent<CanvasGroup>();
            var canvas = GetComponentInParent<Canvas>().rootCanvas;
            var canvasRt = (RectTransform)canvas.transform;
            Vector2 corner = new Vector2((screenAnchor.x - 0.5f) * canvasRt.rect.width, (screenAnchor.y - 0.5f) * canvasRt.rect.height) + cornerOffset;
            Vector3 world = canvasRt.TransformPoint(corner);
            home = ((RectTransform)baseRect.parent).InverseTransformPoint(world);
            baseRect.anchoredPosition = home;
            SetAlpha(0.45f);
        }

        void SetAlpha(float a) { if (group != null) group.alpha = a; }

        public void OnPointerDown(PointerEventData e)
        {
            Active = true; SetAlpha(1f);
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)baseRect.parent, e.position, e.pressEventCamera, out var lp))
                baseRect.anchoredPosition = lp;
            OnDrag(e);
        }

        public void OnDrag(PointerEventData e)
        {
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(baseRect, e.position, e.pressEventCamera, out var lp)) return;
            var v = Vector2.ClampMagnitude(lp, radius);
            knob.anchoredPosition = v;
            Value = v / radius;
        }

        public void OnPointerUp(PointerEventData e) { Release(); }

        void Release()
        {
            Active = false; Value = Vector2.zero; SetAlpha(0.45f);
            if (knob != null) knob.anchoredPosition = Vector2.zero;
            if (baseRect != null) baseRect.anchoredPosition = home;
        }

        void OnDisable() { Release(); }
    }
}

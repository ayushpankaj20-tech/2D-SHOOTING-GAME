using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ZS
{
    /// <summary>On-screen button: Held while a finger is on it, Tapped fires once on press.</summary>
    public class HoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        public bool Held { get; private set; }
        public System.Action Tapped;
        Image img; Color baseColor;

        void Awake() { img = GetComponent<Image>(); if (img != null) baseColor = img.color; }

        public void OnPointerDown(PointerEventData e)
        {
            Held = true; Tapped?.Invoke();
            if (img != null) img.color = Color.Lerp(baseColor, Color.white, 0.4f);
        }

        public void OnPointerUp(PointerEventData e)
        {
            Held = false;
            if (img != null) img.color = baseColor;
        }

        void OnDisable() { Held = false; }
    }
}

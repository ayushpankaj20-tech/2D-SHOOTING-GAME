using UnityEngine;

namespace ZS
{
    /// <summary>UI sprites, filled in by the scene builders so runtime-built UI can use them.</summary>
    public class UISkin : MonoBehaviour
    {
        public static UISkin I { get; private set; }
        public Sprite panel, panelBorder, circle, ring, vignette;
        void Awake() { I = this; }
        void OnDestroy() { if (I == this) I = null; }
    }
}

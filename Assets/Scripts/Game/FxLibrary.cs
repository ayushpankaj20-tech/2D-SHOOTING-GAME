using UnityEngine;

namespace ZS
{
    /// <summary>Holds the effect sprites. One instance lives in the scene (built by the scene builder).</summary>
    public class FxLibrary : MonoBehaviour
    {
        public static FxLibrary I { get; private set; }
        public Sprite bullet, pellet, grenade, glow, muzzle, shell, smoke, white, scorch, spark;
        public Sprite raindrop, ring, healthOrb;
        public Sprite[] blood;
        public Material unlit;    // glows/flashes stay bright at night
        void Awake() { I = this; }
        void OnDestroy() { if (I == this) I = null; }
    }
}

using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace ZS
{
    /// <summary>Campfire: flickering light + glow.</summary>
    public class FireFlicker : MonoBehaviour
    {
        public Light2D fireLight;
        public SpriteRenderer glow;
        public float baseIntensity = 1.2f;
        float seed;

        void Awake() { seed = Random.value * 100f; }

        void Update()
        {
            float n = Mathf.PerlinNoise(seed, Time.time * 6f);
            if (fireLight != null) fireLight.intensity = baseIntensity * (0.75f + 0.5f * n);
            if (glow != null)
            {
                glow.transform.localScale = Vector3.one * (1.6f + 0.35f * n);
                var c = glow.color; c.a = (0.2f + 0.15f * n) * Mathf.Clamp01(baseIntensity / 1.2f); glow.color = c;
            }
        }
    }
}

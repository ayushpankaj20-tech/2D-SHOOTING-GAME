using UnityEngine;

namespace ZS
{
    /// <summary>A short-lived sprite: moves, spins, scales and fades, then disappears.</summary>
    public class FxSprite : MonoBehaviour
    {
        public SpriteRenderer sr;
        public float life, age;
        public Vector2 velocity; public float drag; public float spin;
        public Vector3 startScale, endScale;
        public Color startColor, endColor;
        public bool decal;   // decals stay until pushed out by newer ones

        void Update()
        {
            if (decal) return;
            age += Time.deltaTime;
            float t = life > 0 ? Mathf.Clamp01(age / life) : 1f;
            transform.position += (Vector3)(velocity * Time.deltaTime);
            velocity *= Mathf.Max(0f, 1f - drag * Time.deltaTime);
            transform.Rotate(0, 0, spin * Time.deltaTime);
            transform.localScale = Vector3.Lerp(startScale, endScale, t);
            sr.color = Color.Lerp(startColor, endColor, t);
            if (age >= life) Destroy(gameObject);
        }
    }
}

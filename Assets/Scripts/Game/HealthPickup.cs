using UnityEngine;

namespace ZS
{
    /// <summary>Red health orb dropped by enemies. Pulses, gets pulled toward the player when close, heals on touch.</summary>
    public class HealthPickup : MonoBehaviour
    {
        public float heal = 15f;
        public float life = 14f;
        SpriteRenderer sr; float t;

        public static void Spawn(Vector2 pos, float heal)
        {
            var L = FxLibrary.I; if (L == null || L.healthOrb == null) return;
            var go = new GameObject("HealthOrb");
            go.transform.position = pos;
            var s = go.AddComponent<SpriteRenderer>();
            s.sprite = L.healthOrb; s.sortingOrder = 12;
            if (L.unlit != null) s.sharedMaterial = L.unlit;
            var h = go.AddComponent<HealthPickup>(); h.heal = heal; h.sr = s;
        }

        void Update()
        {
            t += Time.deltaTime;
            float pulse = 1f + Mathf.Sin(t * 6f) * 0.12f;
            transform.localScale = Vector3.one * 0.75f * pulse;
            if (t > life - 3f) sr.enabled = Mathf.Repeat(t * 8f, 1f) > 0.35f;   // blink before vanishing
            if (t > life) { Destroy(gameObject); return; }

            var ph = PlayerHealth.Instance;
            if (ph == null || ph.IsDead) return;
            Vector2 d = (Vector2)ph.transform.position - (Vector2)transform.position;
            float m = d.magnitude;
            var st = PlayerStats.I;
            if (st != null && st.magnet) transform.position += (Vector3)(d.normalized * Mathf.Max(7f, 16f - m) * Time.deltaTime);   // HEALTH MAGNET
            else if (m < 2.6f) transform.position += (Vector3)(d.normalized * Mathf.Lerp(9f, 2f, m / 2.6f) * Time.deltaTime);
            if (m < 0.55f)
            {
                ph.Heal(heal * (st != null ? st.orbHealMul : 1f));
                var L = FxLibrary.I;
                if (L != null) Fx.Spawn(L.ring, ph.transform.position, 0, 0.6f, new Color(0.4f, 1f, 0.5f, 0.9f), 0.35f, 22, default, 0, 0, 3f, 0f, true);
                Destroy(gameObject);
            }
        }
    }
}

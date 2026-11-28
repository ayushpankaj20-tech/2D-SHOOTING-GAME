using UnityEngine;

namespace ZS
{
    /// <summary>Green acid puddle left by a bloater. Hurts the player standing in it, then dries up.</summary>
    public class AcidPool : MonoBehaviour
    {
        float radius, life, damage, t, tick;
        SpriteRenderer sr;

        public static void Spawn(Vector2 pos, float radius, float life, float damagePerHit)
        {
            var L = FxLibrary.I; if (L == null) return;
            var go = new GameObject("AcidPool");
            go.transform.position = pos;
            var s = go.AddComponent<SpriteRenderer>();
            s.sprite = L.glow; s.sortingOrder = -30;
            if (L.unlit != null) s.sharedMaterial = L.unlit;
            go.transform.localScale = Vector3.one * radius * 2.2f;
            var a = go.AddComponent<AcidPool>();
            a.radius = radius; a.life = life; a.damage = damagePerHit; a.sr = s;
        }

        void Update()
        {
            t += Time.deltaTime; tick -= Time.deltaTime;
            float fade = Mathf.Clamp01((life - t) / 1f);
            sr.color = new Color(0.45f, 1f, 0.2f, (0.55f + 0.1f * Mathf.Sin(t * 6f)) * fade);
            if (t > life) { Destroy(gameObject); return; }
            var ph = PlayerHealth.Instance;
            if (tick <= 0f && ph != null && !ph.IsDead && Vector2.Distance(ph.transform.position, transform.position) < radius)
            {
                tick = 0.5f;
                ph.TakeDamage(damage);
            }
        }
    }
}

using UnityEngine;

namespace ZS
{
    /// <summary>The headless body: sprints at the player spurting blood, hits once, then drops.</summary>
    public class HeadlessRunner : MonoBehaviour
    {
        public float life = 2.2f, speed = 3.6f, damage = 14f;
        public SpriteRenderer sr; public SpriteAnim anim;
        float t, bloodT, fallT = -1f;

        void Update()
        {
            if (fallT >= 0f)
            {
                fallT += Time.deltaTime;
                var c = sr.color; c.a = 1f - Mathf.Clamp01((fallT - 2f) / 1f); sr.color = c;
                if (fallT > 3f) Destroy(gameObject);
                return;
            }
            t += Time.deltaTime;
            var p = PlayerController.Instance;
            Vector2 pos = transform.position;
            if (p != null)
            {
                Vector2 d = (Vector2)p.transform.position - pos;
                Vector2 dir = d.sqrMagnitude > 0.001f ? d.normalized : Vector2.right;
                // stagger a little, it can't see where it's going
                dir = Quaternion.Euler(0, 0, Mathf.Sin(t * 9f) * 25f) * dir;
                transform.position = pos + dir * speed * Time.deltaTime;
                transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
                if (d.magnitude < 0.6f) { PlayerHealth.Instance?.TakeDamage(damage); Fall(); return; }
            }
            bloodT -= Time.deltaTime;
            if (bloodT <= 0f) { bloodT = 0.06f; Fx.Blood(pos, Random.insideUnitCircle.normalized, new Color(0.6f, 0.05f, 0.05f, 0.9f), 0.5f); }
            if (t > life) Fall();
        }

        void Fall()
        {
            fallT = 0f;
            if (anim != null) anim.enabled = false;
            transform.localScale = Vector3.Scale(transform.localScale, new Vector3(1.15f, 0.7f, 1f));
            sr.color = sr.color * new Color(0.6f, 0.5f, 0.5f, 1f);
            sr.sortingOrder = -50;
            var L = FxLibrary.I;
            if (L != null && L.blood != null && L.blood.Length > 0)
                Fx.Decal(L.blood[Random.Range(0, L.blood.Length)], transform.position, 1f, new Color(0.6f, 0.05f, 0.05f, 0.9f));
        }
    }
}

using UnityEngine;

namespace ZS
{
    /// <summary>A prop that can be shot. Explosive ones (red barrels) blow up and can chain into each other.</summary>
    public class Destructible : MonoBehaviour
    {
        public float maxHealth = 20f;
        public bool explosive = true;
        public float explosionRadius = 2.6f;
        public float explosionDamage = 90f;
        public float explosionKnockback = 10f;

        float health; bool dead; float flash;
        SpriteRenderer sr; Color baseColor;

        void Awake()
        {
            health = maxHealth;
            sr = GetComponent<SpriteRenderer>();
            if (sr != null) baseColor = sr.color;
        }

        public void TakeDamage(float dmg)
        {
            if (dead) return;
            health -= dmg; flash = 0.08f;
            if (health <= 0f) Break();
        }

        void Break()
        {
            dead = true;
            Vector2 p = transform.position;
            Destroy(gameObject);
            if (explosive) Fx.Explosion(p, explosionRadius, explosionDamage, explosionKnockback);
        }

        void Update()
        {
            if (sr == null) return;
            flash -= Time.deltaTime;
            sr.color = flash > 0f ? new Color(1f, 0.85f, 0.6f, baseColor.a) : baseColor;
        }
    }
}

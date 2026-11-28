using UnityEngine;

namespace ZS
{
    /// <summary>Fat green zombie: swells up, explodes when it reaches you or dies, leaves a pool of acid.</summary>
    [RequireComponent(typeof(EnemyHealth))]
    public class Bloater : MonoBehaviour
    {
        public float radius = 2.2f;
        public float damage = 60f;          // to zombies
        public float playerDamage = 30f;    // scaled by level difficulty
        public float triggerDistance = 1.0f;

        EnemyHealth eh; EnemyChase chase; Vector3 baseScale; bool done; float t;

        void Awake()
        {
            eh = GetComponent<EnemyHealth>();
            chase = GetComponent<EnemyChase>();
            eh.Died += _ => Explode();
        }

        void Start() { if (chase.body != null) baseScale = chase.body.localScale; }

        void Update()
        {
            if (eh.IsDead || done) return;
            t += Time.deltaTime;
            var p = PlayerController.Instance;
            float d = p != null ? Vector2.Distance(p.transform.position, transform.position) : 99f;
            // throbs faster when close
            float speed = d < 3f ? 14f : 5f;
            if (chase.body != null) chase.body.localScale = baseScale * (1f + Mathf.Sin(t * speed) * 0.06f);
            if (d < triggerDistance) eh.TakeDamage(99999f, Vector2.zero, 0f, true);
        }

        void Explode()
        {
            if (done) return;
            done = true;
            Vector2 pos = transform.position;
            Fx.Explosion(pos, radius, damage, 6f, playerDamage * WaveManager.EnemyDamageMul);
            var L = FxLibrary.I;
            if (L != null) Fx.Spawn(L.glow, pos, 0, radius * 1.3f, new Color(0.5f, 1f, 0.3f, 0.8f), 0.45f, 22, default, 0, 0, 1.6f, 0f, true);
            AcidPool.Spawn(pos, 1.4f, 4.5f, 10f * WaveManager.EnemyDamageMul);
        }
    }
}

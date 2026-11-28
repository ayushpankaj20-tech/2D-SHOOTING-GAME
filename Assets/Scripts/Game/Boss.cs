using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ZS
{
    /// <summary>
    /// One boss per season, each with its own attacks:
    /// BUTCHER (Jan) charges + ground slam, NIGHT STALKER (Mar) sprints + calls runners,
    /// HIVE QUEEN (Jul) acid volleys + hatches bugs, WARLORD (Sep) machine-gun bursts + headless guards,
    /// FROST TITAN (Dec) charges, frost nova (slows you) + ice shard rings.
    /// </summary>
    [RequireComponent(typeof(EnemyHealth))]
    public class Boss : MonoBehaviour
    {
        public enum Ability { Butcher, Stalker, Queen, Warlord, Frost }

        public static readonly List<Boss> All = new List<Boss>();

        public string displayName = "BOSS";
        public Ability ability;
        public Color nameColor = Color.red;

        public EnemyHealth Health { get; private set; }
        EnemyChase chase;
        float t1, t2;

        /// <summary>The boss shown on the HUD health bar.</summary>
        public static Boss Current
        {
            get
            {
                foreach (var b in All) if (b != null && b.Health != null && !b.Health.IsDead) return b;
                return null;
            }
        }

        void Awake()
        {
            Health = GetComponent<EnemyHealth>();
            chase = GetComponent<EnemyChase>();
            Health.isBoss = true;
        }

        void OnEnable() { All.Add(this); }
        void OnDisable() { All.Remove(this); }

        void Start()
        {
            t1 = 3f; t2 = 5f;
            CameraFollow.Shake(0.4f);
            var L = FxLibrary.I;
            if (L != null) Fx.Spawn(L.ring, transform.position, 0, 0.8f, new Color(nameColor.r, nameColor.g, nameColor.b, 0.9f), 0.6f, 22, default, 0, 0, 6f, 0f, true);
        }

        static float Dmg => WaveManager.EnemyDamageMul;

        void Update()
        {
            if (Health.IsDead) return;
            var p = PlayerController.Instance;
            if (p == null || (PlayerHealth.Instance != null && PlayerHealth.Instance.IsDead)) return;
            Vector2 pos = transform.position;
            Vector2 to = (Vector2)p.transform.position - pos;
            float d = to.magnitude;
            Vector2 dir = d > 0.01f ? to / d : Vector2.right;
            t1 -= Time.deltaTime; t2 -= Time.deltaTime;

            switch (ability)
            {
                case Ability.Butcher:
                    if (t1 <= 0f && d < 2.8f) { t1 = 3.2f; Slam(pos, 2.6f, 22f * Dmg, new Color(1f, 0.5f, 0.3f)); }
                    break;

                case Ability.Stalker:
                    if (t1 <= 0f) { t1 = 9f; Summon("Runner", 3, pos); Howl(pos); }
                    break;

                case Ability.Queen:
                    if (t1 <= 0f && d < 10f) { t1 = 2.4f; Volley(pos, dir, 5, 50f, 7f, 11f * Dmg, new Color(0.55f, 1f, 0.25f), true); }
                    if (t2 <= 0f) { t2 = 7f; Summon("BugSwarmer", 4, pos); }
                    break;

                case Ability.Warlord:
                    if (t1 <= 0f && d < 11f) { t1 = 2.8f; StartCoroutine(Bursts(3)); }
                    if (t2 <= 0f) { t2 = 12f; Summon("Headless", 2, pos); }
                    break;

                case Ability.Frost:
                    if (t1 <= 0f && d < 4f) { t1 = 5f; FrostNova(pos, 3.8f); }
                    if (t2 <= 0f) { t2 = 4.5f; Ring(pos, 12, 6f, 9f * Dmg, new Color(0.6f, 0.9f, 1f)); }
                    break;
            }
        }

        // ------------------------------------------------------------------ attacks
        void Slam(Vector2 pos, float r, float dmg, Color c)
        {
            var L = FxLibrary.I;
            if (L != null)
            {
                Fx.Spawn(L.ring, pos, 0, 0.6f, new Color(c.r, c.g, c.b, 0.95f), 0.4f, 22, default, 0, 0, r * 3.2f, 0f, true);
                Fx.Decal(L.scorch, pos, r * 0.6f, new Color(1, 1, 1, 0.6f), -85);
                for (int i = 0; i < 10; i++)
                {
                    Vector2 v = Random.insideUnitCircle.normalized * Random.Range(2f, 5f);
                    Fx.Spawn(L.smoke, pos, Random.Range(0, 360f), 0.5f, new Color(0.45f, 0.4f, 0.35f, 0.7f), 0.8f, 20, v, 3f, 0f, 2f, 0f);
                }
            }
            CameraFollow.Shake(0.5f);
            var ph = PlayerHealth.Instance;
            if (ph != null && Vector2.Distance(ph.transform.position, pos) < r) ph.TakeDamage(dmg, Health);
        }

        void Howl(Vector2 pos)
        {
            var L = FxLibrary.I;
            if (L != null)
                for (int i = 0; i < 3; i++)
                    Fx.Spawn(L.ring, pos, 0, 0.5f + i * 0.3f, new Color(nameColor.r, nameColor.g, nameColor.b, 0.8f), 0.6f + i * 0.15f, 22, default, 0, 0, 7f, 0f, true);
            CameraFollow.Shake(0.3f);
        }

        void Volley(Vector2 pos, Vector2 dir, int n, float arc, float speed, float dmg, Color c, bool acid)
        {
            var L = FxLibrary.I; if (L == null) return;
            for (int i = 0; i < n; i++)
            {
                float a = n > 1 ? Mathf.Lerp(-arc / 2f, arc / 2f, i / (float)(n - 1)) : 0f;
                Vector2 d = Quaternion.Euler(0, 0, a) * dir;
                Projectile.FireEnemy(acid ? L.glow : L.bullet, pos + d * 0.9f, d, speed, dmg, c, acid ? 0.6f : 1.2f);
            }
        }

        void Ring(Vector2 pos, int n, float speed, float dmg, Color c)
        {
            var L = FxLibrary.I; if (L == null) return;
            float off = Random.value * 360f;
            for (int i = 0; i < n; i++)
            {
                Vector2 d = Quaternion.Euler(0, 0, off + i * 360f / n) * Vector2.right;
                Projectile.FireEnemy(L.spark, pos + d * 1.0f, d, speed, dmg, c, 1.6f);
            }
        }

        IEnumerator Bursts(int count)
        {
            for (int k = 0; k < count; k++)
            {
                if (Health.IsDead) yield break;
                var p = PlayerController.Instance; if (p == null) yield break;
                Vector2 pos = transform.position;
                Vector2 dir = ((Vector2)p.transform.position - pos).normalized;
                Volley(pos, dir, 5, 34f, 11f, 9f * Dmg, new Color(1f, 0.75f, 0.3f), false);
                Fx.MuzzleFlash(pos + dir * 1.1f, dir, 0.9f);
                if (SoundLibrary.I != null) SoundLibrary.PlayAt(SoundLibrary.I.enemyShot, pos, 0.5f, 0.05f, 0.7f);
                yield return new WaitForSeconds(0.28f);
            }
        }

        void FrostNova(Vector2 pos, float r)
        {
            var L = FxLibrary.I;
            if (L != null)
            {
                Fx.Spawn(L.ring, pos, 0, 0.6f, new Color(0.7f, 0.95f, 1f, 0.95f), 0.5f, 22, default, 0, 0, r * 3.2f, 0f, true);
                Fx.Spawn(L.glow, pos, 0, r * 1.6f, new Color(0.6f, 0.9f, 1f, 0.6f), 0.5f, 21, default, 0, 0, 1.3f, 0f, true);
            }
            CameraFollow.Shake(0.35f);
            var ph = PlayerHealth.Instance;
            if (ph != null && Vector2.Distance(ph.transform.position, pos) < r)
            {
                ph.TakeDamage(18f * Dmg, Health);
                PlayerController.Instance?.Slow(0.5f, 2.2f);
                GameUI.Toast("FROZEN!  SLOWED");
            }
        }

        void Summon(string enemy, int n, Vector2 pos)
        {
            var wm = WaveManager.I; if (wm == null) return;
            for (int i = 0; i < n; i++) wm.SpawnExtra(enemy, pos + Random.insideUnitCircle.normalized * 1.6f);
        }
    }
}

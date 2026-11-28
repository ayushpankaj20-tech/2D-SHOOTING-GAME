using System.Collections.Generic;
using UnityEngine;

namespace ZS
{
    /// <summary>
    /// Pooled projectiles: bullets (ray-checked, can pierce / burn / chill), grenades (arc + explode),
    /// flames (short-lived, pierce, set on fire), homing rockets, and enemy shots.
    /// </summary>
    public class Projectile : MonoBehaviour
    {
        enum Kind { Bullet, Grenade, EnemyShot, Flame, Rocket }

        static readonly Stack<Projectile> pool = new Stack<Projectile>();
        static readonly RaycastHit2D[] hits = new RaycastHit2D[12];
        static readonly Collider2D[] overlap = new Collider2D[16];
        static readonly ContactFilter2D NoFilter = ContactFilter2D.noFilter;

        // obstacles the shooter is standing in (player walks through cover; their shots shouldn't hit it)
        static readonly Collider2D[] insideBuf = new Collider2D[4];
        static int insideN;

        SpriteRenderer sr;
        Kind kind;
        Vector2 dir;
        float speed, damage, knockback, range, travelled, baseScale, age;
        float explodeRadius, burnDps, retarget, trailT;
        Color tint = Color.white;
        readonly Collider2D[] ignore = new Collider2D[4]; int ignoreN;
        readonly List<EnemyHealth> hitList = new List<EnemyHealth>();
        EnemyHealth target;

        [HideInInspector] public int pierce;
        [HideInInspector] public bool burn, chill, canFreeze;

        public static Projectile FireBullet(Sprite s, Vector2 pos, Vector2 dir, float speed, float damage, float knockback, float range, float scale)
        {
            var p = Get();
            p.Setup(Kind.Bullet, s, pos, dir, speed, damage, knockback, range, scale);
            return p;
        }

        public static void FireGrenade(Sprite s, Vector2 pos, Vector2 dir, float speed, float distance, float damage, float radius, float knockback, float scale)
        {
            var p = Get();
            p.Setup(Kind.Grenade, s, pos, dir, speed, damage, knockback, distance, scale);
            p.explodeRadius = radius;
        }

        public static void FireFlame(Sprite s, Vector2 pos, Vector2 dir, float speed, float damage, float range, float burnDps)
        {
            var p = Get();
            p.Setup(Kind.Flame, s, pos, dir, speed, damage, 0.2f, range, 0.25f);
            p.burnDps = burnDps;
            p.sr.sortingOrder = 19;
            p.SetTint(new Color(1f, 0.85f, 0.4f, 0.95f));
        }

        public static void FireRocket(Sprite s, Vector2 pos, Vector2 dir, float speed, float damage, float radius, float knockback, float range, float scale)
        {
            var p = Get();
            p.Setup(Kind.Rocket, s, pos, dir, speed, damage, knockback, range, scale);
            p.explodeRadius = radius;
            p.SetTint(new Color(1f, 0.7f, 0.35f));
        }

        /// <summary>Enemy bullet / acid: hurts the player, passes through enemies, stopped by cover.</summary>
        public static void FireEnemy(Sprite s, Vector2 pos, Vector2 dir, float speed, float damage, Color color, float scale)
        {
            var p = Get();
            p.Setup(Kind.EnemyShot, s, pos, dir, speed, damage, 0f, 14f, scale);
            p.SetTint(color);
        }

        /// <summary>Remember which obstacles the player (and the muzzle) are inside, for the next shots.</summary>
        public static void CaptureInside(Vector2 a, Vector2 b)
        {
            insideN = 0;
            AddInside(a); AddInside(b);
        }

        static void AddInside(Vector2 p)
        {
            int n = Physics2D.OverlapPoint(p, NoFilter, overlap);
            for (int i = 0; i < n && insideN < insideBuf.Length; i++)
            {
                var c = overlap[i];
                if (c == null || c.isTrigger) continue;
                if (c.GetComponentInParent<Obstacle>() == null && c.GetComponentInParent<Destructible>() == null) continue;
                bool dup = false; for (int k = 0; k < insideN; k++) if (insideBuf[k] == c) dup = true;
                if (!dup) insideBuf[insideN++] = c;
            }
        }

        public void SetTint(Color c) { tint = c; sr.color = c; }

        static Projectile Get()
        {
            while (pool.Count > 0)
            {
                var p = pool.Pop();
                if (p != null) { p.gameObject.SetActive(true); return p; }
            }
            var go = new GameObject("Projectile");
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sortingOrder = 20;
            if (FxLibrary.I != null && FxLibrary.I.unlit != null) sr.sharedMaterial = FxLibrary.I.unlit;   // tracers glow at night
            var pr = go.AddComponent<Projectile>();
            pr.sr = sr;
            return pr;
        }

        void Setup(Kind k, Sprite s, Vector2 pos, Vector2 d, float spd, float dmg, float kb, float rng, float scale)
        {
            kind = k; sr.sprite = s; dir = d.normalized; speed = spd; damage = dmg; knockback = kb; range = rng;
            travelled = 0f; age = 0f; baseScale = scale; retarget = 0f; trailT = 0f; target = null;
            pierce = 0; burn = chill = canFreeze = false;
            hitList.Clear();
            sr.sortingOrder = 20;
            transform.SetPositionAndRotation(pos, Quaternion.Euler(0, 0, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg));
            transform.localScale = Vector3.one * scale;
            sr.color = Color.white; tint = Color.white;
            ignoreN = 0;
            if (k != Kind.EnemyShot) { for (int i = 0; i < insideN; i++) ignore[i] = insideBuf[i]; ignoreN = insideN; }
        }

        bool Ignored(Collider2D c)
        {
            if (c == null) return true;
            for (int i = 0; i < ignoreN; i++) if (ignore[i] == c) return true;
            return false;
        }

        void Release()
        {
            gameObject.SetActive(false);
            pool.Push(this);
        }

        void Update()
        {
            float step = speed * Time.deltaTime;
            Vector2 pos = transform.position;
            age += Time.deltaTime;

            switch (kind)
            {
                case Kind.EnemyShot: UpdateEnemyShot(pos, step); return;
                case Kind.Bullet: UpdateBullet(pos, step); return;
                case Kind.Flame: UpdateFlame(pos, step); return;
                case Kind.Rocket: UpdateRocket(pos, step); return;
                default: UpdateGrenade(pos, step); return;
            }
        }

        void UpdateBullet(Vector2 pos, float step)
        {
            int n = Physics2D.Raycast(pos, dir, NoFilter, hits, step);
            float best = float.MaxValue; int bi = -1;
            for (int i = 0; i < n; i++)
            {
                var c = hits[i].collider;
                if (c == null || c.isTrigger || Ignored(c)) continue;
                if (c.GetComponentInParent<PlayerController>() != null) continue;
                var eh = c.GetComponentInParent<EnemyHealth>();
                if (eh != null && (eh.IsDead || hitList.Contains(eh))) continue;
                if (hits[i].distance < best) { best = hits[i].distance; bi = i; }
            }
            if (bi >= 0)
            {
                var h = hits[bi];
                var eh = h.collider.GetComponentInParent<EnemyHealth>();
                if (eh != null)
                {
                    eh.TakeDamage(damage, dir, knockback, false, h.point);
                    if (burn) eh.Ignite(6f + damage * 0.5f, 3f);
                    if (chill) eh.Chill(0.45f, 2.5f, canFreeze);
                    if (pierce > 0)
                    {
                        pierce--; hitList.Add(eh);
                        transform.position = h.point + dir * 0.05f;
                        travelled += h.distance;
                        return;
                    }
                }
                else
                {
                    Fx.Sparks(h.point, h.normal);
                    h.collider.GetComponentInParent<Destructible>()?.TakeDamage(damage);
                }
                Release();
                return;
            }
            transform.position = pos + dir * step;
            travelled += step;
            // fade out near max range
            if (travelled > range * 0.8f) sr.color = new Color(tint.r, tint.g, tint.b, Mathf.Clamp01((range - travelled) / (range * 0.2f)));
            if (travelled >= range) Release();
        }

        void UpdateGrenade(Vector2 pos, float step)
        {
            // flies in an arc (scale grows mid-flight), explodes on arrival or on touching an enemy
            travelled += step;
            Vector2 next = pos + dir * step;
            transform.position = next;
            float t = Mathf.Clamp01(travelled / Mathf.Max(0.01f, range));
            transform.localScale = Vector3.one * baseScale * (1f + Mathf.Sin(t * Mathf.PI) * 0.8f);
            transform.Rotate(0, 0, 720f * Time.deltaTime);
            if (TouchingEnemy(next, 0.25f) || travelled >= range)
            {
                Fx.Explosion(next, explodeRadius, damage, knockback);
                Release();
            }
        }

        bool TouchingEnemy(Vector2 p, float r)
        {
            int n = Physics2D.OverlapCircle(p, r, NoFilter, overlap);
            for (int i = 0; i < n; i++)
            {
                var eh = overlap[i] != null ? overlap[i].GetComponentInParent<EnemyHealth>() : null;
                if (eh != null && !eh.IsDead) return true;
            }
            return false;
        }

        void UpdateFlame(Vector2 pos, float step)
        {
            float life = range / Mathf.Max(0.1f, speed);
            float t = Mathf.Clamp01(age / life);
            transform.position = pos + dir * step;
            transform.Rotate(0, 0, 200f * Time.deltaTime);
            float s = Mathf.Lerp(0.45f, 2.1f, t);
            transform.localScale = Vector3.one * s;
            Color c = t < 0.35f ? Color.Lerp(new Color(1f, 0.95f, 0.6f, 0.95f), new Color(1f, 0.55f, 0.15f, 0.85f), t / 0.35f)
                                : Color.Lerp(new Color(1f, 0.55f, 0.15f, 0.85f), new Color(0.35f, 0.15f, 0.1f, 0f), (t - 0.35f) / 0.65f);
            sr.color = c;

            int n = Physics2D.OverlapCircle(pos, 0.2f * s + 0.1f, NoFilter, overlap);
            for (int i = 0; i < n; i++)
            {
                var eh = overlap[i] != null ? overlap[i].GetComponentInParent<EnemyHealth>() : null;
                if (eh == null || eh.IsDead || hitList.Contains(eh)) continue;
                hitList.Add(eh);
                eh.DamageQuiet(damage, dir);
                eh.Ignite(burnDps, 2.5f);
            }
            if (t >= 1f) Release();
        }

        void UpdateRocket(Vector2 pos, float step)
        {
            speed = Mathf.Min(speed + 22f * Time.deltaTime, 22f);   // accelerates
            // home in on the nearest zombie ahead
            retarget -= Time.deltaTime;
            if (retarget <= 0f || target == null || target.IsDead)
            {
                retarget = 0.15f; target = null; float best = 10f;
                foreach (var c in EnemyChase.All)
                {
                    if (c == null) continue;
                    Vector2 d = (Vector2)c.transform.position - pos;
                    float m = d.magnitude;
                    if (m > best || Vector2.Angle(dir, d) > 75f) continue;
                    var eh = c.GetComponent<EnemyHealth>();
                    if (eh == null || eh.IsDead) continue;
                    best = m; target = eh;
                }
            }
            if (target != null && age > 0.08f)
            {
                Vector2 want = ((Vector2)target.transform.position - pos).normalized;
                float a = Vector2.SignedAngle(dir, want);
                dir = Quaternion.Euler(0, 0, Mathf.Clamp(a, -260f * Time.deltaTime, 260f * Time.deltaTime)) * dir;
            }
            transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);

            // smoke trail
            trailT -= Time.deltaTime;
            var L = FxLibrary.I;
            if (trailT <= 0f && L != null)
            {
                trailT = 0.025f;
                Fx.Spawn(L.smoke, pos - dir * 0.2f, Random.Range(0, 360f), 0.22f, new Color(0.7f, 0.68f, 0.65f, 0.6f), 0.5f, 18, Random.insideUnitCircle * 0.3f, 2f, 0f, 2.2f, 0f);
                Fx.Spawn(L.glow, pos - dir * 0.15f, 0, 0.35f, new Color(1f, 0.6f, 0.2f, 0.8f), 0.08f, 19, default, 0, 0, 0.5f, 0f, true);
            }

            // hit anything solid (except cover the player is inside), or a zombie
            int n = Physics2D.Raycast(pos, dir, NoFilter, hits, step);
            for (int i = 0; i < n; i++)
            {
                var c = hits[i].collider;
                if (c == null || c.isTrigger || Ignored(c) || c.GetComponentInParent<PlayerController>() != null) continue;
                var eh = c.GetComponentInParent<EnemyHealth>();
                if (eh != null && eh.IsDead) continue;
                Explode(hits[i].point);
                return;
            }
            Vector2 next = pos + dir * step;
            transform.position = next;
            travelled += step;
            if (TouchingEnemy(next, 0.3f) || travelled >= range) Explode(next);
        }

        void Explode(Vector2 p)
        {
            Fx.Explosion(p, explodeRadius, damage, knockback, 0f, SoundLibrary.I != null ? SoundLibrary.I.rocketExplosion : null);
            Release();
        }

        void UpdateEnemyShot(Vector2 pos, float step)
        {
            int n = Physics2D.Raycast(pos, dir, NoFilter, hits, step);
            float best = float.MaxValue; int bi = -1;
            var inside = PlayerController.InsideObstacle;
            for (int i = 0; i < n; i++)
            {
                var c = hits[i].collider;
                if (c == null || c.isTrigger || c == inside) continue;
                if (c.GetComponentInParent<EnemyHealth>() != null) continue;   // flies past other enemies
                if (hits[i].distance < best) { best = hits[i].distance; bi = i; }
            }
            if (bi >= 0)
            {
                var h = hits[bi];
                var ph = h.collider.GetComponentInParent<PlayerHealth>();
                if (ph != null) ph.TakeDamage(damage);
                var L = FxLibrary.I;
                if (L != null) Fx.Spawn(L.glow, h.point, 0, 0.35f, tint, 0.2f, 18, default, 0, 0, 1.8f, 0f, true);
                Release();
                return;
            }
            transform.position = pos + dir * step;
            travelled += step;
            if (travelled >= range) Release();
        }
    }
}

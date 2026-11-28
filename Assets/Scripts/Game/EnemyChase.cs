using System.Collections.Generic;
using UnityEngine;

namespace ZS
{
    /// <summary>
    /// Enemy movement: chases the player, steers around obstacles (cars, rocks, trees) and other enemies,
    /// turns smoothly, plays walk/attack frames, and can do sprint bursts (runner) or a wind-up rush (charger).
    /// Styles: Straight, ZigZag, Wobble (for bugs drawn as still images).
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class EnemyChase : MonoBehaviour
    {
        public enum Style { Straight, ZigZag, Wobble }

        public static readonly List<EnemyChase> All = new List<EnemyChase>();

        public string typeName = "Zombie";
        public Style style = Style.Straight;
        public float moveSpeed = 1.2f;
        public float turnSpeed = 360f;      // degrees per second
        public float attackRange = 0.9f;
        public float separationRadius = 0.8f;
        public float separationStrength = 1.5f;

        [Header("ZigZag / Wobble")]
        public float zigAmplitude = 0.8f;
        public float zigFrequency = 3f;
        public float wobbleDegrees = 12f;

        [Header("Sprint bursts (0 interval = never)")]
        public float burstInterval = 0f;
        public float burstDuration = 0.7f;
        public float burstMultiplier = 2f;
        public float burstWindUp = 0f;      // > 0: stops, shakes, then rushes in a straight line (charger)

        [Header("Visuals")]
        public Transform body;
        public SpriteAnim anim;
        public Sprite[] walkFrames;  public float walkFps = 15f;
        public Sprite[] attackFrames; public float attackFps = 15f;

        [Header("Damage to player")]
        public float contactDamage = 10f;
        public float damageInterval = 1f;   // for enemies without an attack animation

        [Header("Ranged attack (0 interval = melee only)")]
        public float rangedInterval = 0f;
        public float shotSpeed = 9f;
        public float shotDamage = 6f;
        public bool acidShot = false;       // spitter: green blob instead of a bullet

        [Header("Special")]
        public bool dormant;                // eater: sits still until woken

        public bool Bursting => burstT > 0f || lungeT > 0f;
        float rangedT;
        float slowMul = 1f, slowT, lungeT, lungeMul;
        EnemyHealth health;

        /// <summary>Slow down for a while (freeze gun, frost rounds).</summary>
        public void Chill(float mul, float seconds) { slowMul = Mathf.Min(mul, slowT > 0f ? slowMul : 1f); slowT = Mathf.Max(slowT, seconds); }
        /// <summary>Sudden rush straight at the player (eater waking up).</summary>
        public void Lunge(float seconds, float mul) { lungeT = seconds; lungeMul = mul; }

        Rigidbody2D rb; Collider2D myCol;
        float phase;
        bool attacking;
        float stunT, dmgT;
        float burstTimer, burstT, windT; Vector2 burstDir;
        Vector3 bodyScale;
        int avoidSign; float avoidMemory;
        static readonly RaycastHit2D[] castHits = new RaycastHit2D[8];

        /// <summary>Briefly stop steering so knockback can push the enemy.</summary>
        public void Stun(float seconds) { stunT = Mathf.Max(stunT, seconds); }

        void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            myCol = GetComponent<Collider2D>();
            health = GetComponent<EnemyHealth>();
            phase = Random.value * 10f;
            burstTimer = burstInterval * Random.Range(0.4f, 1.2f);
        }

        void OnEnable() { All.Add(this); }
        void OnDisable() { All.Remove(this); }

        void Start()
        {
            if (body != null) bodyScale = body.localScale;
            if (!dormant && anim != null && walkFrames != null && walkFrames.Length > 0)
                anim.Play(walkFrames, walkFps, true);
        }

        void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            var player = PlayerController.Instance;
            if (player == null) { rb.linearVelocity = Vector2.zero; return; }

            Vector2 pos = rb.position;
            Vector2 toPlayer = (Vector2)player.transform.position - pos;
            float dist = toPlayer.magnitude;
            Vector2 dir = dist > 0.001f ? toPlayer / dist : Vector2.right;

            if (stunT > 0f) { stunT -= dt; return; }
            if (dormant) { rb.linearVelocity = Vector2.zero; return; }
            avoidMemory -= dt;
            if (slowT > 0f) { slowT -= dt; if (slowT <= 0f) slowMul = 1f; }

            // ---- attack when close
            bool inRange = dist <= attackRange;
            bool melee = rangedInterval <= 0f;
            // player hiding inside a car/rock: zombies touching that obstacle can still hit them
            var inside = PlayerController.InsideObstacle;
            if (!inRange && melee && inside != null && dist < 5f && myCol != null && myCol.Distance(inside).distance < 0.2f) inRange = true;
            if (inRange && !melee && Blocked(pos, toPlayer, dist)) inRange = false;   // no clear shot: keep walking
            rangedT -= dt;
            if (inRange && rangedInterval > 0f && rangedT <= 0f && !(PlayerHealth.Instance != null && PlayerHealth.Instance.IsDead))
            {
                rangedT = rangedInterval * Random.Range(0.8f, 1.2f);
                FireAtPlayer(pos, dir);
            }
            dmgT -= dt;
            if (melee && inRange && dmgT <= 0f && (attackFrames == null || attackFrames.Length == 0))
            {
                dmgT = damageInterval;
                if (contactDamage > 0f) PlayerHealth.Instance?.TakeDamage(contactDamage, health);
            }
            if (inRange && !attacking && attackFrames != null && attackFrames.Length > 0)
            {
                attacking = true;
                if (melee && contactDamage > 0f) PlayerHealth.Instance?.TakeDamage(contactDamage, health);
                anim?.Play(attackFrames, attackFps, false, () =>
                {
                    attacking = false;
                    anim.Play(walkFrames, walkFps, true, null, true);
                }, true);
            }

            // ---- desired direction
            Vector2 desired = dir;
            if (style == Style.ZigZag && dist > attackRange * 2f && burstT <= 0f)
            {
                Vector2 side = new Vector2(-dir.y, dir.x);
                desired = (dir + side * Mathf.Sin(Time.time * zigFrequency + phase) * zigAmplitude).normalized;
            }

            // ---- sprint bursts / charger wind-up
            float speed = inRange ? moveSpeed * 0.2f : moveSpeed;
            if (burstInterval > 0f)
            {
                if (windT > 0f)
                {
                    windT -= dt; speed = 0f;
                    if (body != null) body.localScale = bodyScale * (1f + Mathf.Sin(Time.time * 60f) * 0.06f);
                    if (windT <= 0f) { burstT = burstDuration; if (body != null) body.localScale = bodyScale; }
                }
                else if (burstT > 0f)
                {
                    burstT -= dt; speed = moveSpeed * burstMultiplier;
                    if (burstWindUp > 0f) desired = burstDir;   // charger rushes in a straight line
                }
                else
                {
                    burstTimer -= dt;
                    if (burstTimer <= 0f && dist < 10f && dist > attackRange + 1f)
                    {
                        burstTimer = burstInterval * Random.Range(0.7f, 1.3f);
                        if (burstWindUp > 0f) { windT = burstWindUp; burstDir = dir; }
                        else burstT = burstDuration;
                    }
                }
            }

            if (lungeT > 0f) { lungeT -= dt; speed = moveSpeed * lungeMul; desired = dir; }
            speed *= slowT > 0f ? slowMul : 1f;

            // ---- steer around obstacles
            if (speed > 0f) desired = AvoidObstacles(pos, desired);

            // ---- separation from other enemies
            Vector2 push = Vector2.zero;
            for (int i = 0; i < All.Count; i++)
            {
                var o = All[i];
                if (o == this) continue;
                Vector2 d = pos - (Vector2)o.transform.position;
                float m = d.magnitude;
                if (m > 0.0001f && m < separationRadius) push += d / m * (1f - m / separationRadius);
            }

            Vector2 vel = desired * speed + push * separationStrength;
            rb.linearVelocity = Vector2.Lerp(rb.linearVelocity, vel, Bursting ? 0.5f : 0.25f);

            // ---- face movement (or player when attacking / winding up)
            Vector2 face = (inRange || windT > 0f) ? dir : (rb.linearVelocity.sqrMagnitude > 0.01f ? rb.linearVelocity : dir);
            float targetAngle = Mathf.Atan2(face.y, face.x) * Mathf.Rad2Deg;
            if (style == Style.Wobble) targetAngle += Mathf.Sin(Time.time * (burstT > 0f ? 30f : 18f) + phase) * wobbleDegrees;
            if (body != null)
            {
                float a = Mathf.MoveTowardsAngle(body.eulerAngles.z, targetAngle, turnSpeed * (burstT > 0f ? 2f : 1f) * dt);
                body.rotation = Quaternion.Euler(0, 0, a);
            }
        }

        static readonly RaycastHit2D[] losHits = new RaycastHit2D[6];
        bool Blocked(Vector2 pos, Vector2 toPlayer, float dist)
        {
            int n = Physics2D.Raycast(pos, toPlayer / Mathf.Max(0.001f, dist), ContactFilter2D.noFilter, losHits, dist);
            var inside = PlayerController.InsideObstacle;
            for (int i = 0; i < n; i++)
                if (losHits[i].collider != null && losHits[i].collider != inside && losHits[i].collider.GetComponentInParent<Obstacle>() != null) return true;
            return false;
        }

        void FireAtPlayer(Vector2 pos, Vector2 dir)
        {
            var L = FxLibrary.I; if (L == null) return;
            Vector2 d = Quaternion.Euler(0, 0, Random.Range(-6f, 6f)) * dir;
            if (acidShot)
                Projectile.FireEnemy(L.glow, pos + dir * 0.4f, d, shotSpeed, shotDamage, new Color(0.55f, 1f, 0.25f, 1f), 0.45f);
            else
            {
                Projectile.FireEnemy(L.bullet, pos + dir * 0.5f, d, shotSpeed, shotDamage, new Color(1f, 0.45f, 0.35f, 1f), 1f);
                Fx.MuzzleFlash(pos + dir * 0.55f, dir, 0.4f);
                if (SoundLibrary.I != null) SoundLibrary.PlayAt(SoundLibrary.I.enemyShot, pos, 0.3f, 0.08f, 0.8f);
            }
        }

        Vector2 AvoidObstacles(Vector2 pos, Vector2 desired)
        {
            float r = myCol is CircleCollider2D cc ? cc.radius * Mathf.Abs(transform.lossyScale.x) : 0.3f;
            const float look = 1.4f;
            int n = Physics2D.CircleCast(pos, r * 0.9f, desired, ContactFilter2D.noFilter, castHits, look);
            float best = float.MaxValue; int bi = -1;
            for (int i = 0; i < n; i++)
            {
                var c = castHits[i].collider;
                if (c == null || c == myCol || c.isTrigger) continue;
                if (c.GetComponentInParent<Obstacle>() == null) continue;
                if (castHits[i].distance < best) { best = castHits[i].distance; bi = i; }
            }
            if (bi < 0) return desired;
            Vector2 nrm = castHits[bi].normal;
            Vector2 tangent = new Vector2(-nrm.y, nrm.x);
            // pick a side once and keep it while blocked (stops left/right jitter in front of a car)
            if (avoidMemory <= 0f || avoidSign == 0)
            {
                float d = Vector2.Dot(tangent, desired);
                if (Mathf.Abs(d) < 0.25f)   // head-on: go round the nearer end of the obstacle
                    d = Vector2.Dot(tangent, pos - (Vector2)castHits[bi].collider.bounds.center);
                avoidSign = d >= 0f ? 1 : -1;
            }
            avoidMemory = 0.8f;
            tangent *= avoidSign;
            float w = 1f - Mathf.Clamp01(best / look);
            return (desired * (1f - w) * 0.6f + tangent * (0.5f + w) + nrm * w * 0.25f).normalized;
        }
    }
}

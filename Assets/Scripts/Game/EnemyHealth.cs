using UnityEngine;

namespace ZS
{
    /// <summary>
    /// Enemy health with a health bar (+ % text), red hit flash, knockback, blood, and a death animation
    /// (death frames if the art has them, otherwise a squash-and-fade). Corpses stay a while then fade.
    /// </summary>
    [RequireComponent(typeof(EnemyChase))]
    public class EnemyHealth : MonoBehaviour
    {
        public static int Kills;
        public static System.Action<EnemyHealth> OnKilled;

        public float maxHealth = 40f;
        public float knockbackResist = 0f;            // 0 = full knockback, 1 = immune
        public Color bloodColor = new Color(0.6f, 0.05f, 0.05f, 0.9f);
        public Sprite[] deathFramesA, deathFramesB;
        public float deathFps = 12f;
        public float corpseTime = 6f;
        public float healthDropChance = 0.07f;
        public float healthDropAmount = 15f;
        public bool showPercent = true;
        public bool isBoss;
        public static float BuffDropChance = 0.04f;   // damage / sprint / god power-ups

        /// <summary>Fires when this enemy dies (bloater explosion, splitter babies, headless body...).</summary>
        public event System.Action<EnemyHealth> Died;

        public float Health { get; private set; }
        public float Percent => Mathf.Clamp01(Health / maxHealth);
        public bool IsDead { get; private set; }

        EnemyChase chase; Rigidbody2D rb; Collider2D col; SpriteRenderer bodySR;
        Color baseColor;
        float flash, deadT, barShowT;
        Transform bar; SpriteRenderer barFill, barBg; TextMesh pctText;
        Vector3 deathScaleFrom; float deathSpin;
        float burnT, burnDps, burnTick, chillT, frozenT; int chillStacks;

        void Awake()
        {
            chase = GetComponent<EnemyChase>();
            rb = GetComponent<Rigidbody2D>();
            col = GetComponent<Collider2D>();
            bodySR = chase.body != null ? chase.body.GetComponent<SpriteRenderer>() : GetComponentInChildren<SpriteRenderer>();
            baseColor = bodySR != null ? bodySR.color : Color.white;
            Health = maxHealth;
        }

        void Start() { BuildBar(); }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Kills = 0; OnKilled = null; }

        void BuildBar()
        {
            var L = FxLibrary.I;
            if (L == null || L.white == null) return;
            float h = bodySR != null && bodySR.sprite != null ? Mathf.Max(bodySR.bounds.extents.x, bodySR.bounds.extents.y) : 0.5f;
            bar = new GameObject("HealthBar").transform;
            bar.SetParent(transform, false);
            bar.localPosition = new Vector3(0, Mathf.Clamp(h * 0.9f, 0.45f, 1.4f) + 0.15f, 0);
            barBg = MakeBarPart(L.white, new Color(0, 0, 0, 0.7f), 40);
            barFill = MakeBarPart(L.white, Color.green, 41);
            barBg.transform.localScale = new Vector3(0.9f * 16f, 0.12f * 16f, 1);   // white sprite is 4px = 1/16 unit
            if (showPercent)
            {
                var tgo = new GameObject("Pct");
                tgo.transform.SetParent(bar, false);
                tgo.transform.localPosition = new Vector3(0.5f, 0.02f, 0);
                pctText = tgo.AddComponent<TextMesh>();
                pctText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                pctText.GetComponent<MeshRenderer>().sharedMaterial = pctText.font.material;
                pctText.GetComponent<MeshRenderer>().sortingOrder = 42;
                pctText.fontSize = 48; pctText.characterSize = 0.05f;
                pctText.anchor = TextAnchor.MiddleLeft; pctText.color = Color.white;
            }
            bar.gameObject.SetActive(false);
        }

        SpriteRenderer MakeBarPart(Sprite s, Color c, int order)
        {
            var go = new GameObject("bar");
            go.transform.SetParent(bar, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = s; sr.color = c; sr.sortingOrder = order;
            if (FxLibrary.I != null && FxLibrary.I.unlit != null) sr.sharedMaterial = FxLibrary.I.unlit;   // readable at night
            return sr;
        }

        /// <summary>Bigger, tougher version (used for the last-wave brutes).</summary>
        /// <summary>Harder levels: more health.</summary>
        public void ScaleHealth(float m) { maxHealth *= m; Health = maxHealth; }

        public void MakeBoss(float hpMultiplier, float scaleMultiplier)
        {
            maxHealth *= hpMultiplier; Health = maxHealth;
            knockbackResist = Mathf.Max(knockbackResist, 0.85f);
            healthDropChance = 1f; healthDropAmount = 35f;
            if (chase.body != null) chase.body.localScale *= scaleMultiplier;
            var cc = col as CircleCollider2D; if (cc != null) cc.radius *= scaleMultiplier;
            var sh = transform.Find("Shadow"); if (sh != null) sh.localScale *= scaleMultiplier;
            chase.separationRadius *= scaleMultiplier;
            chase.attackRange *= Mathf.Lerp(1f, scaleMultiplier, 0.5f);
            if (bodySR != null) { baseColor = new Color(1f, 0.82f, 0.78f, baseColor.a); bodySR.color = baseColor; }
        }

        public void TakeDamage(float dmg, Vector2 dir, float knockback, bool explosive = false, Vector2? hitPoint = null)
        {
            if (IsDead) return;
            Health -= dmg;
            flash = 0.09f;
            barShowT = 3f;
            float kb = knockback * (1f - knockbackResist);
            if (kb > 0f) { rb.AddForce(dir * kb, ForceMode2D.Impulse); chase.Stun(explosive ? 0.35f : 0.08f); }
            Fx.Blood(hitPoint ?? (Vector2)transform.position, dir, bloodColor, explosive ? 2f : 0.8f);
            if (Health <= 0f) Die(dir, explosive);
        }

        /// <summary>Damage without blood or knockback (fire ticks, flames).</summary>
        public void DamageQuiet(float dmg, Vector2 dir)
        {
            if (IsDead) return;
            Health -= dmg;
            barShowT = 3f;
            if (flash <= 0f) flash = 0.04f;
            if (Health <= 0f) Die(dir.sqrMagnitude > 0.001f ? dir : Random.insideUnitCircle.normalized, false);
        }

        /// <summary>Set on fire: damage over time, orange tint, little flames.</summary>
        public void Ignite(float dps, float seconds)
        {
            if (IsDead) return;
            burnDps = Mathf.Max(burnDps, dps); burnT = Mathf.Max(burnT, seconds);
        }

        /// <summary>Slow down. With canFreeze, the 4th hit in a row freezes it solid for a moment.</summary>
        public void Chill(float speedMul, float seconds, bool canFreeze)
        {
            if (IsDead) return;
            chase.Chill(speedMul, seconds);
            chillT = seconds;
            if (!canFreeze) return;
            chillStacks++;
            if (chillStacks >= 4 && frozenT <= 0f)
            {
                chillStacks = 0; frozenT = isBoss ? 0.5f : 1.4f;
                chase.Stun(frozenT);
                var L = FxLibrary.I;
                if (L != null) Fx.Spawn(L.ring, transform.position, 0, 0.5f, new Color(0.7f, 0.95f, 1f, 0.9f), 0.3f, 22, default, 0, 0, 3f, 0f, true);
            }
        }

        void UpdateStatus()
        {
            float dt = Time.deltaTime;
            frozenT -= dt;
            if (chillT > 0f) { chillT -= dt; if (chillT <= 0f) chillStacks = 0; }
            if (burnT > 0f)
            {
                burnT -= dt; burnTick -= dt;
                if (burnTick <= 0f)
                {
                    burnTick = 0.25f;
                    var L = FxLibrary.I;
                    if (L != null)
                        Fx.Spawn(L.glow, (Vector2)transform.position + Random.insideUnitCircle * 0.25f, 0, 0.35f, new Color(1f, 0.6f, 0.15f, 0.85f), 0.35f, 19,
                                 new Vector2(0, 0.8f), 1f, 0, 0.3f, 0f, true);
                    DamageQuiet(burnDps * 0.25f, Vector2.zero);
                }
                if (burnT <= 0f) burnDps = 0f;
            }
        }

        Color StatusColor()
        {
            if (frozenT > 0f) return new Color(0.55f, 0.85f, 1f, baseColor.a);
            if (burnT > 0f) return Color.Lerp(baseColor, new Color(1f, 0.55f, 0.2f, baseColor.a), 0.45f + 0.15f * Mathf.Sin(Time.time * 20f));
            if (chillT > 0f) return Color.Lerp(baseColor, new Color(0.6f, 0.85f, 1f, baseColor.a), 0.55f);
            return baseColor;
        }

        void Die(Vector2 dir, bool explosive)
        {
            IsDead = true;
            Health = 0;
            Kills++;
            burnT = chillT = frozenT = 0f;
            SoundLibrary.EnemyDeath(this);
            OnKilled?.Invoke(this);
            Died?.Invoke(this);
            float dropMul = PlayerStats.I != null ? PlayerStats.I.dropMul : 1f;
            if (isBoss || Random.value < BuffDropChance) BuffPickup.Spawn((Vector2)transform.position + Random.insideUnitCircle * 0.5f);
            if (Random.value < healthDropChance * dropMul) HealthPickup.Spawn((Vector2)transform.position + Random.insideUnitCircle * 0.3f, healthDropAmount);
            chase.enabled = false;
            col.enabled = false;
            rb.linearVelocity = dir * (explosive ? 5f : 2f);
            if (bar != null) bar.gameObject.SetActive(false);
            var shadow = transform.Find("Shadow"); if (shadow != null) shadow.gameObject.SetActive(false);
            if (bodySR != null) { bodySR.sortingOrder = -50; bodySR.color = baseColor; }

            var L = FxLibrary.I;
            if (L != null && L.blood != null && L.blood.Length > 0)
                Fx.Decal(L.blood[Random.Range(0, L.blood.Length)], (Vector2)transform.position + dir * 0.3f,
                         Random.Range(0.7f, 1.1f) * (chase.body != null ? Mathf.Max(0.6f, chase.body.localScale.x) : 1f), bloodColor);
            Fx.Blood(transform.position, dir, bloodColor, explosive ? 3f : 1.5f);

            Sprite[] frames = (deathFramesA != null && deathFramesA.Length > 0) ? deathFramesA : null;
            if (deathFramesB != null && deathFramesB.Length > 0 && (frames == null || Random.value < 0.5f)) frames = deathFramesB;
            if (frames != null && chase.anim != null)
            {
                chase.anim.Play(frames, deathFps, false, null, true);
                if (chase.body != null)   // fall in the direction of the hit
                    chase.body.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(-dir.y, -dir.x) * Mathf.Rad2Deg + 180f);
            }
            else
            {
                if (chase.anim != null) chase.anim.enabled = false;
                deathScaleFrom = chase.body != null ? chase.body.localScale : Vector3.one;
                deathSpin = Random.Range(-200f, 200f);
            }
            deadT = 0f;
        }

        void Update()
        {
            if (!IsDead)
            {
                UpdateStatus();
                if (IsDead) return;
                if (bodySR != null)
                {
                    flash -= Time.deltaTime;
                    bodySR.color = flash > 0f ? new Color(1f, 0.35f, 0.3f, baseColor.a) : StatusColor();
                }
                if (bar != null)
                {
                    barShowT -= Time.deltaTime;
                    bool show = Health < maxHealth && barShowT > 0f;
                    if (bar.gameObject.activeSelf != show) bar.gameObject.SetActive(show);
                    if (show)
                    {
                        float p = Percent;
                        barFill.transform.localScale = new Vector3(0.9f * 16f * p, 0.12f * 16f, 1);
                        barFill.transform.localPosition = new Vector3(-0.45f * (1f - p), 0, 0);
                        barFill.color = Color.Lerp(new Color(0.9f, 0.15f, 0.1f), new Color(0.3f, 0.9f, 0.25f), p);
                        if (pctText != null) pctText.text = Mathf.CeilToInt(p * 100f) + "%";
                    }
                }
                return;
            }

            // ---- dead: slide to a stop, squash (if no death frames), then fade and remove
            deadT += Time.deltaTime;
            rb.linearVelocity = Vector2.Lerp(rb.linearVelocity, Vector2.zero, 6f * Time.deltaTime);
            if (deadT > 0.6f && rb.simulated) rb.simulated = false;

            if (chase.anim != null && !chase.anim.enabled && chase.body != null && deadT < 0.35f)
            {
                float t = deadT / 0.35f;
                chase.body.localScale = Vector3.Scale(deathScaleFrom, new Vector3(1f + 0.25f * t, 1f - 0.45f * t, 1f));
                chase.body.Rotate(0, 0, deathSpin * Time.deltaTime);
                if (bodySR != null) bodySR.color = Color.Lerp(baseColor, baseColor * new Color(0.45f, 0.4f, 0.4f, 1f), t);
            }

            if (deadT > corpseTime && bodySR != null)
            {
                float a = 1f - Mathf.Clamp01((deadT - corpseTime) / 1.5f);
                var c = bodySR.color; c.a = a; bodySR.color = c;
                if (a <= 0f) Destroy(gameObject);
            }
        }
    }
}

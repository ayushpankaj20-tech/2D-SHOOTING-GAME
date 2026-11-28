using UnityEngine;

namespace ZS
{
    /// <summary>Player health: damage with a short invulnerability window, healing, and death (-> GAME OVER).</summary>
    public class PlayerHealth : MonoBehaviour
    {
        public static PlayerHealth Instance { get; private set; }
        public float maxHealth = 300f;
        public bool godMode = false;           // tick on in the Inspector for testing
        public float invulnerableAfterHit = 0.35f;

        public float Health { get; private set; }
        public int HitsTaken { get; private set; }
        public bool IsDead { get; private set; }
        public float LastHitTime { get; private set; } = -99f;
        public float LastHealTime { get; private set; } = -99f;
        public event System.Action Died;

        SpriteRenderer sr; float flash, invulnT;

        void Awake() { Instance = this; Health = maxHealth; }
        void OnDestroy() { if (Instance == this) Instance = null; }
        void Start() { var pc = GetComponent<PlayerController>(); sr = pc != null ? pc.bodyRenderer : GetComponentInChildren<SpriteRenderer>(); }

        /// <summary>Upgrade: raise max health and heal to full.</summary>
        public void MultiplyMaxHealth(float m) { maxHealth *= m; Health = maxHealth; LastHealTime = Time.unscaledTime; }

        public void Heal(float amount)
        {
            if (IsDead) return;
            Health = Mathf.Min(maxHealth, Health + amount);
            LastHealTime = Time.unscaledTime;
        }

        /// <summary>Heal without the green screen flash (regeneration, vampire).</summary>
        public void SetHealth(float h) { Health = Mathf.Clamp(h, 1f, maxHealth); }
        public void HealSilent(float amount) { if (!IsDead) Health = Mathf.Min(maxHealth, Health + amount); }

        public void TakeDamage(float dmg) => TakeDamage(dmg, null);

        /// <summary>attacker = the zombie that hit you (for THORNS).</summary>
        public void TakeDamage(float dmg, EnemyHealth attacker)
        {
            if (IsDead || invulnT > 0f) return;
            if (PlayerStats.I != null && PlayerStats.I.GodBuff) return;   // GOD MODE power-up
            HitsTaken++;
            invulnT = invulnerableAfterHit;
            flash = 0.12f;
            LastHitTime = Time.unscaledTime;
            CameraFollow.Shake(0.15f);
            var st = PlayerStats.I;
            if (st != null)
            {
                if (attacker != null && !attacker.IsDead && st.thorns > 0f)
                {
                    Vector2 d = attacker.transform.position - transform.position;
                    attacker.TakeDamage(st.thorns, d.sqrMagnitude > 0.001f ? d.normalized : Vector2.up, 4f);
                }
                st.TryShockwave(transform.position);
                dmg *= 1f - st.armor;
            }
            if (godMode) return;
            Health = Mathf.Max(0f, Health - dmg);
            if (Health <= 0f)
            {
                if (st != null && st.secondWind && !st.secondWindUsed)
                {
                    st.secondWindUsed = true;
                    Health = maxHealth * 0.5f;
                    invulnT = 1.5f;
                    LastHealTime = Time.unscaledTime;
                    st.TryShockwave(transform.position, true);
                    GameUI.Toast("SECOND WIND!");
                    return;
                }
                Die();
            }
        }

        void Die()
        {
            IsDead = true;
            var pc = GetComponent<PlayerController>();
            var sh = GetComponent<PlayerShooter>();
            if (sh != null) { sh.SetFireHeld(false); sh.enabled = false; }
            if (pc != null)
            {
                pc.enabled = false;
                if (pc.body != null)
                {
                    pc.body.localScale = pc.body.localScale * 0.92f;
                    pc.body.Rotate(0, 0, 70f);
                }
            }
            var rb = GetComponent<Rigidbody2D>(); if (rb != null) { rb.linearVelocity = Vector2.zero; rb.simulated = false; }
            var shadow = transform.Find("Shadow"); if (shadow != null) shadow.gameObject.SetActive(false);
            if (sr != null) { sr.color = new Color(0.55f, 0.35f, 0.35f); sr.sortingOrder = -45; }
            var L = FxLibrary.I;
            if (L != null && L.blood != null && L.blood.Length > 0)
                Fx.Decal(L.blood[0], transform.position, 1.4f, new Color(0.55f, 0.05f, 0.05f, 0.9f), -60);
            Fx.Blood(transform.position, Vector2.up, new Color(0.6f, 0.05f, 0.05f, 0.9f), 3f);
            CameraFollow.Shake(0.5f);
            if (SoundLibrary.I != null) SoundLibrary.Play(SoundLibrary.I.playerDeath, 1f, 0f);
            Died?.Invoke();
        }

        void Update()
        {
            invulnT -= Time.deltaTime;
            if (sr == null || IsDead) return;
            flash -= Time.deltaTime;
            bool god = PlayerStats.I != null && PlayerStats.I.GodBuff;
            sr.color = flash > 0f ? new Color(1f, 0.4f, 0.4f) : god ? Color.Lerp(Color.white, new Color(1f, 0.85f, 0.3f), 0.5f + 0.5f * Mathf.Sin(Time.time * 12f)) : Color.white;
        }
    }
}

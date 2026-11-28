using UnityEngine;

namespace ZS
{
    /// <summary>
    /// Everything the upgrade cards change that isn't a simple multiplier on the gun or movement:
    /// health magnet, regen, vampire, armor, crits, pierce, burn/frost rounds, thorns, second wind...
    /// Added to the player automatically.
    /// </summary>
    public class PlayerStats : MonoBehaviour
    {
        public static PlayerStats I { get; private set; }

        [Header("Health")]
        public bool magnet;              // health orbs fly to you from anywhere
        public float regen;              // HP per second
        public float vampire;            // HP per kill
        public float armor;              // 0..0.9 damage reduction
        public float dropMul = 1f;       // health-orb drop chance
        public float orbHealMul = 1f;
        public float thorns;             // damage to zombies that hit you
        public bool secondWind, secondWindUsed;
        public bool shockwave;

        [Header("Guns")]
        public float magazineMul = 1f;
        public float rangeMul = 1f;      // range + bullet speed
        public int pierce;
        public float critChance;
        public float scavenger;          // chance a shot is free
        public float spinMul = 1f;       // minigun spin-up speed
        public int extraPellets;
        public float explodeOnKill;
        public float burnChance, frostChance;
        public bool berserker, twinShot;

        [Header("Movement")]
        public bool adrenaline;

        float adrenalineT, shockCd;
        public float damageBuffT, sprintBuffT, godBuffT;   // power-up pickups

        public bool GodBuff => godBuffT > 0f;
        public bool SprintBuff => sprintBuffT > 0f;

        public void GiveBuff(BuffPickup.Kind k)
        {
            float d = BuffPickup.DurationOf(k);
            if (k == BuffPickup.Kind.Damage) damageBuffT = Mathf.Max(damageBuffT, d);
            else if (k == BuffPickup.Kind.Sprint) sprintBuffT = Mathf.Max(sprintBuffT, d);
            else godBuffT = Mathf.Max(godBuffT, d);
        }

        /// <summary>HUD line listing active power-ups.</summary>
        public string BuffText()
        {
            string s = "";
            if (damageBuffT > 0f) s += $"<color=#FF5544>DAMAGE x2 {Mathf.CeilToInt(damageBuffT)}</color>   ";
            if (sprintBuffT > 0f) s += $"<color=#55E6FF>SPRINT {Mathf.CeilToInt(sprintBuffT)}</color>   ";
            if (godBuffT > 0f) s += $"<color=#FFD633>GOD {Mathf.CeilToInt(godBuffT)}</color>";
            return s;
        }
        static int explodeDepth;

        public float SpeedBonus => (adrenalineT > 0f ? 1.3f : 1f) * (sprintBuffT > 0f ? 1.2f : 1f);

        /// <summary>Extra damage multiplier right now (berserker).</summary>
        public float DamageMul
        {
            get
            {
                var ph = PlayerHealth.Instance;
                float m = berserker && ph != null && ph.Health < ph.maxHealth * 0.4f ? 1.6f : 1f;
                return damageBuffT > 0f ? m * 2f : m;
            }
        }

        void Awake() { I = this; EnemyHealth.OnKilled += OnKill; }
        void OnDestroy() { if (I == this) I = null; EnemyHealth.OnKilled -= OnKill; }

        void Update()
        {
            adrenalineT -= Time.deltaTime;
            damageBuffT -= Time.deltaTime; sprintBuffT -= Time.deltaTime; godBuffT -= Time.deltaTime;
            shockCd -= Time.deltaTime;
            var ph = PlayerHealth.Instance;
            if (regen > 0f && ph != null && !ph.IsDead && ph.Health < ph.maxHealth) ph.HealSilent(regen * Time.deltaTime);
        }

        void OnKill(EnemyHealth e)
        {
            if (e == null) return;
            if (vampire > 0f) PlayerHealth.Instance?.HealSilent(vampire);
            if (adrenaline) adrenalineT = 2f;
            if (explodeOnKill > 0f && explodeDepth < 3 && Random.value < explodeOnKill)
            {
                explodeDepth++;
                var sh = PlayerController.Instance != null ? PlayerController.Instance.GetComponent<PlayerShooter>() : null;
                float dmg = 45f * (sh != null ? sh.damageMultiplier : 1f);
                Fx.Explosion(e.transform.position, 1.8f, dmg, 5f, 0f);
                explodeDepth--;
            }
        }

        /// <summary>Knock back and hurt every zombie near the player.</summary>
        public void TryShockwave(Vector2 pos, bool force = false)
        {
            if (!force && (!shockwave || shockCd > 0f)) return;
            shockCd = 2.5f;
            const float r = 2.8f;
            var snapshot = new System.Collections.Generic.List<EnemyChase>(EnemyChase.All);   // kills change the list
            foreach (var c in snapshot)
            {
                if (c == null) continue;
                Vector2 d = (Vector2)c.transform.position - pos;
                if (d.magnitude > r) continue;
                var eh = c.GetComponent<EnemyHealth>();
                if (eh != null && !eh.IsDead) eh.TakeDamage(20f, d.sqrMagnitude > 0.001f ? d.normalized : Random.insideUnitCircle.normalized, 9f, true);
            }
            var L = FxLibrary.I;
            if (L != null)
            {
                Fx.Spawn(L.ring, pos, 0, 0.6f, new Color(0.6f, 0.9f, 1f, 0.95f), 0.35f, 22, default, 0, 0, 9f, 0f, true);
                Fx.Spawn(L.glow, pos, 0, 2.5f, new Color(0.5f, 0.8f, 1f, 0.5f), 0.25f, 21, default, 0, 0, 2f, 0f, true);
            }
            CameraFollow.Shake(0.25f);
        }
    }
}

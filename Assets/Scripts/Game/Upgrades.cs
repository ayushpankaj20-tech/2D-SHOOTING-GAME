using System.Collections.Generic;
using UnityEngine;

namespace ZS
{
    public enum Rarity { Common, Rare, Epic, Legendary }

    public class Upgrade
    {
        public string title, desc;
        public Rarity rarity;
        public Color color;
        public System.Action apply;
        public Upgrade(string t, string d, Rarity r, System.Action a) { title = t; desc = d; rarity = r; color = Upgrades.RarityColor(r); apply = a; }
    }

    /// <summary>
    /// 40 different upgrades: 14 common, 12 rare, 9 epic, 5 legendary guns.
    /// Each can be picked once per level. The pick before the BOSS FIGHT always has a legendary gun;
    /// in levels 4 and 5 every pick has one.
    /// </summary>
    public static class Upgrades
    {
        static PlayerController PC => PlayerController.Instance;
        static PlayerShooter SH => PC != null ? PC.GetComponent<PlayerShooter>() : null;
        static PlayerHealth PH => PlayerHealth.Instance;
        static PlayerStats ST => PlayerStats.I;

        public static Color RarityColor(Rarity r) => r switch
        {
            Rarity.Common => new Color(0.78f, 0.84f, 0.9f),
            Rarity.Rare => new Color(0.3f, 0.62f, 1f),
            Rarity.Epic => new Color(1f, 0.55f, 0.15f),
            _ => new Color(0.74f, 0.36f, 1f),   // legendary = purple
        };

        public static string RarityName(Rarity r) => r.ToString().ToUpper();

        // ---- the three from the first pick of level 1
        public static Upgrade DamageBoost() => new Upgrade("DAMAGE BOOST", "+30% damage for every gun", Rarity.Common, () => { if (SH) SH.damageMultiplier *= 1.3f; });
        public static Upgrade StaminaRecharge() => new Upgrade("STAMINA RECHARGE", "+50% faster stamina recharge", Rarity.Common, () => { if (PC) PC.staminaRegen *= 1.5f; });
        public static Upgrade DoubleHealth() => new Upgrade("DOUBLE HEALTH", "Max health x2 (fully healed)", Rarity.Epic, () => { if (PH) PH.MultiplyMaxHealth(2f); });
        public static Upgrade HealthMagnet() => new Upgrade("HEALTH MAGNET", "Health orbs fly to you from anywhere on the map", Rarity.Common, () => { if (ST) ST.magnet = true; });

        static List<Upgrade> Normal() => new List<Upgrade>
        {
            // ---------------- COMMON (14)
            DamageBoost(), StaminaRecharge(), HealthMagnet(),
            new Upgrade("RAPID FIRE", "+20% fire rate", Rarity.Common, () => { if (SH) SH.fireRateMultiplier *= 1.2f; }),
            new Upgrade("FAST HANDS", "Reload 35% faster", Rarity.Common, () => { if (SH) SH.reloadMultiplier *= 0.65f; }),
            new Upgrade("SWIFT BOOTS", "+15% move speed", Rarity.Common, () => { if (PC) PC.moveSpeed *= 1.15f; }),
            new Upgrade("BIG LUNGS", "+50% max stamina", Rarity.Common, () => { if (PC) PC.MultiplyMaxStamina(1.5f); }),
            new Upgrade("FIRST AID", "Heal to full and +25% max health", Rarity.Common, () => { if (PH) PH.MultiplyMaxHealth(1.25f); }),
            new Upgrade("BIG MAGS", "+40% magazine size", Rarity.Common, () => { if (ST) ST.magazineMul *= 1.4f; SH?.RefillAll(); }),
            new Upgrade("HEAVY ROUNDS", "+60% knockback and +10% damage", Rarity.Common, () => { if (SH) { SH.knockbackMultiplier *= 1.6f; SH.damageMultiplier *= 1.1f; } }),
            new Upgrade("LONG SHOT", "+30% range and bullet speed", Rarity.Common, () => { if (ST) ST.rangeMul *= 1.3f; }),
            new Upgrade("SPRINTER", "Sprint 20% faster", Rarity.Common, () => { if (PC) PC.sprintMultiplier *= 1.2f; }),
            new Upgrade("JUICY ORBS", "Health orbs heal twice as much", Rarity.Common, () => { if (ST) ST.orbHealMul *= 2f; }),
            new Upgrade("PATCH UP", "Heal 60% of your health right now", Rarity.Common, () => { if (PH) PH.Heal(PH.maxHealth * 0.6f); }),

            // ---------------- RARE (12)
            new Upgrade("REGENERATION", "Regenerate 3 health every second", Rarity.Rare, () => { if (ST) ST.regen += 3f; }),
            new Upgrade("VAMPIRE", "Every kill heals 4 health", Rarity.Rare, () => { if (ST) ST.vampire += 4f; }),
            new Upgrade("ARMOR PLATING", "Take 20% less damage", Rarity.Rare, () => { if (ST) ST.armor = Mathf.Min(0.8f, ST.armor + 0.2f); }),
            new Upgrade("LUCKY DROPS", "Zombies drop health 60% more often", Rarity.Rare, () => { if (ST) ST.dropMul *= 1.6f; }),
            new Upgrade("PIERCING ROUNDS", "Bullets go through 1 extra zombie", Rarity.Rare, () => { if (ST) ST.pierce += 1; }),
            new Upgrade("DEMOLITION", "Explosions +40% radius and damage", Rarity.Rare, () => { if (SH) SH.explosionMultiplier *= 1.4f; }),
            new Upgrade("CRITICAL HITS", "15% chance to hit for x2.5 damage", Rarity.Rare, () => { if (ST) ST.critChance += 0.15f; }),
            new Upgrade("ADRENALINE", "+30% speed for 2 seconds after every kill", Rarity.Rare, () => { if (ST) ST.adrenaline = true; }),
            new Upgrade("IRON WILL", "Stay safe 3x longer after getting hit", Rarity.Rare, () => { if (PH) PH.invulnerableAfterHit = 1.05f; }),
            new Upgrade("SCAVENGER", "25% chance a shot uses no ammo", Rarity.Rare, () => { if (ST) ST.scavenger += 0.25f; }),
            new Upgrade("SPIN DOCTOR", "Minigun spins up twice as fast", Rarity.Rare, () => { if (ST) ST.spinMul *= 0.5f; }),
            new Upgrade("SCATTER SHOT", "Shotgun fires 3 extra pellets", Rarity.Rare, () => { if (ST) ST.extraPellets += 3; }),

            // ---------------- EPIC (9)
            DoubleHealth(),
            new Upgrade("CHAIN REACTION", "Kills have a 20% chance to explode", Rarity.Epic, () => { if (ST) ST.explodeOnKill += 0.2f; }),
            new Upgrade("INFERNO ROUNDS", "Bullets have a 20% chance to set zombies on fire", Rarity.Epic, () => { if (ST) ST.burnChance += 0.2f; }),
            new Upgrade("FROST ROUNDS", "Bullets have a 25% chance to slow zombies", Rarity.Epic, () => { if (ST) ST.frostChance += 0.25f; }),
            new Upgrade("THORNS", "Zombies that hit you take 40 damage", Rarity.Epic, () => { if (ST) ST.thorns += 40f; }),
            new Upgrade("SECOND WIND", "Once per level: come back with 50% health", Rarity.Epic, () => { if (ST) ST.secondWind = true; }),
            new Upgrade("BERSERKER", "+60% damage while under 40% health", Rarity.Epic, () => { if (ST) ST.berserker = true; }),
            new Upgrade("TWIN SHOT", "Every gun fires one extra bullet", Rarity.Epic, () => { if (ST) ST.twinShot = true; }),
            new Upgrade("SHOCKWAVE", "Getting hit blasts nearby zombies away", Rarity.Epic, () => { if (ST) ST.shockwave = true; }),
        };

        // ---------------- LEGENDARY (5): new guns that replace an old one
        static List<Upgrade> Legendary() => new List<Upgrade>
        {
            Gun("FLAMETHROWER", "Replaces MINIGUN. Burns every zombie in front of you", WeaponDef.Special.Flame),
            Gun("LASER RIFLE", "Replaces SMG. Beam cuts through every zombie in a line", WeaponDef.Special.Laser),
            Gun("ROCKET LAUNCHER", "Replaces BOMB LAUNCHER. Homing rockets", WeaponDef.Special.Rocket),
            Gun("TESLA GUN", "Replaces SHOTGUN. Lightning jumps between 5 zombies", WeaponDef.Special.Tesla),
            Gun("FREEZE GUN", "Replaces PISTOL. Slows zombies and freezes them solid", WeaponDef.Special.Freeze),
        };

        static Upgrade Gun(string title, string desc, WeaponDef.Special s) =>
            new Upgrade(title, desc, Rarity.Legendary, () => { SH?.GiveLegendary(s); });

        public static int Count => Normal().Count + Legendary().Count;

        /// <summary>Find an upgrade by its title (endless re-applies your picks on every new map).</summary>
        public static Upgrade Find(string title)
        {
            foreach (var u in Normal()) if (u.title == title) return u;
            foreach (var u in Legendary()) if (u.title == title) return u;
            return null;
        }

        public static Upgrade[] FirstOffer() => new[] { DamageBoost(), StaminaRecharge(), DoubleHealth() };

        /// <summary>Three cards, none already taken this level.</summary>
        public static Upgrade[] MakeOffer(int level, ICollection<string> taken, bool legendary, bool magnet, bool endless = false)
        {
            var result = new List<Upgrade>();
            if (legendary)
            {
                var legs = Legendary().FindAll(u => !taken.Contains(u.title));
                if (legs.Count > 0) result.Add(legs[Random.Range(0, legs.Count)]);
            }
            var pool = Normal().FindAll(u => !taken.Contains(u.title));
            if (pool.Count < 3) pool = Normal();   // endless: ran out, everything can come again
            if (magnet)
            {
                var m = pool.Find(u => u.title == "HEALTH MAGNET");
                if (m != null) { result.Add(m); pool.Remove(m); }
            }
            float wc = 60f - 4f * level, wr = 30f + 2f * level, we = 10f + 2f * level;
            if (endless) { wc = 10f; wr = 30f; we = 60f; }   // endless is for fun: lots of epics
            while (result.Count < 3 && pool.Count > 0)
            {
                float roll = Random.value * (wc + wr + we);
                Rarity want = roll < wc ? Rarity.Common : roll < wc + wr ? Rarity.Rare : Rarity.Epic;
                var options = pool.FindAll(u => u.rarity == want);
                if (options.Count == 0) options = pool;
                var pick = options[Random.Range(0, options.Count)];
                result.Add(pick); pool.Remove(pick);
            }
            // shuffle so the legendary card isn't always first
            for (int i = result.Count - 1; i > 0; i--) { int j = Random.Range(0, i + 1); (result[i], result[j]) = (result[j], result[i]); }
            return result.ToArray();
        }
    }
}

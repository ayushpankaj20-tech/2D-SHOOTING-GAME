using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ZS
{
    [System.Serializable]
    public class WeaponDef
    {
        public enum Special { None, Flame, Laser, Rocket, Tesla, Freeze }

        public string name = "Pistol";
        public Sprite pose;
        public Sprite[] fireFrames;          // shown while firing (cycled per shot)
        public Sprite[] reloadFrames;        // looped while reloading
        public Vector2 muzzleLocal;          // barrel tip, in the body sprite's local units
        public float fireRate = 4f;          // shots per second
        public float damage = 10f;
        public int pellets = 1;
        public float spread = 3f;            // degrees, total cone
        public float bulletSpeed = 24f;
        public float range = 12f;
        public int magazine = 12;
        public float reloadTime = 1f;
        public float knockback = 1f;
        public float spinUp = 0f;            // seconds to spin up before firing (minigun)
        public float moveMultiplier = 1f;    // movement speed while holding this weapon
        public bool grenade = false;
        public float explosionRadius = 2f;
        public float shake = 0.05f;
        public float recoil = 0.05f;
        public float bulletScale = 1f;
        public float muzzleSize = 0.6f;
        public bool ejectShell = true;

        [Header("Legendary guns")]
        public Special special = Special.None;
        public bool legendary;
        public int replacesSlot = -1;        // 0 pistol, 1 SMG, 2 shotgun, 3 minigun, 4 bomb launcher
        public int chains = 0;               // tesla jumps
        public Color tint = Color.white;     // bullet / beam colour
        public bool mute;                    // no fire sound yet
        public float soundPitch = 1f, soundVolume = 1f;
    }

    /// <summary>
    /// Fires the current weapon. PC: hold left mouse, R reload, G / Q / mouse wheel / 1-5 switch.
    /// Gamepad: right trigger fire, X reload, shoulders switch. Touch/test: SetFireHeld(true).
    /// Legendary upgrades swap a slot for a new gun (flamethrower, laser, rockets, tesla, freeze).
    /// </summary>
    [RequireComponent(typeof(PlayerController))]
    public class PlayerShooter : MonoBehaviour
    {
        public WeaponDef[] weapons;
        public WeaponDef[] legendaryWeapons;

        public WeaponDef Current => weapons[pc.WeaponIndex];
        public int Ammo => ammo[pc.WeaponIndex];
        public int CurrentMag => MagSize(Current);
        public bool Reloading => reloading;
        public float Spin => spin;
        public int ShotsFired { get; private set; }

        [Header("Upgrade multipliers")]
        public float damageMultiplier = 1f;
        public float fireRateMultiplier = 1f;
        public float reloadMultiplier = 1f;      // < 1 = faster reloads
        public float explosionMultiplier = 1f;   // radius and damage of explosions
        public float knockbackMultiplier = 1f;

        [Header("Lights the area when firing (shows up at night)")]
        public UnityEngine.Rendering.Universal.Light2D muzzleLight;
        float muzzleLightT;

        PlayerController pc;
        int[] ammo;
        float cooldown, spin, reloadT, poseT;
        int fireFrame;
        bool reloading;
        bool externalFire;
        int lastWeapon = -1;

        static PlayerStats ST => PlayerStats.I;

        void Awake()
        {
            pc = GetComponent<PlayerController>();
            ammo = new int[weapons.Length];
            for (int i = 0; i < weapons.Length; i++) ammo[i] = weapons[i].magazine;
        }

        public int MagSize(WeaponDef w) => Mathf.Max(1, Mathf.RoundToInt(w.magazine * (ST != null ? ST.magazineMul : 1f)));
        public void RefillAll() { for (int i = 0; i < weapons.Length; i++) ammo[i] = MagSize(weapons[i]); reloading = false; }

        public void SetFireHeld(bool held) { externalFire = held; }
        public void Reload() { if (!reloading && Ammo < CurrentMag) StartReload(Current); }

        /// <summary>Legendary upgrade: replace the matching old gun and switch to the new one.</summary>
        public void GiveLegendary(WeaponDef.Special s)
        {
            if (legendaryWeapons == null) return;
            foreach (var w in legendaryWeapons)
            {
                if (w == null || w.special != s || w.replacesSlot < 0 || w.replacesSlot >= weapons.Length) continue;
                int slot = w.replacesSlot;
                weapons[slot] = w;
                ammo[slot] = MagSize(w);
                if (pc.weaponPoses != null && slot < pc.weaponPoses.Length) pc.weaponPoses[slot] = w.pose;
                if (pc.weaponNames != null && slot < pc.weaponNames.Length) pc.weaponNames[slot] = w.name;
                pc.SetWeapon(slot);
                OnWeaponChanged();
                return;
            }
        }

        void StartReload(WeaponDef w)
        {
            reloading = true; reloadT = w.reloadTime * reloadMultiplier;
            var L = SoundLibrary.I;
            if (L != null && L.reload != null && pc.WeaponIndex < L.reload.Length) SoundLibrary.Play(L.reload[pc.WeaponIndex], 0.8f, 0.03f);
        }

        void Update()
        {
            if (weapons == null || weapons.Length == 0) return;
            if (pc.WeaponIndex != lastWeapon) OnWeaponChanged();

            var w = Current;
            bool trigger = externalFire;
            var mouse = Mouse.current; var gp = Gamepad.current; var kb = Keyboard.current;
            if (mouse != null && mouse.leftButton.isPressed && Application.isFocused) trigger = true;
            if (gp != null && gp.rightTrigger.ReadValue() > 0.3f) trigger = true;
            if (WaveManager.BlockGameplayInput) trigger = false;   // menus open
            if (!WaveManager.BlockGameplayInput)
            {
                if ((kb != null && kb.rKey.wasPressedThisFrame) || (gp != null && gp.buttonWest.wasPressedThisFrame)) Reload();
                if (mouse != null)
                {
                    float wheel = mouse.scroll.ReadValue().y;
                    if (wheel > 0.1f) pc.SetWeapon((pc.WeaponIndex + weapons.Length - 1) % weapons.Length);
                    if (wheel < -0.1f) pc.SetWeapon((pc.WeaponIndex + 1) % weapons.Length);
                }
                if (kb != null && (kb.qKey.wasPressedThisFrame || kb.gKey.wasPressedThisFrame)) pc.SetWeapon((pc.WeaponIndex + 1) % weapons.Length);
                if (gp != null && gp.rightShoulder.wasPressedThisFrame) pc.SetWeapon((pc.WeaponIndex + 1) % weapons.Length);
                if (gp != null && gp.leftShoulder.wasPressedThisFrame) pc.SetWeapon((pc.WeaponIndex + weapons.Length - 1) % weapons.Length);
            }
            if (pc.WeaponIndex != lastWeapon) { OnWeaponChanged(); w = Current; }

            // spin up (minigun)
            if (w.spinUp > 0f) spin = Mathf.MoveTowards(spin, trigger && !reloading ? 1f : 0f, Time.deltaTime / (w.spinUp * (ST != null ? ST.spinMul : 1f)));
            else spin = 0f;

            cooldown -= Time.deltaTime;
            poseT -= Time.deltaTime;

            if (reloading)
            {
                reloadT -= Time.deltaTime;
                if (reloadT <= 0f) { reloading = false; ammo[pc.WeaponIndex] = MagSize(w); }
            }
            else if (trigger && cooldown <= 0f && (w.spinUp <= 0f || spin >= 1f))
            {
                if (ammo[pc.WeaponIndex] > 0) { Fire(w); cooldown = 1f / (w.fireRate * fireRateMultiplier); }
            }
            if (!reloading && ammo[pc.WeaponIndex] <= 0) StartReload(w);

            if (muzzleLight != null)
            {
                muzzleLightT -= Time.deltaTime;
                muzzleLight.intensity = muzzleLightT > 0f ? 1.8f : 0f;
            }

            UpdateMinigunSound(w, trigger);
            UpdateFlameSound(w, trigger);

            pc.speedMultiplier = w.moveMultiplier * (w.spinUp > 0f ? Mathf.Lerp(1f, 0.85f, spin) : 1f);
        }

        void LateUpdate()
        {
            if (weapons == null || weapons.Length == 0 || pc.bodyRenderer == null) return;
            var w = Current;
            Sprite s = w.pose;
            if (reloading && w.reloadFrames != null && w.reloadFrames.Length > 0)
            {
                float t = 1f - reloadT / Mathf.Max(0.01f, w.reloadTime * reloadMultiplier);
                s = w.reloadFrames[Mathf.Clamp((int)(t * w.reloadFrames.Length), 0, w.reloadFrames.Length - 1)];
            }
            else if (w.fireFrames != null && w.fireFrames.Length > 0)
            {
                if (w.spinUp > 0f && spin > 0.05f)   // minigun barrels keep rotating while spinning
                    s = w.fireFrames[(int)(Time.time * 30f * spin) % w.fireFrames.Length];
                else if (poseT > 0f)
                    s = w.fireFrames[fireFrame % w.fireFrames.Length];
            }
            pc.bodyRenderer.sprite = s;
        }

        // ---- minigun audio: spin-up once, loop while firing, wind-down on release
        AudioSource miniSrc; bool miniLooping, miniSpinPlayed;

        void UpdateMinigunSound(WeaponDef w, bool trigger)
        {
            var L = SoundLibrary.I; if (L == null) return;
            if (miniSrc == null) miniSrc = L.NewSource();
            bool isMini = w.spinUp > 0f;
            bool firing = isMini && trigger && !reloading && spin >= 1f && ammo[pc.WeaponIndex] > 0 && !WaveManager.BlockGameplayInput;
            bool spinning = isMini && trigger && !reloading && !WaveManager.BlockGameplayInput;

            if (spinning && !miniSpinPlayed && spin < 1f)
            {
                miniSpinPlayed = true;
                miniSrc.Stop(); miniSrc.loop = false; miniSrc.clip = L.minigunSpinUp; miniSrc.volume = 0.6f * SoundLibrary.SfxVolume; miniSrc.Play();
            }
            if (firing && !miniLooping)
            {
                miniLooping = true;
                miniSrc.Stop(); miniSrc.clip = L.minigunLoop; miniSrc.loop = true; miniSrc.volume = 0.6f * SoundLibrary.SfxVolume; miniSrc.Play();
            }
            if (!spinning)
            {
                if (miniLooping) SoundLibrary.Play(L.minigunEnd, 0.5f, 0f);
                if (miniLooping || (miniSpinPlayed && miniSrc.isPlaying)) miniSrc.Stop();
                miniLooping = false; miniSpinPlayed = false;
            }
        }

        AudioSource flameSrc;
        void UpdateFlameSound(WeaponDef w, bool trigger)
        {
            var L = SoundLibrary.I; if (L == null || L.flameLoop == null) return;
            if (flameSrc == null) { flameSrc = L.NewSource(); flameSrc.clip = L.flameLoop; flameSrc.loop = true; }
            bool on = w.special == WeaponDef.Special.Flame && trigger && !reloading && ammo[pc.WeaponIndex] > 0 && !WaveManager.BlockGameplayInput;
            flameSrc.volume = 0.55f * SoundLibrary.SfxVolume;
            if (on && !flameSrc.isPlaying) flameSrc.Play();
            else if (!on && flameSrc.isPlaying) flameSrc.Stop();
        }

        void OnDisable() { if (miniSrc != null) miniSrc.Stop(); if (flameSrc != null) flameSrc.Stop(); miniLooping = false; miniSpinPlayed = false; }

        void OnWeaponChanged()
        {
            lastWeapon = pc.WeaponIndex;
            reloading = false; spin = 0f; cooldown = 0.15f;
        }

        // ------------------------------------------------------------------ firing
        float RollDamage(float baseDmg, out bool crit)
        {
            crit = ST != null && ST.critChance > 0f && Random.value < ST.critChance;
            return baseDmg * (crit ? 2.5f : 1f);
        }

        void Fire(WeaponDef w)
        {
            bool free = ST != null && ST.scavenger > 0f && Random.value < ST.scavenger;
            if (!free) ammo[pc.WeaponIndex]--;
            ShotsFired++;
            fireFrame++; poseT = 0.06f;

            Vector2 aim = pc.AimDirection;
            Vector2 muzzle = pc.body.TransformPoint(w.muzzleLocal);
            var L = FxLibrary.I;
            float rangeMul = ST != null ? ST.rangeMul : 1f;
            float dmg = w.damage * damageMultiplier * (ST != null ? ST.DamageMul : 1f);
            float kb = w.knockback * knockbackMultiplier;
            Projectile.CaptureInside(transform.position, muzzle);   // shots fired from inside a car/rock aren't blocked by it

            switch (w.special)
            {
                case WeaponDef.Special.Flame:
                    for (int i = 0; i < 1; i++)
                    {
                        Vector2 d = Quaternion.Euler(0, 0, Random.Range(-w.spread / 2f, w.spread / 2f)) * aim;
                        Projectile.FireFlame(L != null ? L.glow : null, muzzle, d, w.bulletSpeed * Random.Range(0.85f, 1.15f), dmg, w.range * rangeMul, dmg * 2.2f);
                    }
                    break;

                case WeaponDef.Special.Laser:
                    FireLaser(w, muzzle, aim, dmg, kb, w.range * rangeMul);
                    break;

                case WeaponDef.Special.Rocket:
                    Projectile.FireRocket(L != null ? L.bullet : null, muzzle, aim, w.bulletSpeed, dmg * explosionMultiplier,
                                          w.explosionRadius * Mathf.Sqrt(explosionMultiplier), kb, w.range * rangeMul, w.bulletScale);
                    break;

                case WeaponDef.Special.Tesla:
                    FireTesla(w, muzzle, aim, dmg, w.range * rangeMul);
                    break;

                default:
                    if (w.grenade)
                    {
                        float dist = Mathf.Clamp(pc.AimDistance > 0.1f ? pc.AimDistance : w.range, 2f, w.range * rangeMul);
                        Projectile.FireGrenade(L != null ? L.grenade : null, muzzle, aim, w.bulletSpeed, dist, dmg * explosionMultiplier,
                                               w.explosionRadius * Mathf.Sqrt(explosionMultiplier), kb, w.bulletScale);
                    }
                    else FireBullets(w, muzzle, aim, dmg, kb, rangeMul, L);
                    break;
            }

            Fx.MuzzleFlash(muzzle, aim, w.muzzleSize);
            var S = SoundLibrary.I;
            int slot = w.replacesSlot >= 0 ? w.replacesSlot : pc.WeaponIndex;
            int si = (int)w.special;
            if (w.legendary && S != null && S.legendaryFire != null && si < S.legendaryFire.Length && S.legendaryFire[si] != null)
            {
                if (w.special != WeaponDef.Special.Flame) SoundLibrary.Play(S.legendaryFire[si], w.soundVolume, 0.05f);
            }
            else if (!w.mute && S != null && S.fire != null && slot < S.fire.Length && S.fire[slot] != null)
                SoundLibrary.Play(S.fire[slot], (S.fireVolume != null && slot < S.fireVolume.Length ? S.fireVolume[slot] : 0.7f) * w.soundVolume, 0.06f, w.soundPitch);
            if (muzzleLight != null) { muzzleLight.transform.position = muzzle; muzzleLightT = 0.05f; }
            if (w.ejectShell) Fx.Shell(pc.body.TransformPoint(w.muzzleLocal * 0.35f), aim);
            pc.Kick(w.recoil);
            CameraFollow.Shake(w.shake);
        }

        void FireBullets(WeaponDef w, Vector2 muzzle, Vector2 aim, float dmg, float kb, float rangeMul, FxLibrary L)
        {
            int pellets = w.pellets + (w.pellets > 1 && ST != null ? ST.extraPellets : 0);
            int total = pellets + (ST != null && ST.twinShot ? 1 : 0);
            float spread = w.spread + (pellets > w.pellets ? 6f : 0f);
            for (int i = 0; i < total; i++)
            {
                float off;
                if (i >= pellets) off = Random.Range(-spread / 2f, spread / 2f) + (Random.value < 0.5f ? -4f : 4f);   // twin shot
                else if (pellets > 1) off = Mathf.Lerp(-spread / 2f, spread / 2f, (i + Random.value) / pellets);
                else off = Random.Range(-spread / 2f, spread / 2f);
                Vector2 d = Quaternion.Euler(0, 0, off) * aim;
                float spd = w.bulletSpeed * rangeMul * (pellets > 1 ? Random.Range(0.85f, 1.1f) : 1f);
                Sprite bs = L == null ? null : (pellets > 1 ? L.pellet : L.bullet);
                float d0 = RollDamage(dmg, out bool crit);
                var p = Projectile.FireBullet(bs, muzzle, d, spd, d0, kb, w.range * rangeMul * (pellets > 1 ? Random.Range(0.8f, 1f) : 1f), w.bulletScale * (crit ? 1.35f : 1f));
                p.pierce = ST != null ? ST.pierce : 0;
                p.burn = ST != null && ST.burnChance > 0f && Random.value < ST.burnChance;
                bool freezeGun = w.special == WeaponDef.Special.Freeze;
                p.chill = freezeGun || (ST != null && ST.frostChance > 0f && Random.value < ST.frostChance);
                p.canFreeze = freezeGun;
                Color c = crit ? new Color(1f, 0.95f, 0.45f) : p.burn ? new Color(1f, 0.6f, 0.25f) : p.chill ? new Color(0.6f, 0.9f, 1f) : w.tint;
                p.SetTint(c);
            }
        }

        static readonly RaycastHit2D[] laserHits = new RaycastHit2D[40];

        void FireLaser(WeaponDef w, Vector2 muzzle, Vector2 aim, float dmg, float kb, float range)
        {
            int n = Physics2D.Raycast(muzzle, aim, ContactFilter2D.noFilter, laserHits, range);
            System.Array.Sort(laserHits, 0, n, Comparer<RaycastHit2D>.Create((a, b) => a.distance.CompareTo(b.distance)));
            float end = range;
            for (int i = 0; i < n; i++)
            {
                var h = laserHits[i]; var c = h.collider;
                if (c == null || c.isTrigger || c.GetComponentInParent<PlayerController>() != null) continue;
                var eh = c.GetComponentInParent<EnemyHealth>();
                if (eh != null) { if (!eh.IsDead) { eh.TakeDamage(RollDamage(dmg, out _), aim, kb, false, h.point); Fx.Sparks(h.point, -aim); } continue; }
                var ds = c.GetComponentInParent<Destructible>();
                if (ds != null) { ds.TakeDamage(dmg); continue; }
                if (c.GetComponentInParent<Obstacle>() != null) continue;   // the beam passes over cover
                end = h.distance; break;                                     // map wall
            }
            Vector2 to = muzzle + aim * end;
            Fx.Beam(muzzle, to, 0.22f, new Color(w.tint.r, w.tint.g, w.tint.b, 0.55f), 0.14f);
            Fx.Beam(muzzle, to, 0.08f, new Color(1f, 1f, 1f, 0.95f), 0.1f);
            var L = FxLibrary.I;
            if (L != null) Fx.Spawn(L.glow, to, 0, 0.6f, new Color(w.tint.r, w.tint.g, w.tint.b, 0.8f), 0.15f, 22, default, 0, 0, 1.5f, 0f, true);
        }

        void FireTesla(WeaponDef w, Vector2 muzzle, Vector2 aim, float dmg, float range)
        {
            // first target: nearest zombie in front (within ~40 degrees)
            EnemyHealth first = null; float best = float.MaxValue;
            foreach (var c in EnemyChase.All)
            {
                if (c == null) continue;
                Vector2 d = (Vector2)c.transform.position - muzzle;
                float m = d.magnitude;
                if (m > range || m < 0.01f || Vector2.Angle(aim, d) > 40f) continue;
                var eh = c.GetComponent<EnemyHealth>();
                if (eh == null || eh.IsDead) continue;
                if (m < best) { best = m; first = eh; }
            }
            if (first == null)
            {
                Fx.Lightning(muzzle, muzzle + (Vector2)(Quaternion.Euler(0, 0, Random.Range(-15f, 15f)) * aim) * range * 0.55f, w.tint);
                return;
            }
            var hit = new List<EnemyHealth>();
            Vector2 from = muzzle; var cur = first; float d0 = dmg;
            for (int k = 0; k <= w.chains && cur != null; k++)
            {
                Vector2 p = cur.transform.position;
                Fx.Lightning(from, p, w.tint);
                Vector2 dir = (p - from).sqrMagnitude > 0.001f ? (p - from).normalized : aim;
                cur.TakeDamage(RollDamage(d0, out _), dir, w.knockback * knockbackMultiplier, false, p);
                cur.GetComponent<EnemyChase>()?.Stun(0.3f);
                hit.Add(cur);
                from = p; d0 *= 0.85f;
                // next: nearest zombie not hit yet, close to this one
                EnemyHealth next = null; float nb = 3.6f;
                foreach (var c in EnemyChase.All)
                {
                    if (c == null) continue;
                    var eh = c.GetComponent<EnemyHealth>();
                    if (eh == null || eh.IsDead || hit.Contains(eh)) continue;
                    float m = Vector2.Distance(c.transform.position, from);
                    if (m < nb) { nb = m; next = eh; }
                }
                cur = next;
            }
        }
    }
}

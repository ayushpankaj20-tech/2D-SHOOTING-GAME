using System.Collections.Generic;
using UnityEngine;

namespace ZS
{
    /// <summary>Static helpers to spawn effects.</summary>
    public static class Fx
    {
        static readonly Queue<GameObject> decals = new Queue<GameObject>();
        const int MaxDecals = 160;

        public static FxSprite Spawn(Sprite s, Vector2 pos, float angle, float scale, Color color, float life,
                                     int order = 15, Vector2 velocity = default, float drag = 0f, float spin = 0f,
                                     float endScaleMul = 1f, float endAlpha = 0f, bool unlit = false)
        {
            if (s == null) return null;
            var go = new GameObject("fx");
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, 0, angle));
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = s; sr.sortingOrder = order; sr.color = color;
            if (unlit && FxLibrary.I != null && FxLibrary.I.unlit != null) sr.sharedMaterial = FxLibrary.I.unlit;
            var f = go.AddComponent<FxSprite>();
            f.sr = sr; f.life = life; f.velocity = velocity; f.drag = drag; f.spin = spin;
            f.startScale = Vector3.one * scale; f.endScale = Vector3.one * scale * endScaleMul;
            f.startColor = color; f.endColor = new Color(color.r, color.g, color.b, endAlpha);
            go.transform.localScale = f.startScale;
            return f;
        }

        public static void Decal(Sprite s, Vector2 pos, float scale, Color color, int order = -80)
        {
            if (s == null) return;
            var f = Spawn(s, pos, Random.Range(0f, 360f), scale, color, 1f, order);
            f.decal = true;
            decals.Enqueue(f.gameObject);
            while (decals.Count > MaxDecals)
            {
                var old = decals.Dequeue();
                if (old != null) Object.Destroy(old);
            }
        }

        public static void MuzzleFlash(Vector2 pos, Vector2 dir, float size)
        {
            var L = FxLibrary.I; if (L == null) return;
            float a = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            Spawn(L.muzzle, pos, a, size * Random.Range(0.85f, 1.15f), new Color(1, 1, 1, 1), 0.06f, 21, default, 0, 0, 1.2f, 0f, true);
            Spawn(L.glow, pos, 0, size * 1.6f, new Color(1f, 0.75f, 0.3f, 0.55f), 0.08f, 14, default, 0, 0, 1.3f, 0f, true);
        }

        public static void Shell(Vector2 pos, Vector2 aim)
        {
            var L = FxLibrary.I; if (L == null) return;
            Vector2 side = new Vector2(aim.y, -aim.x);          // eject to the right of the gun
            Vector2 v = side * Random.Range(2.5f, 4f) - aim * Random.Range(0.3f, 1f);
            var f = Spawn(L.shell, pos, Random.Range(0, 360f), 1.4f, Color.white, 2.5f, 5, v, 7f, Random.Range(-900f, 900f), 1f, 0f);
        }

        public static void Blood(Vector2 pos, Vector2 dir, Color c, float amount)
        {
            var L = FxLibrary.I; if (L == null) return;
            int n = Mathf.CeilToInt(3 * amount);
            for (int i = 0; i < n; i++)
            {
                Vector2 v = (dir + Random.insideUnitCircle * 0.8f).normalized * Random.Range(1.5f, 4f);
                Spawn(L.glow, pos, 0, Random.Range(0.12f, 0.25f) * amount, c, Random.Range(0.25f, 0.45f), 16, v, 6f, 0, 0.6f, 0f);
            }
        }

        public static void Sparks(Vector2 pos, Vector2 normal)
        {
            var L = FxLibrary.I; if (L == null) return;
            for (int i = 0; i < 4; i++)
            {
                Vector2 v = (normal + Random.insideUnitCircle).normalized * Random.Range(3f, 6f);
                Spawn(L.spark, pos, Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg, 1f, new Color(1f, 0.9f, 0.5f), 0.15f, 18, v, 8f, 0f, 1f, 0f, true);
            }
        }

        /// <summary>A straight glowing line (laser beam, lightning segment) that thins out and fades.</summary>
        public static void Beam(Vector2 a, Vector2 b, float width, Color color, float life)
        {
            var L = FxLibrary.I; if (L == null || L.white == null) return;
            Vector2 d = b - a; float len = d.magnitude;
            if (len < 0.01f) return;
            var f = Spawn(L.white, (a + b) * 0.5f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg, 1f, color, life, 22, default, 0, 0, 1f, 0f, true);
            f.startScale = new Vector3(len * 16f, width * 16f, 1f);    // white sprite = 1/16 unit
            f.endScale = new Vector3(len * 16f, 0f, 1f);
            f.transform.localScale = f.startScale;
        }

        /// <summary>Jagged electric bolt from a to b.</summary>
        public static void Lightning(Vector2 a, Vector2 b, Color color)
        {
            Vector2 d = b - a; float len = d.magnitude;
            if (len < 0.01f) return;
            Vector2 side = new Vector2(-d.y, d.x) / len;
            int segs = Mathf.Clamp(Mathf.CeilToInt(len / 0.45f), 2, 14);
            Vector2 prev = a;
            for (int i = 1; i <= segs; i++)
            {
                Vector2 p = Vector2.Lerp(a, b, i / (float)segs);
                if (i < segs) p += side * Random.Range(-0.28f, 0.28f);
                Beam(prev, p, 0.16f, new Color(color.r, color.g, color.b, 0.6f), 0.14f);
                Beam(prev, p, 0.05f, new Color(1f, 1f, 1f, 0.95f), 0.1f);
                prev = p;
            }
            var L = FxLibrary.I;
            if (L != null) Spawn(L.glow, b, 0, 0.7f, new Color(color.r, color.g, color.b, 0.8f), 0.15f, 22, default, 0, 0, 1.4f, 0f, true);
        }

        /// <summary>Damages every enemy in the radius (falls off with distance) and plays the explosion effect.</summary>
        public static void Explosion(Vector2 pos, float radius, float damage, float knockback, float playerDamage = 12f, AudioClip sound = null)
        {
            var hits = Physics2D.OverlapCircleAll(pos, radius);
            foreach (var h in hits)
            {
                var ds = h.GetComponentInParent<Destructible>();
                if (ds != null) { ds.TakeDamage(damage); continue; }   // chain reactions between barrels
                var eh = h.GetComponentInParent<EnemyHealth>();
                if (eh == null || eh.IsDead) continue;
                Vector2 d = (Vector2)eh.transform.position - pos;
                float fall = 1f - Mathf.Clamp01(d.magnitude / radius) * 0.6f;
                eh.TakeDamage(damage * fall, d.sqrMagnitude > 0.0001f ? d.normalized : Random.insideUnitCircle.normalized, knockback * fall, true);
            }

            var ph = PlayerHealth.Instance;
            if (playerDamage > 0f && ph != null && !ph.IsDead && Vector2.Distance(ph.transform.position, pos) < radius * 0.8f) ph.TakeDamage(playerDamage);
            if (SoundLibrary.I != null) SoundLibrary.PlayAt(sound != null ? sound : SoundLibrary.I.explosion, pos, 0.9f, 0.1f);

            var L = FxLibrary.I; if (L == null) return;
            Spawn(L.glow, pos, 0, radius * 1.2f, new Color(1f, 0.95f, 0.7f, 1f), 0.12f, 22, default, 0, 0, 1.6f, 0f, true);
            Spawn(L.glow, pos, 0, radius * 0.9f, new Color(1f, 0.55f, 0.15f, 0.9f), 0.35f, 21, default, 0, 0, 1.9f, 0f, true);
            for (int i = 0; i < 9; i++)
            {
                Vector2 v = Random.insideUnitCircle * radius * 1.6f;
                Spawn(L.smoke, pos + v * 0.15f, Random.Range(0, 360f), Random.Range(0.6f, 1.1f) * radius * 0.5f,
                      new Color(0.25f, 0.22f, 0.2f, 0.85f), Random.Range(0.8f, 1.4f), 20, v, 2.5f, Random.Range(-60f, 60f), 2f, 0f);
            }
            for (int i = 0; i < 14; i++)
            {
                Vector2 v = Random.insideUnitCircle.normalized * Random.Range(5f, 11f);
                Spawn(L.spark, pos, Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg, 1.6f, new Color(1f, 0.8f, 0.35f), Random.Range(0.2f, 0.4f), 23, v, 5f, 0f, 1f, 0f, true);
            }
            Decal(L.scorch, pos, radius * 0.9f, new Color(1, 1, 1, 0.85f), -85);
            CameraFollow.Shake(0.45f);
        }
    }
}

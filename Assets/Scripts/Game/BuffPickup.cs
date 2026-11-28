using UnityEngine;

namespace ZS
{
    /// <summary>
    /// Power-up dropped by zombies: DAMAGE (x2 damage), SPRINT (endless fast sprint) or GOD (can't be hurt), each for a few seconds.
    /// Glowing ring with a letter; blinks before it vanishes.
    /// </summary>
    public class BuffPickup : MonoBehaviour
    {
        public enum Kind { Damage, Sprint, God }

        public static Color ColorOf(Kind k) => k == Kind.Damage ? new Color(1f, 0.3f, 0.25f) : k == Kind.Sprint ? new Color(0.3f, 0.9f, 1f) : new Color(1f, 0.85f, 0.25f);
        public static string NameOf(Kind k) => k == Kind.Damage ? "DAMAGE x2" : k == Kind.Sprint ? "SUPER SPRINT" : "GOD MODE";
        public static float DurationOf(Kind k) => k == Kind.God ? 5f : 8f;

        public Kind kind;
        float t, life = 15f;
        SpriteRenderer ring, glow;

        public static void Spawn(Vector2 pos) => Spawn(pos, (Kind)Random.Range(0, 3));

        public static void Spawn(Vector2 pos, Kind k)
        {
            var L = FxLibrary.I; if (L == null) return;
            var go = new GameObject("Buff_" + k);
            go.transform.position = pos;
            var b = go.AddComponent<BuffPickup>(); b.kind = k;
            Color c = ColorOf(k);
            b.glow = Part(go.transform, L.glow, new Color(c.r, c.g, c.b, 0.75f), 12, 2.0f, L.unlit);
            b.ring = Part(go.transform, L.ring, c, 13, 0.85f, L.unlit);
            var tgo = new GameObject("Letter");
            tgo.transform.SetParent(go.transform, false);
            var tm = tgo.AddComponent<TextMesh>();
            tm.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            tgo.GetComponent<MeshRenderer>().sharedMaterial = tm.font.material;
            tgo.GetComponent<MeshRenderer>().sortingOrder = 14;
            tm.text = k == Kind.Damage ? "D" : k == Kind.Sprint ? "S" : "G";
            tm.fontSize = 64; tm.characterSize = 0.075f; tm.fontStyle = FontStyle.Bold;
            tm.anchor = TextAnchor.MiddleCenter; tm.color = Color.white;
        }

        static SpriteRenderer Part(Transform parent, Sprite s, Color c, int order, float scale, Material m)
        {
            var go = new GameObject("p"); go.transform.SetParent(parent, false); go.transform.localScale = Vector3.one * scale;
            var sr = go.AddComponent<SpriteRenderer>(); sr.sprite = s; sr.color = c; sr.sortingOrder = order;
            if (m != null) sr.sharedMaterial = m;
            return sr;
        }

        void Update()
        {
            t += Time.deltaTime;
            transform.localScale = Vector3.one * (1f + Mathf.Sin(t * 5f) * 0.1f);
            if (ring != null) ring.transform.Rotate(0, 0, 120f * Time.deltaTime);
            if (t > life - 3f) { bool on = Mathf.Repeat(t * 8f, 1f) > 0.35f; foreach (var r in GetComponentsInChildren<Renderer>()) r.enabled = on; }
            if (t > life) { Destroy(gameObject); return; }

            var ph = PlayerHealth.Instance;
            if (ph == null || ph.IsDead) return;
            Vector2 d = (Vector2)ph.transform.position - (Vector2)transform.position;
            float m = d.magnitude;
            var st = PlayerStats.I;
            if (st != null && st.magnet) transform.position += (Vector3)(d.normalized * Mathf.Max(7f, 16f - m) * Time.deltaTime);
            else if (m < 2.6f) transform.position += (Vector3)(d.normalized * Mathf.Lerp(9f, 2f, m / 2.6f) * Time.deltaTime);
            if (m < 0.55f)
            {
                st?.GiveBuff(kind);
                var L = FxLibrary.I;
                if (L != null) Fx.Spawn(L.ring, ph.transform.position, 0, 0.6f, ColorOf(kind), 0.4f, 22, default, 0, 0, 4f, 0f, true);
                if (SoundLibrary.I != null) SoundLibrary.Play(SoundLibrary.I.upgradePick, 0.7f, 0f, 1.25f);
                GameUI.Toast(NameOf(kind) + "!");
                Destroy(gameObject);
            }
        }
    }
}

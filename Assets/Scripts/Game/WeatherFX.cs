using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace ZS
{
    /// <summary>Rain (slanted streaks + splashes + lightning) or snow (drifting flakes) around the camera.</summary>
    public class WeatherFX : MonoBehaviour
    {
        public enum Kind { Rain, Snow }
        public Kind kind = Kind.Rain;
        public int count = 220;
        public Sprite dropSprite, splashSprite;
        public Material unlit;
        public Light2D globalLight;          // for lightning flashes (rain)
        public Vector2 lightningEvery = new Vector2(9f, 18f);

        Transform[] items; SpriteRenderer[] srs; Vector2[] vel; float[] endY, phase;
        Camera cam; float baseIntensity, nextFlash, flashT;

        void Start()
        {
            cam = Camera.main;
            items = new Transform[count]; srs = new SpriteRenderer[count]; vel = new Vector2[count]; endY = new float[count]; phase = new float[count];
            for (int i = 0; i < count; i++)
            {
                var go = new GameObject("w");
                go.transform.SetParent(transform, false);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = dropSprite; sr.sortingOrder = 60;
                if (unlit != null) sr.sharedMaterial = unlit;
                items[i] = go.transform; srs[i] = sr;
                Respawn(i, true);
            }
            if (globalLight != null) baseIntensity = globalLight.intensity;
            nextFlash = Random.Range(lightningEvery.x, lightningEvery.y);
        }

        Rect View()
        {
            float h = cam.orthographicSize, w = h * cam.aspect;
            Vector2 c = cam.transform.position;
            return new Rect(c.x - w - 1f, c.y - h - 1f, 2 * w + 2f, 2 * h + 2f);
        }

        void Respawn(int i, bool anywhere)
        {
            var v = View();
            float x = Random.Range(v.xMin, v.xMax);
            float y = anywhere ? Random.Range(v.yMin, v.yMax) : v.yMax + Random.Range(0f, 2f);
            items[i].position = new Vector3(x, y, 0);
            phase[i] = Random.value * 10f;
            if (kind == Kind.Rain)
            {
                vel[i] = new Vector2(-3.5f, -19f) * Random.Range(0.85f, 1.15f);
                endY[i] = y - Random.Range(2f, v.height);
                items[i].rotation = Quaternion.Euler(0, 0, Mathf.Atan2(vel[i].y, vel[i].x) * Mathf.Rad2Deg + 90f);
                items[i].localScale = new Vector3(1f, Random.Range(0.6f, 1.1f), 1f);
                srs[i].color = new Color(0.8f, 0.88f, 1f, Random.Range(0.35f, 0.7f));
            }
            else
            {
                vel[i] = new Vector2(Random.Range(-0.4f, 0.2f), -Random.Range(0.9f, 1.8f));
                endY[i] = float.MinValue;
                float s = Random.Range(0.06f, 0.16f);
                items[i].localScale = Vector3.one * s;
                srs[i].color = new Color(1f, 1f, 1f, Random.Range(0.55f, 0.95f));
            }
        }

        void Update()
        {
            if (cam == null) return;
            float dt = Time.deltaTime;
            var v = View();
            for (int i = 0; i < count; i++)
            {
                var p = items[i].position;
                Vector2 vv = vel[i];
                if (kind == Kind.Snow) vv.x += Mathf.Sin(Time.time * 1.3f + phase[i]) * 0.6f;
                p += (Vector3)(vv * dt);
                items[i].position = p;
                bool landed = kind == Kind.Rain && p.y < endY[i];
                if (landed && splashSprite != null && Random.value < 0.35f)
                    Fx.Spawn(splashSprite, p, 0, 0.18f, new Color(0.8f, 0.9f, 1f, 0.6f), 0.25f, 4, default, 0, 0, 2.2f, 0f, true);
                if (landed || p.y < v.yMin - 1f || p.x < v.xMin - 3f || p.x > v.xMax + 3f) Respawn(i, false);
            }

            // lightning
            if (kind == Kind.Rain && globalLight != null)
            {
                nextFlash -= dt;
                if (nextFlash <= 0f) { flashT = 0.35f; nextFlash = Random.Range(lightningEvery.x, lightningEvery.y); }
                if (flashT > 0f)
                {
                    flashT -= dt;
                    bool on = flashT > 0.25f || (flashT > 0.08f && flashT < 0.16f);
                    globalLight.intensity = on ? baseIntensity + 1.1f : baseIntensity;
                }
            }
        }
    }
}

using UnityEngine;

namespace ZS
{
    /// <summary>Rising smoke (burning wrecks).</summary>
    public class SmokeEmitter : MonoBehaviour
    {
        public float rate = 4f;
        public Color color = new Color(0.15f, 0.13f, 0.12f, 0.6f);
        float t;

        void Update()
        {
            var L = FxLibrary.I; if (L == null) return;
            t -= Time.deltaTime;
            if (t > 0f) return;
            t = 1f / rate;
            Vector2 v = new Vector2(Random.Range(0.3f, 0.9f), Random.Range(0.6f, 1.2f));
            Fx.Spawn(L.smoke, (Vector2)transform.position + Random.insideUnitCircle * 0.3f, Random.Range(0, 360f),
                     Random.Range(0.6f, 1f), color, Random.Range(2.5f, 3.5f), 32, v, 0.2f, Random.Range(-30f, 30f), 3f, 0f);
        }
    }
}

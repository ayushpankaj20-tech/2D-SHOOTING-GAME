using UnityEngine;

namespace ZS
{
    /// <summary>Big yellow bug: when it dies it bursts into small swarmer bugs.</summary>
    [RequireComponent(typeof(EnemyHealth))]
    public class Splitter : MonoBehaviour
    {
        public string babyName = "BugSwarmer";
        public int babies = 3;

        void Awake() { GetComponent<EnemyHealth>().Died += OnDied; }

        void OnDied(EnemyHealth eh)
        {
            var wm = WaveManager.I; if (wm == null) return;
            Vector2 pos = transform.position;
            for (int i = 0; i < babies; i++)
            {
                float a = i * Mathf.PI * 2f / babies + Random.value;
                wm.SpawnExtra(babyName, pos + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 0.45f);
            }
            var L = FxLibrary.I;
            if (L != null) Fx.Spawn(L.glow, pos, 0, 1.4f, new Color(0.9f, 0.85f, 0.2f, 0.7f), 0.3f, 21, default, 0, 0, 1.6f, 0f, true);
        }
    }
}

using UnityEngine;

namespace ZS
{
    /// <summary>
    /// Keeps enemies coming: spawns just off-screen (never inside props), and slowly raises how many can be alive.
    /// (Will be replaced by the wave system.)
    /// </summary>
    public class TestSpawner : MonoBehaviour
    {
        public GameObject[] enemyPrefabs;
        public int startAlive = 10;
        public int maxAlive = 30;
        public float rampEvery = 15f;       // seconds between +2 alive
        public float interval = 0.6f;
        public float minDistance = 10f;
        public float maxDistance = 13f;
        public Rect bounds = new Rect(-19, -19, 38, 38);
        public bool spawning = true;

        public int CurrentCap => Mathf.Min(maxAlive, startAlive + 2 * Mathf.FloorToInt(t / Mathf.Max(1f, rampEvery)));

        float timer, t;

        void Update()
        {
            t += Time.deltaTime;
            if (!spawning || enemyPrefabs == null || enemyPrefabs.Length == 0) return;
            var p = PlayerController.Instance;
            if (p == null) return;
            timer -= Time.deltaTime;
            if (timer > 0f || EnemyChase.All.Count >= CurrentCap) return;
            timer = interval;
            SpawnRandom(p.transform.position);
        }

        public GameObject SpawnRandom(Vector2 around)
        {
            var prefab = enemyPrefabs[Random.Range(0, enemyPrefabs.Length)];
            return Spawn(prefab, around);
        }

        public GameObject Spawn(GameObject prefab, Vector2 around)
        {
            Vector2 pos = around;
            for (int tries = 0; tries < 20; tries++)
            {
                pos = around + Random.insideUnitCircle.normalized * Random.Range(minDistance, maxDistance);
                pos.x = Mathf.Clamp(pos.x, bounds.xMin, bounds.xMax);
                pos.y = Mathf.Clamp(pos.y, bounds.yMin, bounds.yMax);
                if (Vector2.Distance(pos, around) < minDistance * 0.7f) continue;
                if (!Blocked(pos)) break;
            }
            return Instantiate(prefab, pos, Quaternion.identity);
        }

        static bool Blocked(Vector2 pos)
        {
            foreach (var c in Physics2D.OverlapCircleAll(pos, 0.7f))
                if (c.GetComponentInParent<Obstacle>() != null) return true;
            return false;
        }
    }
}

using System.Collections.Generic;
using UnityEngine;

namespace ZS
{
    [System.Serializable]
    public class SpawnGroup
    {
        public string enemy = "Zombie";      // prefab name
        public int count = 10;
        public float delay = 0f;             // seconds after the wave starts
        public float interval = 1f;          // seconds between spawns in this group
        public float hpMultiplier = 1f;      // > 1 makes "boss" versions
        public float scaleMultiplier = 1f;
        public int bossPhase = 0;            // endless: bosses come in groups; the next group waits until the last one is dead
    }

    [System.Serializable]
    public class WaveDef
    {
        public int maxAlive = 18;
        public SpawnGroup[] groups;
    }

    /// <summary>
    /// Runs one level: pick an upgrade (10 s, auto-picks) -> wave 1 -> pick -> wave 2 -> pick -> wave 3 -> LEVEL COMPLETE.
    /// Player death -> GAME OVER. The UI (GameUI) reads this state.
    /// </summary>
    public class WaveManager : MonoBehaviour
    {
        public enum State { Upgrade, Intro, Fighting, Cleared, Complete, GameOver }

        public static WaveManager I { get; private set; }
        /// <summary>True while a menu is open - gameplay ignores fire/weapon input.</summary>
        public static bool BlockGameplayInput => I != null && (I.state == State.Upgrade || I.state == State.Complete || I.state == State.GameOver || I.Paused);

        public int levelIndex = 0;
        [Header("Difficulty (set per level by the builder)")]
        public float levelHpMultiplier = 1f;
        public float enemySpeedMultiplier = 1f;
        public float enemyDamageMultiplier = 1f;
        public float healthDropMultiplier = 1f;
        public float orbHeal = 30f;
        public float pickTime = 10f;
        public float healBetweenWaves = 0.3f;   // fraction of max HP restored at each upgrade pick
        public GameObject[] enemyPrefabs;
        public TestSpawner spawner;              // used for picking safe spawn points
        public WaveDef[] waves;

        public State state { get; private set; }
        public bool Paused { get; private set; }
        public int WaveIndex { get; private set; } = -1;
        public const int EndlessWaves = 30;
        public int WaveCount => Endless ? EndlessWaves : (waves != null ? waves.Length : 0);
        public bool Endless => Progress.Endless;
        public bool NewBest { get; private set; }
        readonly List<WaveDef> endlessWaves = new List<WaveDef>();

        /// <summary>The wave definition (endless mode generates them as you go).</summary>
        public WaveDef GetWave(int i)
        {
            if (!Endless) return waves[i];
            while (endlessWaves.Count <= i) endlessWaves.Add(EndlessWave(endlessWaves.Count));
            return endlessWaves[i];
        }

        static readonly string[] BossCycle = { "BossButcher", "BossStalker", "BossQueen", "BossWarlord", "BossFrost" };

        /// <summary>Endless: more zombies and more types every wave, a boss every 5th wave.</summary>
        WaveDef EndlessWave(int n)
        {
            var g = new List<SpawnGroup>();
            void Add(string e, int count, float delay, float interval) { if (count > 0) g.Add(new SpawnGroup { enemy = e, count = count, delay = delay, interval = interval }); }
            Add("Zombie", 10 + 4 * n, 0f, Mathf.Max(0.35f, 1.1f - n * 0.04f));
            Add("Runner", 2 + n, 3f, 1.2f);
            Add("BugSwarmer", 4 + 2 * n, 6f, 0.35f);
            if (n >= 1) Add("Gunman", 1 + n / 2, 8f, 2.5f);
            if (n >= 2) { Add("BugSpitter", 1 + n / 3, 10f, 2f); Add("BugCharger", 1 + n / 3, 12f, 2f); }
            if (n >= 3) Add("Brute", 1 + n / 4, 14f, 4f);
            if (n >= 4) { Add("Bloater", 1 + n / 3, 9f, 2f); Add("Eater", 2 + n / 4, 0f, 0.3f); }
            if (n >= 5) Add("Headless", 2 + n / 3, 7f, 1.5f);
            if (n >= 6) Add("Splitter", 1 + n / 3, 11f, 2f);

            // keep it playable: under 100 zombies a wave, growing to 199 by wave 30
            int cap = n < 19 ? 99 : Mathf.Min(199, 99 + (n - 18) * 9);
            int total = 0; foreach (var x in g) total += x.count;
            if (total > cap)
            {
                float k = cap / (float)total;
                foreach (var x in g) x.count = Mathf.Max(1, Mathf.FloorToInt(x.count * k));
            }

            if ((n + 1) % 5 == 0)
            {
                // wave 5, 10: 1 boss - 15: 2 (one by one) - 20: 3 (2 then 1) - 25: 4 (2 + 2) - 30: all 5 (3 then 2)
                int w = n + 1;
                int bosses = w < 15 ? 1 : Mathf.Min(5, w / 5 - 1);
                int[] phases = bosses == 1 ? new[] { 1 } : bosses == 2 ? new[] { 1, 1 } : bosses == 3 ? new[] { 2, 1 } : bosses == 4 ? new[] { 2, 2 } : new[] { 3, 2 };
                int first = (w / 5 - 1) % BossCycle.Length;
                float hp = bosses == 1 ? 1f : 0.75f;
                int b = 0;
                for (int ph = 0; ph < phases.Length; ph++)
                    for (int j = 0; j < phases[ph]; j++, b++)
                        g.Add(new SpawnGroup { enemy = BossCycle[(first + b) % BossCycle.Length], count = 1, delay = 0.5f + j * 0.8f, interval = 1f, hpMultiplier = hp, bossPhase = ph + 1 });
            }
            return new WaveDef { maxAlive = Mathf.Min(14 + n, 32), groups = g.ToArray() };
        }

        static readonly Dictionary<string, string> Nice = new Dictionary<string, string>
        {
            { "Zombie", "ZOMBIES" }, { "Runner", "RUNNERS" }, { "BugSwarmer", "SWARM BUGS" }, { "Gunman", "GUNMEN" }, { "BugSpitter", "SPITTERS" },
            { "BugCharger", "CHARGERS" }, { "Brute", "BRUTES" }, { "Bloater", "BLOATERS" }, { "Eater", "EATERS" }, { "Headless", "HEADLESS" }, { "Splitter", "SPLITTERS" },
        };

        /// <summary>One line about the next wave for the upgrade screen.</summary>
        public string NextPreview()
        {
            int i = WaveIndex + 1;
            if (i >= WaveCount) return "";
            var w = GetWave(i);
            int total = 0; var bosses = new List<string>(); var types = new HashSet<string>();
            foreach (var g in w.groups)
            {
                var pf = FindPrefab(g.enemy); var b = pf != null ? pf.GetComponent<Boss>() : null;
                if (b != null) bosses.Add(b.displayName); else { total += g.count; types.Add(g.enemy); }
            }
            string s = (IsBossWave(i) ? "NEXT: BOSS FIGHT" : $"NEXT: WAVE {i + 1}") + $"   -   {total} ENEMIES";
            if (bosses.Count > 0) s += "   -   " + string.Join(" + ", bosses);
            if (i > 0)
            {
                var prev = new HashSet<string>(); foreach (var g in GetWave(i - 1).groups) prev.Add(g.enemy);
                var fresh = new List<string>(); foreach (var t in types) if (!prev.Contains(t) && Nice.ContainsKey(t)) fresh.Add(Nice[t]);
                if (fresh.Count > 0) s += "   -   NEW: " + string.Join(", ", fresh);
            }
            return s;
        }

        /// <summary>Endless difficulty ramp per wave.</summary>
        float EndlessHp => Endless ? 1f + 0.12f * Mathf.Max(0, WaveIndex) : 1f;
        float EndlessBossHp => Endless ? 1f + 0.05f * Mathf.Max(0, WaveIndex) : 1f;
        float EndlessSpeed => Endless ? Mathf.Min(1.35f, 1f + 0.02f * Mathf.Max(0, WaveIndex)) : 1f;
        public int Remaining => queue.Count + bossQueue.Count + EnemyChase.All.Count;
        public Upgrade[] Offer { get; private set; }
        public Upgrade LastPicked { get; private set; }
        public float PickTimeLeft { get; private set; }
        public float StateTime { get; private set; }
        public readonly List<string> taken = new List<string>();
        public float LevelTime { get; private set; }
        public int LevelKills => EnemyHealth.Kills - startKills;
        public LevelInfo Info => Progress.Levels[Mathf.Clamp(levelIndex, 0, Progress.Levels.Length - 1)];
        public bool IsLastLevel => levelIndex >= Progress.Levels.Length - 1;
        public bool IsBossWave(int i) => Endless ? (i + 1) % 5 == 0 : waves != null && i == waves.Length - 1;
        public bool BossNext => IsBossWave(WaveIndex + 1);
        public static float EnemyDamageMul => I != null ? I.enemyDamageMultiplier : 1f;

        /// <summary>Name of the boss that comes in wave i (or null).</summary>
        public string BossNameInWave(int i)
        {
            if (i < 0 || (!Endless && (waves == null || i >= waves.Length))) return null;
            foreach (var g in GetWave(i).groups)
            {
                var pf = FindPrefab(g.enemy);
                var b = pf != null ? pf.GetComponent<Boss>() : null;
                if (b != null) return b.displayName;
            }
            return null;
        }

        struct Pending { public GameObject prefab; public float time; public float hp, scale; public int phase; }
        readonly List<Pending> queue = new List<Pending>();
        readonly List<Pending> bossQueue = new List<Pending>();   // endless boss groups
        bool leaving;
        int bossGroupsSpawned; float bossWait = -1f;
        float waveT, deathT;
        int startKills;
        bool dying;

        void Awake() { I = this; }
        void OnDestroy() { if (I == this) { I = null; Time.timeScale = 1f; AudioListener.pause = false; } }

        void Start()
        {
            EnemyHealth.BuffDropChance = Endless ? 0.1f : 0.04f;
            startKills = EnemyHealth.Kills;
            if (spawner != null) spawner.spawning = false;
            if (PlayerHealth.Instance != null) PlayerHealth.Instance.Died += OnPlayerDied;
            if (Endless && ResumeEndless()) return;
            BeginUpgradePick();
        }

        /// <summary>Endless: rebuild the run on this map (upgrades, health, kills). Returns true when the wave starts straight away (CONTINUE).</summary>
        bool ResumeEndless()
        {
            // the same difficulty on every map (the map's own level tuning is ignored)
            levelHpMultiplier = 1f; enemySpeedMultiplier = 1f; enemyDamageMultiplier = 1.2f; healthDropMultiplier = 1.5f;
            var sl = SoundLibrary.I; if (sl != null) EndlessMusic.Ensure(sl.musicTracks);
            foreach (var t in EndlessRun.Picks) { Upgrades.Find(t)?.apply?.Invoke(); taken.Add(t); }
            var ph = PlayerHealth.Instance;
            if (ph != null) ph.SetHealth(ph.maxHealth * Mathf.Clamp(EndlessRun.HealthFrac, 0.05f, 1f));
            WaveIndex = EndlessRun.Wave - 1;
            startKills = EnemyHealth.Kills - EndlessRun.Kills;
            LevelTime = EndlessRun.Time;
            if (EndlessRun.SkipPick) { EndlessRun.SkipPick = false; Time.timeScale = 1f; StartNextWave(); return true; }
            return false;
        }

        // ------------------------------------------------------------------ flow
        void SetState(State s)
        {
            state = s; StateTime = 0f;
            var L = SoundLibrary.I;
            if (L != null)
            {
                if (s == State.Intro) SoundLibrary.Play(L.waveStart, 0.8f, 0f);
                if (s == State.Cleared) SoundLibrary.Play(L.waveClear, 0.9f, 0f);
            }
        }

        void BeginUpgradePick()
        {
            int pick = WaveIndex + 1;               // 0 = before wave 1, 1 = before wave 2, 2 = before the boss fight
            if (Endless) Offer = Upgrades.MakeOffer(levelIndex, taken, legendary: Random.value < 0.7f || IsBossWave(pick), magnet: false, endless: true);
            else if (levelIndex == 0 && pick == 0) Offer = Upgrades.FirstOffer();
            else Offer = Upgrades.MakeOffer(levelIndex, taken,
                                            legendary: IsBossWave(pick) || levelIndex >= 3,   // new guns before every boss fight; every pick in levels 4-5
                                            magnet: levelIndex == 0 && pick == 1);
            PickTimeLeft = pickTime;
            if (WaveIndex >= 0 && PlayerHealth.Instance != null) PlayerHealth.Instance.Heal(PlayerHealth.Instance.maxHealth * healBetweenWaves);
            SetState(State.Upgrade);
            Time.timeScale = 0f;
        }

        /// <summary>Pick card 0, 1 or 2 (mouse, touch, keys 1-3, or the timer).</summary>
        public void Choose(int i)
        {
            if (state != State.Upgrade || Offer == null || i < 0 || i >= Offer.Length) return;
            Offer[i].apply?.Invoke();
            if (Endless) EndlessRun.Picks.Add(Offer[i].title);
            if (SoundLibrary.I != null) SoundLibrary.Play(SoundLibrary.I.upgradePick, 0.9f, 0f);
            taken.Add(Offer[i].title);
            LastPicked = Offer[i];
            Offer = null;
            Time.timeScale = 1f;
            StartNextWave();
        }

        void StartNextWave()
        {
            WaveIndex++;
            if (Endless) EndlessRun.MarkWaveStart(WaveIndex, LevelKills, LevelTime);
            queue.Clear(); bossQueue.Clear(); bossGroupsSpawned = 0; bossWait = -1f;
            foreach (var g in GetWave(WaveIndex).groups)
            {
                var prefab = FindPrefab(g.enemy);
                if (prefab == null) { Debug.LogWarning("[ZS] Unknown enemy in wave: " + g.enemy); continue; }
                for (int k = 0; k < g.count; k++)
                {
                    var p = new Pending { prefab = prefab, time = g.delay + k * g.interval, hp = g.hpMultiplier, scale = g.scaleMultiplier, phase = g.bossPhase };
                    if (g.bossPhase > 0) bossQueue.Add(p); else queue.Add(p);
                }
            }
            queue.Sort((a, b) => a.time.CompareTo(b.time));
            bossQueue.Sort((a, b) => a.phase != b.phase ? a.phase.CompareTo(b.phase) : a.time.CompareTo(b.time));
            waveT = 0f;
            SetState(State.Intro);
        }

        GameObject FindPrefab(string n)
        {
            foreach (var p in enemyPrefabs) if (p != null && p.name == n) return p;
            return null;
        }

        void OnPlayerDied()
        {
            if (state == State.Complete || dying) return;
            dying = true; deathT = 0f;
            Time.timeScale = 0.35f;     // slow-motion death
        }

        public void TogglePause()
        {
            if (state == State.Upgrade || state == State.Complete || state == State.GameOver || dying) return;
            Paused = !Paused;
            Time.timeScale = Paused ? 0f : 1f;
            AudioListener.pause = Paused;
        }

        void Update()
        {
            StateTime += Time.unscaledDeltaTime;
            if (Paused) return;
            if (state == State.Intro || state == State.Fighting || state == State.Cleared) LevelTime += Time.deltaTime;

            if (dying && state != State.GameOver)
            {
                deathT += Time.unscaledDeltaTime;
                if (deathT > 1.6f)
                {
                    if (Endless) NewBest = Progress.SaveEndlessBest(WaveIndex + 1);
                    SetState(State.GameOver); Time.timeScale = 0f;
                }
                return;
            }

            switch (state)
            {
                case State.Upgrade:
                    PickTimeLeft -= Time.unscaledDeltaTime;
                    if (PickTimeLeft <= 0f) Choose(Random.Range(0, Offer.Length));   // time's up: random pick
                    break;

                case State.Intro:
                    if (StateTime > 2f) SetState(State.Fighting);
                    break;

                case State.Fighting:
                    waveT += Time.deltaTime;
                    int cap = GetWave(WaveIndex).maxAlive;
                    while (queue.Count > 0 && queue[0].time <= waveT && EnemyChase.All.Count < cap)
                    {
                        SpawnPending(queue[0]);
                        queue.RemoveAt(0);
                    }
                    // boss groups: the next group comes 2 s after every boss on the map is dead
                    if (bossQueue.Count > 0 && Boss.Current == null && waveT >= bossQueue[0].time)
                    {
                        if (bossGroupsSpawned > 0 && bossWait < 0f) bossWait = waveT + 2f;
                        if (bossGroupsSpawned == 0 || waveT >= bossWait)
                        {
                            int ph = bossQueue[0].phase;
                            for (int i = bossQueue.Count - 1; i >= 0; i--)
                                if (bossQueue[i].phase == ph) { SpawnPending(bossQueue[i]); bossQueue.RemoveAt(i); }
                            bossGroupsSpawned++; bossWait = -1f;
                        }
                    }
                    if (queue.Count == 0 && bossQueue.Count == 0 && EnemyChase.All.Count == 0) SetState(State.Cleared);
                    break;

                case State.Cleared:
                    if (StateTime > 2.3f)
                    {
                        if (WaveIndex >= WaveCount - 1)
                        {
                            SetState(State.Complete);
                            if (Endless) { NewBest = Progress.SaveEndlessBest(WaveCount); EndlessRun.Active = false; }
                            else Progress.MarkCompleted(levelIndex);
                        }
                        else if (Endless)
                        {
                            // next wave is on the next map
                            if (!leaving)
                            {
                                leaving = true;
                                var ph = PlayerHealth.Instance;
                                EndlessRun.Next(WaveIndex + 1, ph != null ? ph.Health / ph.maxHealth : 1f, LevelKills, LevelTime);
                            }
                        }
                        else BeginUpgradePick();
                    }
                    break;
            }
        }

        void SpawnPending(Pending p)
        {
            var player = PlayerController.Instance;
            Vector2 around = player != null ? (Vector2)player.transform.position : Vector2.zero;
            GameObject go = spawner != null ? spawner.Spawn(p.prefab, around) : Instantiate(p.prefab, around + Random.insideUnitCircle.normalized * 11f, Quaternion.identity);
            bool boss = go.GetComponent<Boss>() != null;
            ApplyDifficulty(go, boss ? p.hp * EndlessBossHp : EndlessHp);
            var eh = go.GetComponent<EnemyHealth>();
            if (!boss && eh != null && (p.hp != 1f || p.scale != 1f)) eh.MakeBoss(p.hp, p.scale);
        }

        /// <summary>Spawn an extra enemy right here (splitter babies, boss minions). Counts toward the wave.</summary>
        public GameObject SpawnExtra(string enemy, Vector2 pos)
        {
            var prefab = FindPrefab(enemy);
            if (prefab == null || EnemyChase.All.Count >= 45) return null;   // too many on screen: skip the extra
            var go = Instantiate(prefab, pos, Quaternion.identity);
            ApplyDifficulty(go, 1f);
            return go;
        }

        void ApplyDifficulty(GameObject go, float extraHp)
        {
            var eh = go.GetComponent<EnemyHealth>();
            var ch = go.GetComponent<EnemyChase>();
            if (eh != null)
            {
                if (Endless) eh.healthDropChance *= 2f;   // endless: lots of drops
                if (levelHpMultiplier * extraHp != 1f) eh.ScaleHealth(levelHpMultiplier * extraHp);
                eh.healthDropChance = Mathf.Clamp01(eh.healthDropChance * healthDropMultiplier);
                eh.healthDropAmount = eh.isBoss || go.GetComponent<Boss>() != null ? orbHeal * 3f : orbHeal;
            }
            if (ch != null)
            {
                ch.moveSpeed *= enemySpeedMultiplier * EndlessSpeed;
                ch.contactDamage *= enemyDamageMultiplier;
                ch.shotDamage *= enemyDamageMultiplier;
            }
        }

        // ------------------------------------------------------------------ buttons
        public void Restart() { if (Endless) EndlessRun.Continue(); else Progress.LoadLevel(levelIndex); }
        public void NextLevel() { if (Endless) { EndlessRun.StartNew(); return; } if (IsLastLevel) Progress.LoadMenu(); else Progress.LoadLevel(levelIndex + 1); }
        public void MainMenu() { Progress.LoadMenu(); }
    }
}

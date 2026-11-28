using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ZS
{
    /// <summary>
    /// The current ENDLESS run. Kept in memory only, so it is lost when the game closes.
    /// The map changes after every wave (scene load), so upgrades, health, kills and time are carried here.
    /// Boss waves are always on DAY, DESERT or SNOW. After dying you can CONTINUE from that wave with the upgrades you had.
    /// </summary>
    public static class EndlessRun
    {
        public static bool Active;
        public static int Wave;                       // index of the next wave to play (0 = wave 1)
        public static readonly List<string> Picks = new List<string>();
        public static float HealthFrac = 1f;
        public static int Kills;
        public static float Time;
        public static bool SkipPick;                  // CONTINUE: go straight into the wave

        // snapshot taken when a wave starts, used by CONTINUE
        static readonly List<string> picksAtStart = new List<string>();
        static int waveAtStart, killsAtStart; static float timeAtStart;

        static readonly int[] BossMaps = { 0, 3, 4 };   // JANUARY (day), SEPTEMBER (desert), DECEMBER (snow)

        public static bool IsBossWave(int wave) => (wave + 1) % 5 == 0;
        public static int MapFor(int wave) => IsBossWave(wave) ? BossMaps[((wave + 1) / 5 - 1) % BossMaps.Length] : wave % 5;
        static bool hasSnapshot;
        public static bool CanContinue => Active && hasSnapshot;
        public static int ContinueWave => waveAtStart + 1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Reset(); Active = false; }

        public static void Reset()
        {
            Wave = 0; Picks.Clear(); HealthFrac = 1f; Kills = 0; Time = 0f; SkipPick = false;
            picksAtStart.Clear(); waveAtStart = 0; killsAtStart = 0; timeAtStart = 0f; hasSnapshot = false;
        }

        public static void StartNew() { Reset(); Active = true; LoadCurrent(); }

        public static void LoadCurrent()
        {
            Progress.SetEndless(true);
            UnityEngine.Time.timeScale = 1f;
            SceneManager.LoadScene(Progress.Levels[MapFor(Wave)].scene);
        }

        public static void MarkWaveStart(int wave, int kills, float time)
        {
            picksAtStart.Clear(); picksAtStart.AddRange(Picks);
            waveAtStart = wave; killsAtStart = kills; timeAtStart = time; hasSnapshot = true;
        }

        /// <summary>Died: play the same wave again with the upgrades you had when it started, full health.</summary>
        public static void Continue()
        {
            Picks.Clear(); Picks.AddRange(picksAtStart);
            Wave = waveAtStart; Kills = killsAtStart; Time = timeAtStart;
            HealthFrac = 1f; SkipPick = true;
            LoadCurrent();
        }

        /// <summary>Wave cleared: go to the next map.</summary>
        public static void Next(int nextWave, float healthFrac, int kills, float time)
        {
            Wave = nextWave; HealthFrac = healthFrac; Kills = kills; Time = time;
            LoadCurrent();
        }
    }
}

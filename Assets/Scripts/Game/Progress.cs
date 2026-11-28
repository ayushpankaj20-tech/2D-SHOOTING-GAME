using UnityEngine;
using UnityEngine.SceneManagement;

namespace ZS
{
    public struct LevelInfo
    {
        public string scene, month, theme;
        public Color color, color2;
    }

    /// <summary>The 5 levels, which ones are unlocked/completed (saved with PlayerPrefs), and scene loading.</summary>
    public static class Progress
    {
        public const string GameName = "COMBAT SHOOTING";
        public const string Tagline = "CAN YOU ESCAPE ALL SEASONS WAVES?";
        public const string MenuScene = "MainMenu";

        public static readonly LevelInfo[] Levels =
        {
            new LevelInfo { scene = "Level1", month = "JANUARY",   theme = "DAY",    color = new Color(1f, 0.85f, 0.25f), color2 = new Color(1f, 0.45f, 0.2f) },
            new LevelInfo { scene = "Level2", month = "MARCH",     theme = "NIGHT",  color = new Color(0.65f, 0.55f, 1f), color2 = new Color(0.3f, 0.85f, 1f) },
            new LevelInfo { scene = "Level3", month = "JULY",      theme = "RAIN",   color = new Color(0.3f, 0.8f, 1f),   color2 = new Color(0.3f, 1f, 0.7f) },
            new LevelInfo { scene = "Level4", month = "SEPTEMBER", theme = "DESERT", color = new Color(1f, 0.6f, 0.2f),   color2 = new Color(1f, 0.85f, 0.35f) },
            new LevelInfo { scene = "Level5", month = "DECEMBER",  theme = "SNOW",   color = new Color(0.75f, 0.95f, 1f), color2 = new Color(0.55f, 0.7f, 1f) },
        };

        const string UnlockedKey = "cs_unlocked";

        /// <summary>How many levels are playable (1..5).</summary>
        public static int Unlocked
        {
            get => Mathf.Clamp(PlayerPrefs.GetInt(UnlockedKey, 1), 1, Levels.Length);
            set { PlayerPrefs.SetInt(UnlockedKey, Mathf.Clamp(value, 1, Levels.Length)); PlayerPrefs.Save(); }
        }

        public static bool IsCompleted(int i) => PlayerPrefs.GetInt("cs_done_" + i, 0) == 1;
        public static bool AllCompleted { get { for (int i = 0; i < Levels.Length; i++) if (!IsCompleted(i)) return false; return true; } }

        public static void MarkCompleted(int i)
        {
            PlayerPrefs.SetInt("cs_done_" + i, 1);
            if (Unlocked < i + 2) Unlocked = i + 2;
            PlayerPrefs.Save();
        }

        public static void ResetAll()
        {
            for (int i = 0; i < Levels.Length; i++) PlayerPrefs.DeleteKey("cs_done_" + i);
            PlayerPrefs.DeleteKey(UnlockedKey);
            PlayerPrefs.Save();
        }

        /// <summary>The level PLAY should start: first not-completed unlocked level, else the last one.</summary>
        public static int NextToPlay()
        {
            for (int i = 0; i < Unlocked; i++) if (!IsCompleted(i)) return i;
            return Unlocked - 1;
        }

        public static void LoadLevel(int i) { Endless = false; EndlessMusic.StopAll(); Time.timeScale = 1f; SceneManager.LoadScene(Levels[Mathf.Clamp(i, 0, Levels.Length - 1)].scene); }
        public static void LoadMenu() { Endless = false; EndlessMusic.StopAll(); Time.timeScale = 1f; SceneManager.LoadScene(MenuScene); }

        // ---- ENDLESS MODE: any map, waves never stop, best wave is saved
        public static bool Endless { get; private set; }
        public static void SetEndless(bool on) { Endless = on; }
        public static int EndlessBest() => PlayerPrefs.GetInt("cs_endless_best", 0);
        public static bool SaveEndlessBest(int wave)
        {
            if (wave <= EndlessBest()) return false;
            PlayerPrefs.SetInt("cs_endless_best", wave); PlayerPrefs.Save();
            return true;
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Endless = false; }
    }
}

using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace ZS
{
    /// <summary>
    /// Main menu: COMBAT SHOOTING + curved subtitle, START (level select), CONTROLS (PC / Mobile / Auto),
    /// AUDIO (volumes), CREDITS, EXIT, and OPEN GITHUB at the bottom.
    /// </summary>
    public class MainMenuUI : MonoBehaviour
    {
        public const string GitHubUrl = "https://github.com/ayushpankaj20-tech";

        Canvas canvas;
        RectTransform main, levels, endless, controls, audioPanel, credits;
        TextMeshProUGUI title, progressText, modeStatus, sfxPct, musicPct, muteText;
        readonly Button[] modeButtons = new Button[3];
        Slider sfxSlider, musicSlider;
        float lastTestSound;

        void Start()
        {
            Time.timeScale = 1f; AudioListener.pause = false;
            canvas = UIKit.MakeCanvas("MenuCanvas", 10);
            var dim = UIKit.Image(canvas.transform, UISkin.I != null ? UISkin.I.vignette : null, new Color(0, 0, 0, 0.8f));
            UIKit.Fill(dim.rectTransform);
            BuildMain();
            BuildLevels();
            BuildEndless();
            BuildControls();
            BuildAudio();
            BuildCredits();
            Show(main);
        }

        // ------------------------------------------------------------------ main
        void BuildMain()
        {
            main = UIKit.Stretch(canvas.transform, "Main");
            title = Center(main, Progress.GameName, 140, UIKit.Yellow, UIKit.Pink, new Vector2(0, 345));
            title.characterSpacing = 10;
            var tag = Center(main, Progress.Tagline, 44, UIKit.Cyan, UIKit.Purple, new Vector2(0, 185));
            tag.characterSpacing = 6;
            tag.gameObject.AddComponent<CurvedText>().radius = 2100f;

            var c = new Vector2(0.5f, 0.5f);
            var size = new Vector2(480, 84);
            UIKit.Button(main, "START", c, new Vector2(0, 105), size, UIKit.Green, () => Show(levels), 48);
            UIKit.Button(main, "ENDLESS", c, new Vector2(0, 5), size, UIKit.Red, () => Show(endless), 46);
            UIKit.Button(main, "CONTROLS", c, new Vector2(0, -95), size, UIKit.Cyan, () => Show(controls), 44);
            UIKit.Button(main, "AUDIO", c, new Vector2(0, -195), size, UIKit.Yellow, () => Show(audioPanel), 44);
            UIKit.Button(main, "CREDITS", c, new Vector2(0, -295), size, UIKit.Purple, () => Show(credits), 44);
            var exit = UIKit.Button(main, "EXIT", c, new Vector2(0, -395), size, UIKit.Pink, Quit, 44);
            if (Application.platform == RuntimePlatform.WebGLPlayer) exit.gameObject.SetActive(false);   // browsers can't quit

            UIKit.Button(main, "OPEN GITHUB", new Vector2(0.5f, 0f), new Vector2(0, 62), new Vector2(400, 70), new Color(0.85f, 0.88f, 0.95f), () => Application.OpenURL(GitHubUrl), 30);

            progressText = UIKit.Text(main, "", 28, Color.white, UIKit.Yellow, TextAlignmentOptions.BottomLeft);
            var prt = progressText.rectTransform; prt.anchorMin = prt.anchorMax = prt.pivot = Vector2.zero;
            prt.anchoredPosition = new Vector2(30, 24); prt.sizeDelta = new Vector2(700, 40);
            var by = UIKit.Text(main, "BY AYUSH PANKAJ", 26, new Color(1, 1, 1, 0.8f), UIKit.Cyan, TextAlignmentOptions.BottomRight);
            var brt = by.rectTransform; brt.anchorMin = brt.anchorMax = brt.pivot = new Vector2(1, 0);
            brt.anchoredPosition = new Vector2(-30, 24); brt.sizeDelta = new Vector2(600, 40);
        }

        // ------------------------------------------------------------------ START: level select
        void BuildLevels()
        {
            levels = UIKit.Stretch(canvas.transform, "Levels");
            Center(levels, "SELECT LEVEL", 110, UIKit.Orange, UIKit.Yellow, new Vector2(0, 360));
            int n = Progress.Levels.Length;
            for (int i = 0; i < n; i++)
            {
                int idx = i;
                var info = Progress.Levels[i];
                bool unlocked = i < Progress.Unlocked;
                bool done = Progress.IsCompleted(i);
                var rt = UIKit.Rect(levels, "Level" + (i + 1), new Vector2(0.5f, 0.5f), new Vector2((i - (n - 1) / 2f) * 340, 20), new Vector2(310, 420));
                var bg = rt.gameObject.AddComponent<Image>();
                bg.sprite = UISkin.I != null ? UISkin.I.panel : null; bg.type = Image.Type.Sliced;
                bg.color = unlocked ? new Color(info.color.r * 0.22f, info.color.g * 0.22f, info.color.b * 0.22f, 0.95f) : new Color(0.08f, 0.08f, 0.1f, 0.9f);
                var border = UIKit.Image(rt, UISkin.I != null ? UISkin.I.panelBorder : null, unlocked ? info.color : new Color(0.4f, 0.4f, 0.45f), true);
                UIKit.Fill(border.rectTransform);
                var b = rt.gameObject.AddComponent<Button>(); b.interactable = unlocked;
                b.onClick.AddListener(() => Progress.LoadLevel(idx));
                var nav = b.navigation; nav.mode = Navigation.Mode.None; b.navigation = nav;

                Top(rt, $"LEVEL {i + 1}", 34, Color.white, new Color(1, 1, 1, 0.7f), -30);
                Top(rt, info.month, info.month.Length > 7 ? 44 : 54, unlocked ? Color.Lerp(info.color, Color.white, 0.3f) : Color.gray, unlocked ? info.color2 : Color.gray, -100);
                Top(rt, info.theme, 40, unlocked ? info.color2 : Color.gray, unlocked ? Color.white : Color.gray, -190);
                Top(rt, "3 WAVES", 28, new Color(1, 1, 1, 0.75f), new Color(1, 1, 1, 0.5f), -255);
                string state = !unlocked ? "LOCKED" : done ? "COMPLETE" : "PLAY";
                Color sc = !unlocked ? new Color(0.6f, 0.6f, 0.65f) : done ? UIKit.Green : UIKit.Yellow;
                Top(rt, state, 38, sc, Color.Lerp(sc, Color.white, 0.4f), -340);
            }
            Back(levels);
        }

        // ------------------------------------------------------------------ ENDLESS: pick any map
        void BuildEndless()
        {
            endless = UIKit.Stretch(canvas.transform, "Endless");
            Center(endless, "ENDLESS MODE", 110, UIKit.Red, UIKit.Orange, new Vector2(0, 410));
            var p = UIKit.Panel(endless, new Vector2(0.5f, 0.5f), new Vector2(0, 60), new Vector2(1500, 560), new Color(0.03f, 0.03f, 0.08f, 0.88f));
            var border = UIKit.Image(p.rectTransform, UISkin.I != null ? UISkin.I.panelBorder : null, UIKit.Red, true); UIKit.Fill(border.rectTransform);
            string Y(string s) => $"<color=#FFD633>{s}</color>";
            string body =
                $"{Y("30 WAVES")}  -  the map changes after every wave (all 5 seasons)\n" +
                $"Every wave has more zombies, and new types join in:\n" +
                $"   wave 2 {Y("gunmen")}  -  3 {Y("bugs")}  -  4 {Y("brutes")}  -  5 {Y("bloaters & eaters")}  -  6 {Y("headless")}  -  7 {Y("splitters")}\n" +
                $"{Y("BOSS every 5 waves")} on DAY, DESERT or SNOW:\n" +
                $"   wave 5 & 10: 1 boss  -  15: 2  -  20: 3  -  25: 4  -  30: {Y("ALL FIVE")}  (they come in groups)\n" +
                $"{Y("Best upgrades")}: mostly EPIC, lots of LEGENDARY guns, extra health & power-up drops\n" +
                $"{Y("Died?")}  CONTINUE from that wave with all your upgrades\n" +
                $"<size=80%><color=#AAAAAA>(your run is lost when you close the game)</color></size>";
            var t = UIKit.Text(p.rectTransform, body, 31, Color.white, Color.white, TextAlignmentOptions.Left, 0.1f, true, 1f);
            t.lineSpacing = 34;
            var rt = t.rectTransform; rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = new Vector2(50, 30); rt.offsetMax = new Vector2(-40, -36);

            int best = Progress.EndlessBest();
            Center(endless, best >= 30 ? "BEST: ALL 30 WAVES!" : best > 0 ? $"BEST: WAVE {best} / 30" : "BEST: NO RECORD YET", 34, UIKit.Yellow, UIKit.Orange, new Vector2(0, -255));
            bool cont = EndlessRun.CanContinue;
            UIKit.Button(endless, "NEW RUN", new Vector2(0.5f, 0.5f), new Vector2(cont ? -240 : 0, -345), new Vector2(420, 96), UIKit.Red, EndlessRun.StartNew, 48);
            if (cont)
                UIKit.Button(endless, $"CONTINUE  WAVE {EndlessRun.ContinueWave}", new Vector2(0.5f, 0.5f), new Vector2(240, -345), new Vector2(440, 96), UIKit.Green, EndlessRun.Continue, 36);
            UIKit.Button(endless, "BACK", new Vector2(0.5f, 0.5f), new Vector2(0, -455), new Vector2(300, 80), UIKit.Cyan, () => Show(main), 40);
        }

        // ------------------------------------------------------------------ CONTROLS
        void BuildControls()
        {
            controls = UIKit.Stretch(canvas.transform, "Controls");
            Center(controls, "CONTROLS", 110, UIKit.Cyan, UIKit.Purple, new Vector2(0, 410));
            Center(controls, "PLAYING ON", 36, Color.white, UIKit.Cyan, new Vector2(0, 300));
            string[] names = { "AUTO", "PC", "MOBILE" };
            for (int i = 0; i < 3; i++)
            {
                var mode = (GameSettings.ControlMode)i;
                modeButtons[i] = UIKit.Button(controls, names[i], new Vector2(0.5f, 0.5f), new Vector2((i - 1) * 300, 225), new Vector2(270, 90), UIKit.Cyan,
                    () => { GameSettings.Controls = mode; RefreshControls(); }, 40);
            }
            modeStatus = Center(controls, "", 30, UIKit.Yellow, Color.white, new Vector2(0, 148));

            InfoBox(controls, new Vector2(-445, -125), "PC  -  KEYBOARD + MOUSE", UIKit.Yellow,
                Line("W A S D", "MOVE") + Line("MOUSE", "AIM") + Line("LEFT CLICK", "SHOOT (HOLD)") + Line("SHIFT", "SPRINT") +
                Line("R", "RELOAD") + Line("G / 1 - 5 / WHEEL", "SWITCH GUN") + Line("ESC / P", "PAUSE") + Line("F2", "SHOW / HIDE TOUCH"));
            InfoBox(controls, new Vector2(445, -125), "MOBILE  -  TOUCH", UIKit.Pink,
                Line("LEFT STICK", "MOVE") + Line("RIGHT STICK", "AIM + SHOOT") + Line("SPRINT", "HOLD TO RUN") +
                Line("RELOAD", "RELOAD") + Line("SWAP", "NEXT GUN") + Line("II", "PAUSE") + "\n<size=80%><color=#9FF>Gamepad works too.</color></size>");
            Back(controls);
        }

        static string Line(string key, string action) => $"<color=#FFD633>{key}</color>   {action}\n";

        void InfoBox(RectTransform parent, Vector2 pos, string header, Color c, string body)
        {
            var p = UIKit.Panel(parent, new Vector2(0.5f, 0.5f), pos, new Vector2(820, 440), new Color(0.03f, 0.03f, 0.08f, 0.85f));
            var border = UIKit.Image(p.rectTransform, UISkin.I != null ? UISkin.I.panelBorder : null, c, true); UIKit.Fill(border.rectTransform);
            var h = UIKit.Text(p.rectTransform, header, 38, c, Color.white);
            var hrt = h.rectTransform; hrt.anchorMin = hrt.anchorMax = new Vector2(0.5f, 1f); hrt.pivot = new Vector2(0.5f, 1f);
            hrt.anchoredPosition = new Vector2(0, -22); hrt.sizeDelta = new Vector2(780, 50);
            var t = UIKit.Text(p.rectTransform, body, 30, Color.white, Color.white, TextAlignmentOptions.TopLeft, 0.12f, true, 1f);
            t.lineSpacing = 6;
            var rt = t.rectTransform; rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(60, 20); rt.offsetMax = new Vector2(-30, -90);
        }

        void RefreshControls()
        {
            int cur = (int)GameSettings.Controls;
            for (int i = 0; i < 3; i++)
            {
                bool on = i == cur;
                var img = modeButtons[i].GetComponent<Image>();
                img.color = on ? new Color(0.1f, 0.55f, 0.65f, 0.98f) : new Color(0.08f, 0.2f, 0.25f, 0.85f);
                modeButtons[i].transform.localScale = Vector3.one * (on ? 1.08f : 1f);
            }
            modeStatus.text = GameSettings.TouchControls ? "TOUCH JOYSTICKS: SHOWN" : "TOUCH JOYSTICKS: HIDDEN  (KEYBOARD + MOUSE)";
        }

        // ------------------------------------------------------------------ AUDIO
        void BuildAudio()
        {
            audioPanel = UIKit.Stretch(canvas.transform, "Audio");
            Center(audioPanel, "AUDIO", 110, UIKit.Yellow, UIKit.Orange, new Vector2(0, 400));
            var back = UIKit.Panel(audioPanel, new Vector2(0.5f, 0.5f), new Vector2(0, 40), new Vector2(1400, 560), new Color(0.03f, 0.03f, 0.08f, 0.85f));
            var bb = UIKit.Image(back.rectTransform, UISkin.I != null ? UISkin.I.panelBorder : null, UIKit.Yellow, true); UIKit.Fill(bb.rectTransform);

            Label(audioPanel, "SOUND EFFECTS", new Vector2(-380, 190), UIKit.Yellow);
            sfxSlider = UIKit.Slider(audioPanel, new Vector2(0.5f, 0.5f), new Vector2(170, 190), new Vector2(620, 44), UIKit.Yellow, GameSettings.Sfx, v =>
            {
                GameSettings.Sfx = v; RefreshAudio();
                if (Time.unscaledTime - lastTestSound > 0.18f && SoundLibrary.I != null && SoundLibrary.I.fire != null && SoundLibrary.I.fire.Length > 0)
                { lastTestSound = Time.unscaledTime; SoundLibrary.Play(SoundLibrary.I.fire[0], 0.7f, 0.03f); }
            });
            sfxPct = Label(audioPanel, "", new Vector2(560, 190), Color.white);

            Label(audioPanel, "MUSIC", new Vector2(-380, 60), UIKit.Cyan);
            musicSlider = UIKit.Slider(audioPanel, new Vector2(0.5f, 0.5f), new Vector2(170, 60), new Vector2(620, 44), UIKit.Cyan, GameSettings.Music, v => { GameSettings.Music = v; RefreshAudio(); }, 2f);
            musicPct = Label(audioPanel, "", new Vector2(560, 60), Color.white);

            var mute = UIKit.Button(audioPanel, "SOUND: ON", new Vector2(0.5f, 0.5f), new Vector2(0, -150), new Vector2(460, 100), UIKit.Green,
                () => { GameSettings.Muted = !GameSettings.Muted; RefreshAudio(); }, 44);
            muteText = mute.GetComponentInChildren<TextMeshProUGUI>();
            Back(audioPanel);
        }

        TextMeshProUGUI Label(RectTransform p, string s, Vector2 pos, Color c)
        {
            var t = UIKit.Text(p, s, 38, c, Color.white, TextAlignmentOptions.Right);
            var rt = t.rectTransform; rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f); rt.pivot = new Vector2(1f, 0.5f);
            rt.anchoredPosition = pos + new Vector2(130, 0); rt.sizeDelta = new Vector2(420, 60);
            if (s == "") { t.alignment = TextAlignmentOptions.Left; rt.pivot = new Vector2(0f, 0.5f); rt.anchoredPosition = pos - new Vector2(30, 0); rt.sizeDelta = new Vector2(160, 60); }
            return t;
        }

        void RefreshAudio()
        {
            sfxPct.text = Mathf.RoundToInt(GameSettings.Sfx * 100) + "%";
            musicPct.text = Mathf.RoundToInt(GameSettings.Music * 100) + "%";
            muteText.text = GameSettings.Muted ? "SOUND: OFF" : "SOUND: ON";
        }

        // ------------------------------------------------------------------ CREDITS
        void BuildCredits()
        {
            credits = UIKit.Stretch(canvas.transform, "Credits");
            Center(credits, "CREDITS", 110, UIKit.Purple, UIKit.Pink, new Vector2(0, 420));
            var back = UIKit.Panel(credits, new Vector2(0.5f, 0.5f), new Vector2(0, -15), new Vector2(1780, 690), new Color(0.03f, 0.03f, 0.08f, 0.85f));
            var bb = UIKit.Image(back.rectTransform, UISkin.I != null ? UISkin.I.panelBorder : null, UIKit.Purple, true); UIKit.Fill(bb.rectTransform);
            string H(string s) => $"<size=120%><color=#55E6FF>{s}</color></size>\n";
            string body =
                H("GAME BY") + "<color=#FFD633>AYUSH PANKAJ</color>\n\n" +
                H("ART") +
                "Player, officer & brute zombie - tokka (Top Down Basic Set)\n" +
                "Zombie Sprite by Riley Gombart (OGA-BY 3.0)   -   Runner zombie (CC0)\n" +
                "Alien bugs - W_K_Studio (CC0)   -   Camp props & ground - CodeSpree (CC BY-SA 4.0)\n" +
                "Battle props & tiles - CraftPix.net   -   Trees with shadow - Prime_8 (CC0)\n" +
                "Trees & bushes - rAum, jackFlower, DrZoliparia, Neil2D (CC-BY 3.0)   -   Cars - Unlucky Studio (CC0)\n\n" +
                H("MUSIC") + "Music by Tanner Helland (CC BY 4.0)  -  tannerhelland.com/music\n" +
                "Dark Knight, Defiance, Retribution, Deeper, King of the Desert, Assault on Mist Castle\n\n" +
                H("SOUND") + "Original sound effects made for this game  -  UI sound by Kenney.nl (CC0)\n\n" +
                H("ENGINE") + "Made with Unity 6";
            var t = UIKit.Text(credits, body, 27, Color.white, Color.white, TextAlignmentOptions.Top, 0.1f, true, 1f);
            t.lineSpacing = 2;
            var rt = t.rectTransform; rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(0, -20); rt.sizeDelta = new Vector2(1760, 720);
            Back(credits);
        }

        // ------------------------------------------------------------------ helpers
        void Back(RectTransform panel) =>
            UIKit.Button(panel, "BACK", new Vector2(0.5f, 0.5f), new Vector2(0, -450), new Vector2(340, 90), UIKit.Cyan, () => Show(main), 44);

        void Show(RectTransform panel)
        {
            foreach (var p in new[] { main, levels, endless, controls, audioPanel, credits }) p.gameObject.SetActive(p == panel);
            if (panel == controls) RefreshControls();
            if (panel == audioPanel) RefreshAudio();
            int done = 0; for (int i = 0; i < Progress.Levels.Length; i++) if (Progress.IsCompleted(i)) done++;
            if (progressText != null) progressText.text = done == Progress.Levels.Length ? "ALL SEASONS ESCAPED!" : $"LEVELS COMPLETED  {done} / {Progress.Levels.Length}";
        }

        void Update()
        {
            if (title != null)
            {
                float s = 1f + Mathf.Sin(Time.unscaledTime * 1.6f) * 0.025f;
                title.rectTransform.localScale = new Vector3(s, s, 1);
            }
            var kb = Keyboard.current;
            if (kb == null) return;
            if (main.gameObject.activeSelf)
            {
                if (kb.enterKey.wasPressedThisFrame || kb.digit1Key.wasPressedThisFrame) Show(levels);
                else if (kb.digit2Key.wasPressedThisFrame) Show(endless);
                else if (kb.digit3Key.wasPressedThisFrame) Show(controls);
                else if (kb.digit4Key.wasPressedThisFrame) Show(audioPanel);
                else if (kb.digit5Key.wasPressedThisFrame) Show(credits);
                else if (kb.digit6Key.wasPressedThisFrame) Quit();
            }
            else if (kb.escapeKey.wasPressedThisFrame || kb.backspaceKey.wasPressedThisFrame) Show(main);
        }

        static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        static TextMeshProUGUI Center(Transform p, string s, float size, Color a, Color b, Vector2 pos)
        {
            var t = UIKit.Text(p, s, size, a, b);
            t.rectTransform.anchorMin = t.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            t.rectTransform.anchoredPosition = pos;
            t.rectTransform.sizeDelta = new Vector2(1800, size * 1.3f);
            return t;
        }

        static TextMeshProUGUI Top(RectTransform p, string s, float size, Color a, Color b, float y)
        {
            var t = UIKit.Text(p, s, size, a, b);
            var rt = t.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f); rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0, y); rt.sizeDelta = new Vector2(300, size * 1.3f);
            return t;
        }
    }
}

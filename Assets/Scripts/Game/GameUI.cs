using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace ZS
{
    /// <summary>
    /// All in-level UI, built from code: HUD, wave banners, upgrade cards with a 10 s timer,
    /// GAME OVER, LEVEL COMPLETE, pause menu, damage/heal flashes and the mobile controls.
    /// </summary>
    public class GameUI : MonoBehaviour
    {
        Canvas canvas;
        // HUD
        RectTransform hud;
        TextMeshProUGUI weaponText, ammoText, hpText, killsText, monthText, waveText, enemiesText, toastText;
        Image ammoBar, hpBar, staminaBar, vignette;
        // overlays
        RectTransform banner, upgrade, gameOver, complete, pause;
        TextMeshProUGUI bannerTitle, bannerSub, upHeader, upTimer, goInfo, goStats, cpMonth, cpStats, cpTitle;
        Image upTimerBar;
        Button cpNext, cpRetry, goRetry;
        TextMeshProUGUI upNext;
        readonly Card[] cards = new Card[3];
        Upgrade[] shownOffer;
        WaveManager.State lastState = (WaveManager.State)(-1);
        float toastT; string lastToast;
        TextMeshProUGUI touchBtnText, pauseTouchText, buffText, pSfxPct, pMusicPct;
        int lastRemaining = -1; float enemyPunch;

        class Card { public Button button; public Image border, stripe, glow; public TextMeshProUGUI title, desc, key, rarity; }

        static GameUI inst;
        RectTransform bossPanel; Image bossBar; TextMeshProUGUI bossName;

        /// <summary>Short message under the wave counter (SECOND WIND!, FROZEN!...).</summary>
        public static void Toast(string s) { if (inst != null) { inst.lastToast = s; inst.toastT = 2.5f; } }

        void Awake() { inst = this; }
        void OnDestroy() { if (inst == this) inst = null; }

        void Start()
        {
            canvas = UIKit.MakeCanvas("GameCanvas", 10);
            BuildHUD();
            MobileControls.Build(canvas.transform);
            BuildBanner();
            BuildUpgrade();
            BuildGameOver();
            BuildComplete();
            BuildPause();
            vignette = UIKit.Image(canvas.transform, UISkin.I != null ? UISkin.I.vignette : null, new Color(1, 0, 0, 0));
            UIKit.Fill(vignette.rectTransform);
            vignette.transform.SetSiblingIndex(0);
            foreach (var o in new[] { upgrade, gameOver, complete, pause, banner }) o.gameObject.SetActive(false);
        }

        // ------------------------------------------------------------------ build
        void BuildHUD()
        {
            hud = UIKit.Stretch(canvas.transform, "HUD");
            var p = UIKit.Panel(hud, new Vector2(0, 1), Vector2.zero, new Vector2(560, 270), new Color(0, 0, 0, 0));
            var prt = p.rectTransform; prt.pivot = new Vector2(0, 1); prt.anchoredPosition = new Vector2(26, -26);

            weaponText = Txt(prt, "PISTOL", 56, UIKit.Yellow, UIKit.Orange, new Vector2(26, -16), TextAlignmentOptions.TopLeft);
            ammoText = Txt(prt, "12 / 12", 32, Color.white, UIKit.Cyan, new Vector2(28, -84), TextAlignmentOptions.TopLeft);
            if (!Application.isMobilePlatform)
                Txt(prt, "[G] SWITCH GUN", 24, UIKit.Yellow, Color.white, new Vector2(240, -90), TextAlignmentOptions.TopLeft);
            ammoBar = UIKit.Bar(prt, new Vector2(0, 1), new Vector2(26, -132), new Vector2(508, 16), UIKit.Yellow, new Vector2(0, 0.5f));
            hpBar = UIKit.Bar(prt, new Vector2(0, 1), new Vector2(26, -166), new Vector2(380, 26), UIKit.Red, new Vector2(0, 0.5f));
            hpText = Txt(prt, "100", 26, Color.white, UIKit.Pink, new Vector2(420, -150), TextAlignmentOptions.TopLeft);
            staminaBar = UIKit.Bar(prt, new Vector2(0, 1), new Vector2(26, -200), new Vector2(380, 14), UIKit.Cyan, new Vector2(0, 0.5f));
            Txt(prt, "SPRINT", 20, UIKit.Cyan, Color.white, new Vector2(420, -188), TextAlignmentOptions.TopLeft);
            killsText = Txt(prt, "KILLS 0", 30, UIKit.Green, UIKit.Yellow, new Vector2(28, -220), TextAlignmentOptions.TopLeft);
            buffText = Txt(prt, "", 28, Color.white, Color.white, new Vector2(28, -258), TextAlignmentOptions.TopLeft);

            monthText = Txt(hud, "JANUARY", 52, Color.white, Color.white, new Vector2(0, -22), TextAlignmentOptions.Top, new Vector2(0.5f, 1));
            waveText = Txt(hud, "", 34, Color.white, UIKit.Yellow, new Vector2(0, -86), TextAlignmentOptions.Top, new Vector2(0.5f, 1));
            enemiesText = Txt(hud, "", 66, new Color(1f, 0.3f, 0.25f), new Color(0.75f, 0f, 0.05f), new Vector2(0, -128), TextAlignmentOptions.Top, new Vector2(0.5f, 1), 0.22f);
            enemiesText.rectTransform.sizeDelta = new Vector2(900, 90);
            toastText = Txt(hud, "", 36, UIKit.Green, UIKit.Cyan, new Vector2(0, -215), TextAlignmentOptions.Top, new Vector2(0.5f, 1));

            bossPanel = UIKit.Rect(hud, "BossBar", new Vector2(0.5f, 1f), new Vector2(0, -20), new Vector2(600, 100), new Vector2(0.5f, 1f));
            bossName = Txt(bossPanel, "BOSS", 44, UIKit.Red, UIKit.Orange, new Vector2(0, 0), TextAlignmentOptions.Top, new Vector2(0.5f, 1f));
            bossBar = UIKit.Bar(bossPanel, new Vector2(0.5f, 0f), new Vector2(0, 16), new Vector2(560, 24), UIKit.Red);
            var pauseBtn = UIKit.Button(hud, "II", new Vector2(1, 1), new Vector2(-70, -70), new Vector2(100, 100), UIKit.Cyan, () => WaveManager.I?.TogglePause(), 44);
            // PC only: show / hide the touch joysticks
            if (!Application.isMobilePlatform)
            {
                var tb = UIKit.Button(hud, "TOUCH", new Vector2(1, 1), new Vector2(-215, -70), new Vector2(160, 100), UIKit.Purple, MobileControls.Toggle, 26);
                touchBtnText = tb.GetComponentInChildren<TextMeshProUGUI>();
            }
        }

        void BuildBanner()
        {
            banner = UIKit.Stretch(canvas.transform, "Banner");
            bannerTitle = Txt(banner, "WAVE 1", 150, UIKit.Yellow, UIKit.Pink, new Vector2(0, 160), TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f));
            bannerSub = Txt(banner, "", 50, Color.white, UIKit.Cyan, new Vector2(0, 50), TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f));
        }

        void BuildUpgrade()
        {
            upgrade = Overlay("Upgrade", new Color(0.02f, 0.01f, 0.06f, 0.78f));
            upHeader = Txt(upgrade, "", 44, UIKit.Yellow, UIKit.Orange, new Vector2(0, 420), TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f));
            Txt(upgrade, "CHOOSE AN UPGRADE", 84, UIKit.Pink, UIKit.Yellow, new Vector2(0, 330), TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f));
            upTimer = Txt(upgrade, "10", 60, Color.white, UIKit.Cyan, new Vector2(0, 240), TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f));
            upNext = Txt(upgrade, "", 30, Color.white, UIKit.Yellow, new Vector2(0, -400), TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f));
            upTimerBar = UIKit.Bar(upgrade, new Vector2(0.5f, 0.5f), new Vector2(0, 190), new Vector2(760, 18), UIKit.Green);
            for (int i = 0; i < 3; i++)
            {
                int idx = i;
                var rt = UIKit.Rect(upgrade, "Card" + i, new Vector2(0.5f, 0.5f), new Vector2((i - 1) * 500, -110), new Vector2(450, 470));
                var bg = rt.gameObject.AddComponent<Image>();
                bg.sprite = UISkin.I != null ? UISkin.I.panel : null; bg.type = Image.Type.Sliced; bg.color = new Color(0.06f, 0.05f, 0.12f, 0.95f);
                var c = new Card();
                c.button = rt.gameObject.AddComponent<Button>();
                c.button.onClick.AddListener(() => WaveManager.I?.Choose(idx));
                var nav = c.button.navigation; nav.mode = Navigation.Mode.None; c.button.navigation = nav;
                c.border = UIKit.Image(rt, UISkin.I != null ? UISkin.I.panelBorder : null, Color.white, true); UIKit.Fill(c.border.rectTransform);
                c.stripe = UIKit.Image(rt, UISkin.I != null ? UISkin.I.panel : null, Color.white, true);
                var srt = c.stripe.rectTransform; srt.anchorMin = new Vector2(0, 1); srt.anchorMax = new Vector2(1, 1); srt.pivot = new Vector2(0.5f, 1);
                srt.offsetMin = new Vector2(14, -34); srt.offsetMax = new Vector2(-14, -14);
                c.glow = UIKit.Image(rt, UISkin.I != null ? UISkin.I.panelBorder : null, new Color(0.74f, 0.36f, 1f, 0f), true); UIKit.Fill(c.glow.rectTransform);
                c.glow.rectTransform.offsetMin = new Vector2(-16, -16); c.glow.rectTransform.offsetMax = new Vector2(16, 16); c.glow.transform.SetAsFirstSibling();
                c.rarity = Txt(rt, "COMMON", 34, Color.white, Color.white, new Vector2(0, -46), TextAlignmentOptions.Top, new Vector2(0.5f, 1));
                c.key = Txt(rt, $"[{i + 1}]", 26, new Color(1, 1, 1, 0.75f), new Color(1, 1, 1, 0.5f), new Vector2(22, 22), TextAlignmentOptions.BottomLeft, new Vector2(0, 0));
                c.key.rectTransform.pivot = Vector2.zero; c.key.rectTransform.sizeDelta = new Vector2(80, 36);
                c.title = Txt(rt, "TITLE", 46, Color.white, Color.white, new Vector2(0, -100), TextAlignmentOptions.Top, new Vector2(0.5f, 1));
                c.title.textWrappingMode = TextWrappingModes.Normal; c.title.rectTransform.sizeDelta = new Vector2(400, 130);
                c.desc = Txt(rt, "desc", 32, Color.white, new Color(0.85f, 0.9f, 1f), new Vector2(0, -250), TextAlignmentOptions.Top, new Vector2(0.5f, 1), 0.1f);
                c.desc.textWrappingMode = TextWrappingModes.Normal; c.desc.rectTransform.sizeDelta = new Vector2(390, 140);
                Txt(rt, "TAP TO CHOOSE", 26, new Color(1, 1, 1, 0.6f), new Color(1, 1, 1, 0.4f), new Vector2(0, 30), TextAlignmentOptions.Bottom, new Vector2(0.5f, 0));
                cards[i] = c;
            }
        }

        void BuildGameOver()
        {
            gameOver = Overlay("GameOver", new Color(0.12f, 0.0f, 0.02f, 0.8f));
            Txt(gameOver, "GAME OVER", 170, UIKit.Red, UIKit.Orange, new Vector2(0, 260), TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f));
            goInfo = Txt(gameOver, "", 46, Color.white, UIKit.Pink, new Vector2(0, 120), TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f));
            goStats = Txt(gameOver, "", 38, UIKit.Yellow, UIKit.Orange, new Vector2(0, 40), TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f));
            goRetry = UIKit.Button(gameOver, "RETRY", new Vector2(0.5f, 0.5f), new Vector2(-230, -150), new Vector2(400, 110), UIKit.Yellow, () => WaveManager.I?.Restart(), 50);
            UIKit.Button(gameOver, "MAIN MENU", new Vector2(0.5f, 0.5f), new Vector2(230, -150), new Vector2(400, 110), UIKit.Cyan, () => WaveManager.I?.MainMenu(), 50);
        }

        void BuildComplete()
        {
            complete = Overlay("Complete", new Color(0.0f, 0.06f, 0.06f, 0.78f));
            cpTitle = Txt(complete, "LEVEL COMPLETE!", 140, UIKit.Green, UIKit.Cyan, new Vector2(0, 280), TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f));
            cpMonth = Txt(complete, "", 64, Color.white, Color.white, new Vector2(0, 160), TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f));
            cpStats = Txt(complete, "", 38, UIKit.Yellow, UIKit.Orange, new Vector2(0, 50), TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f));
            cpNext = UIKit.Button(complete, "NEXT LEVEL", new Vector2(0.5f, 0.5f), new Vector2(0, -110), new Vector2(520, 120), UIKit.Green, () => WaveManager.I?.NextLevel(), 56);
            cpRetry = UIKit.Button(complete, "RETRY", new Vector2(0.5f, 0.5f), new Vector2(-200, -260), new Vector2(360, 100), UIKit.Yellow, () => WaveManager.I?.Restart(), 44);
            UIKit.Button(complete, "MAIN MENU", new Vector2(0.5f, 0.5f), new Vector2(200, -260), new Vector2(360, 100), UIKit.Cyan, () => WaveManager.I?.MainMenu(), 44);
        }

        void BuildPause()
        {
            pause = Overlay("Pause", new Color(0.02f, 0.02f, 0.08f, 0.75f));
            Txt(pause, "PAUSED", 130, UIKit.Cyan, UIKit.Purple, new Vector2(0, 350), TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f));
            // volume sliders
            Txt(pause, "SOUND", 34, UIKit.Yellow, Color.white, new Vector2(-230, 235), TextAlignmentOptions.Right, new Vector2(0.5f, 0.5f));
            UIKit.Slider(pause, new Vector2(0.5f, 0.5f), new Vector2(80, 235), new Vector2(500, 36), UIKit.Yellow, GameSettings.Sfx, v => { GameSettings.Sfx = v; Set(pSfxPct, Mathf.RoundToInt(v * 100) + "%"); });
            pSfxPct = Txt(pause, Mathf.RoundToInt(GameSettings.Sfx * 100) + "%", 32, Color.white, Color.white, new Vector2(360, 235), TextAlignmentOptions.Left, new Vector2(0.5f, 0.5f));
            Txt(pause, "MUSIC", 34, UIKit.Cyan, Color.white, new Vector2(-230, 170), TextAlignmentOptions.Right, new Vector2(0.5f, 0.5f));
            UIKit.Slider(pause, new Vector2(0.5f, 0.5f), new Vector2(80, 170), new Vector2(500, 36), UIKit.Cyan, GameSettings.Music, v => { GameSettings.Music = v; Set(pMusicPct, Mathf.RoundToInt(v * 100) + "%"); }, 2f);
            pMusicPct = Txt(pause, Mathf.RoundToInt(GameSettings.Music * 100) + "%", 32, Color.white, Color.white, new Vector2(360, 170), TextAlignmentOptions.Left, new Vector2(0.5f, 0.5f));
            UIKit.Button(pause, "RESUME", new Vector2(0.5f, 0.5f), new Vector2(0, 40), new Vector2(460, 110), UIKit.Green, () => WaveManager.I?.TogglePause(), 52);
            UIKit.Button(pause, "RESTART", new Vector2(0.5f, 0.5f), new Vector2(0, -100), new Vector2(460, 110), UIKit.Yellow, () => WaveManager.I?.Restart(), 52);
            UIKit.Button(pause, "MAIN MENU", new Vector2(0.5f, 0.5f), new Vector2(0, -240), new Vector2(460, 110), UIKit.Cyan, () => WaveManager.I?.MainMenu(), 52);
            if (!Application.isMobilePlatform)
                pauseTouchText = UIKit.Button(pause, "TOUCH CONTROLS", new Vector2(0.5f, 0.5f), new Vector2(0, -380), new Vector2(560, 100), UIKit.Purple, MobileControls.Toggle, 40).GetComponentInChildren<TextMeshProUGUI>();
        }

        RectTransform Overlay(string name, Color dim)
        {
            var rt = UIKit.Stretch(canvas.transform, name);
            var img = rt.gameObject.AddComponent<Image>(); img.color = dim;   // also blocks clicks to the game
            return rt;   // hidden at the end of Start (TMP text must be created while active)
        }

        static TextMeshProUGUI Txt(Transform parent, string s, float size, Color top, Color bottom, Vector2 pos, TextAlignmentOptions align, Vector2? anchor = null, float outline = 0.18f)
        {
            var t = UIKit.Text(parent, s, size, top, bottom, align, outline);
            var rt = t.rectTransform;
            Vector2 a = anchor ?? new Vector2(0, 1);
            rt.anchorMin = rt.anchorMax = a;
            rt.pivot = new Vector2(align == TextAlignmentOptions.TopLeft || align == TextAlignmentOptions.Left ? 0f :
                                   align == TextAlignmentOptions.TopRight || align == TextAlignmentOptions.Right ? 1f : 0.5f,
                                   align == TextAlignmentOptions.Top || align == TextAlignmentOptions.TopLeft || align == TextAlignmentOptions.TopRight ? 1f :
                                   align == TextAlignmentOptions.Bottom ? 0f : 0.5f);
            rt.anchoredPosition = pos;
            return t;
        }

        static void Set(TextMeshProUGUI t, string s) { if (t != null && t.text != s) t.text = s; }

        // ------------------------------------------------------------------ update
        void Update()
        {
            var wm = WaveManager.I;
            var pc = PlayerController.Instance;
            var sh = pc != null ? pc.GetComponent<PlayerShooter>() : null;
            var ph = PlayerHealth.Instance;
            if (wm == null) return;

            HandleKeys(wm);
            UpdateHUD(wm, pc, sh, ph);

            var st = wm.state;
            bool paused = wm.Paused;
            if (st != lastState) OnStateChanged(wm, st);
            lastState = st;

            upgrade.gameObject.SetActive(st == WaveManager.State.Upgrade);
            gameOver.gameObject.SetActive(st == WaveManager.State.GameOver);
            complete.gameObject.SetActive(st == WaveManager.State.Complete);
            pause.gameObject.SetActive(paused);
            bool showBanner = st == WaveManager.State.Intro || st == WaveManager.State.Cleared;
            banner.gameObject.SetActive(showBanner && !paused);
            hud.gameObject.SetActive(st == WaveManager.State.Intro || st == WaveManager.State.Fighting || st == WaveManager.State.Cleared);

            if (st == WaveManager.State.Upgrade) UpdateUpgrade(wm);
            if (showBanner)
            {
                float t = wm.StateTime;
                float s = t < 0.25f ? Mathf.Lerp(1.6f, 1f, t / 0.25f) : 1f;
                banner.localScale = Vector3.one * s;
                float a = st == WaveManager.State.Intro ? Mathf.Clamp01((2f - t) / 0.4f) : Mathf.Clamp01((2.3f - t) / 0.4f);
                bannerTitle.alpha = a; bannerSub.alpha = a;
            }
            UpdateFlashes(ph);
            bool touchOn = GameSettings.TouchControls;
            if (touchBtnText != null) touchBtnText.text = touchOn ? "HIDE\nTOUCH" : "SHOW\nTOUCH";
            if (pauseTouchText != null) pauseTouchText.text = touchOn ? "TOUCH CONTROLS: ON" : "TOUCH CONTROLS: OFF";
        }

        void HandleKeys(WaveManager wm)
        {
            var kb = Keyboard.current; if (kb == null) return;
            if (kb.escapeKey.wasPressedThisFrame || kb.pKey.wasPressedThisFrame) wm.TogglePause();
            if (wm.state == WaveManager.State.Upgrade)
            {
                if (kb.digit1Key.wasPressedThisFrame || kb.numpad1Key.wasPressedThisFrame) wm.Choose(0);
                else if (kb.digit2Key.wasPressedThisFrame || kb.numpad2Key.wasPressedThisFrame) wm.Choose(1);
                else if (kb.digit3Key.wasPressedThisFrame || kb.numpad3Key.wasPressedThisFrame) wm.Choose(2);
            }
            if (wm.state == WaveManager.State.Complete && kb.enterKey.wasPressedThisFrame) wm.NextLevel();
            if (wm.state == WaveManager.State.GameOver && kb.enterKey.wasPressedThisFrame) wm.Restart();
        }

        void OnStateChanged(WaveManager wm, WaveManager.State st)
        {
            var info = wm.Info;
            switch (st)
            {
                case WaveManager.State.Intro:
                    string bossName = wm.BossNameInWave(wm.WaveIndex);
                    if (wm.IsBossWave(wm.WaveIndex))
                    {
                        Set(bannerTitle, "BOSS FIGHT"); bannerTitle.fontSize = 110;
                        UIKit.Gradient(bannerTitle, UIKit.Red, new Color(0.6f, 0f, 0.1f));
                        Set(bannerSub, bossName != null ? $"{bossName} IS HERE!" : "FINAL WAVE!");
                        UIKit.Gradient(bannerSub, Color.white, UIKit.Orange);
                    }
                    else
                    {
                        Set(bannerTitle, $"WAVE {wm.WaveIndex + 1}"); bannerTitle.fontSize = 150;
                        UIKit.Gradient(bannerTitle, UIKit.Yellow, UIKit.Pink);
                        Set(bannerSub, bossName != null ? $"BOSS: {bossName}" : wm.WaveIndex == 0 ? $"{info.month}  -  {info.theme}" : "GET READY!");
                        UIKit.Gradient(bannerSub, info.color, info.color2);
                    }
                    if (wm.LastPicked != null) { lastToast = "+ " + wm.LastPicked.title; toastT = 3f; }
                    break;
                case WaveManager.State.Cleared:
                    Set(bannerTitle, "WAVE CLEARED!"); bannerTitle.fontSize = 150;
                    UIKit.Gradient(bannerTitle, UIKit.Green, UIKit.Cyan);
                    Set(bannerSub, !wm.Endless && wm.WaveIndex == wm.WaveCount - 1 ? "LEVEL DONE!" : "NICE SHOOTING!");
                    UIKit.Gradient(bannerSub, Color.white, UIKit.Yellow);
                    break;
                case WaveManager.State.GameOver:
                    if (wm.Endless)
                        Set(goInfo, wm.NewBest ? $"NEW BEST!  You reached WAVE {wm.WaveIndex + 1}" : $"You reached WAVE {wm.WaveIndex + 1}  -  BEST {Progress.EndlessBest()}");
                    else
                        Set(goInfo, $"You fell in WAVE {wm.WaveIndex + 1}  -  {info.month}");
                    Set(goStats, $"KILLS {wm.LevelKills}      TIME {Clock(wm.LevelTime)}");
                    Set(goRetry.GetComponentInChildren<TextMeshProUGUI>(), wm.Endless ? $"CONTINUE  WAVE {wm.WaveIndex + 1}" : "RETRY");
                    goRetry.GetComponentInChildren<TextMeshProUGUI>().fontSize = wm.Endless ? 34 : 50;
                    break;
                case WaveManager.State.Complete:
                    bool last = wm.IsLastLevel || wm.Endless;
                    Set(cpTitle, wm.Endless ? "ENDLESS COMPLETE!" : last ? "ALL LEVELS COMPLETE!" : "LEVEL COMPLETE!");
                    cpTitle.fontSize = last ? 110 : 140;
                    Set(cpMonth, $"{info.month}  -  {info.theme}");
                    UIKit.Gradient(cpMonth, info.color, info.color2);
                    Set(cpStats, $"KILLS {wm.LevelKills}      TIME {Clock(wm.LevelTime)}");
                    Set(cpNext.GetComponentInChildren<TextMeshProUGUI>(), wm.Endless ? "PLAY AGAIN" : last ? "YOU WIN!  MENU" : "NEXT LEVEL");
                    cpRetry.gameObject.SetActive(!wm.Endless);
                    break;
            }
        }

        void UpdateHUD(WaveManager wm, PlayerController pc, PlayerShooter sh, PlayerHealth ph)
        {
            var info = wm.Info;
            Set(monthText, info.month);
            UIKit.Gradient(monthText, info.color, info.color2);
            Set(waveText, wm.WaveIndex < 0 ? "" : wm.IsBossWave(wm.WaveIndex) ? "<color=#FF5544>BOSS FIGHT</color>" : (wm.Endless ? $"ENDLESS  -  WAVE {wm.WaveIndex + 1} / {wm.WaveCount}" : $"WAVE {wm.WaveIndex + 1} / {wm.WaveCount}"));
            var boss = Boss.Current;
            bossPanel.gameObject.SetActive(boss != null);
            monthText.gameObject.SetActive(boss == null);   // boss bar replaces the month + wave name
            waveText.gameObject.SetActive(boss == null);
            if (boss != null)
            {
                Set(bossName, boss.displayName);
                UIKit.Gradient(bossName, Color.Lerp(boss.nameColor, Color.white, 0.35f), boss.nameColor);
                bossBar.fillAmount = boss.Health.Percent;
                bossBar.color = boss.nameColor;
            }
            bool fighting = wm.state == WaveManager.State.Fighting || wm.state == WaveManager.State.Intro;
            Set(enemiesText, fighting ? $"<size=55%>ENEMIES LEFT</size>  {wm.Remaining}" : "");
            if (wm.Remaining != lastRemaining) { if (lastRemaining >= 0 && wm.Remaining < lastRemaining) enemyPunch = 1f; lastRemaining = wm.Remaining; }
            enemyPunch = Mathf.MoveTowards(enemyPunch, 0f, Time.unscaledDeltaTime * 5f);
            enemiesText.rectTransform.localScale = Vector3.one * (1f + 0.18f * enemyPunch);
            Set(killsText, $"KILLS {wm.LevelKills}");
            Set(buffText, PlayerStats.I != null ? PlayerStats.I.BuffText() : "");
            if (sh != null)
            {
                string wname = sh.Current.name.ToUpper();
                if (sh.Current.spinUp > 0f && !sh.Reloading && sh.Spin > 0.01f) wname += $"<size=45%>  SPIN {Mathf.RoundToInt(sh.Spin * 100)}%</size>";
                Set(weaponText, wname);
                string ammo = sh.Reloading ? "RELOADING" : $"{sh.Ammo} / {sh.CurrentMag}";
                Set(ammoText, ammo);
                ammoBar.fillAmount = sh.Reloading ? 0f : (float)sh.Ammo / Mathf.Max(1, sh.CurrentMag);
            }
            if (ph != null)
            {
                hpBar.fillAmount = ph.Health / ph.maxHealth;
                Set(hpText, ph.godMode ? "GOD" : $"{Mathf.CeilToInt(ph.Health)}");
                hpBar.color = ph.Health / ph.maxHealth < 0.3f ? Color.Lerp(UIKit.Red, Color.white, Mathf.PingPong(Time.unscaledTime * 3f, 0.6f)) : UIKit.Red;
            }
            if (pc != null)
            {
                staminaBar.fillAmount = pc.Stamina / pc.maxStamina;
                staminaBar.color = pc.Exhausted ? new Color(0.5f, 0.5f, 0.55f) : (pc.Sprinting ? UIKit.Yellow : UIKit.Cyan);
            }
            toastT -= Time.unscaledDeltaTime;
            Set(toastText, toastT > 0f ? lastToast : "");
            toastText.alpha = Mathf.Clamp01(toastT);
        }

        void UpdateUpgrade(WaveManager wm)
        {
            var info = wm.Info;
            string head = wm.WaveIndex < 0 ? (wm.Endless ? $"ENDLESS  -  {info.month}" : $"LEVEL {wm.levelIndex + 1}  -  {info.month}") : $"WAVE {wm.WaveIndex + 1} CLEARED  -  HEALTH +30%";
            if (wm.BossNext) head += "   -   NEXT: BOSS FIGHT!";
            Set(upHeader, head);
            Set(upNext, wm.NextPreview());
            float left = Mathf.Max(0f, wm.PickTimeLeft);
            Set(upTimer, Mathf.CeilToInt(left).ToString());
            float f = left / Mathf.Max(0.01f, wm.pickTime);
            upTimerBar.fillAmount = f;
            upTimerBar.color = Color.Lerp(UIKit.Red, UIKit.Green, f);
            upTimer.fontSize = left < 3.5f ? 60 + 14 * Mathf.PingPong(Time.unscaledTime * 4f, 1f) : 60;

            if (wm.Offer != null && wm.Offer != shownOffer)
            {
                shownOffer = wm.Offer;
                for (int i = 0; i < 3; i++)
                {
                    var c = cards[i]; bool has = i < wm.Offer.Length;
                    c.button.gameObject.SetActive(has);
                    if (!has) continue;
                    var u = wm.Offer[i];
                    Set(c.title, u.title);
                    UIKit.Gradient(c.title, Color.Lerp(u.color, Color.white, 0.35f), u.color);
                    Set(c.desc, u.desc.Replace("\n", " "));
                    c.border.color = u.color; c.stripe.color = u.color;
                    Set(c.rarity, (u.rarity == Rarity.Legendary ? "* LEGENDARY *" : Upgrades.RarityName(u.rarity)));
                    UIKit.Gradient(c.rarity, Color.Lerp(u.color, Color.white, 0.3f), u.color);
                    c.glow.color = new Color(u.color.r, u.color.g, u.color.b, 0f);
                }
            }
            // gentle bob on the cards
            for (int i = 0; i < 3; i++)
            {
                var rt = (RectTransform)cards[i].button.transform;
                rt.anchoredPosition = new Vector2((i - 1) * 500, -110 + Mathf.Sin(Time.unscaledTime * 2.2f + i) * 6f);
                bool leg = wm.Offer != null && i < wm.Offer.Length && wm.Offer[i].rarity == Rarity.Legendary;
                var g = cards[i].glow; var gc = g.color;
                gc.a = leg ? 0.55f + 0.3f * Mathf.Sin(Time.unscaledTime * 4f) : 0f; g.color = gc;
                rt.localScale = Vector3.one * (leg ? 1.04f + 0.02f * Mathf.Sin(Time.unscaledTime * 4f) : 1f);
            }
        }

        void UpdateFlashes(PlayerHealth ph)
        {
            if (vignette == null || ph == null) return;
            float sinceHit = Time.unscaledTime - ph.LastHitTime;
            float sinceHeal = Time.unscaledTime - ph.LastHealTime;
            float hit = Mathf.Clamp01(1f - sinceHit / 0.45f) * 0.75f;
            float low = ph.Health / ph.maxHealth < 0.3f && !ph.IsDead ? 0.25f + 0.15f * Mathf.Sin(Time.unscaledTime * 5f) : 0f;
            float heal = Mathf.Clamp01(1f - sinceHeal / 0.6f) * 0.5f;
            if (heal > hit && heal > low) vignette.color = new Color(0.3f, 1f, 0.45f, heal);
            else vignette.color = new Color(1f, 0.05f, 0.05f, Mathf.Max(hit, low));
        }

        static string Clock(float s) => $"{(int)(s / 60)}:{(int)(s % 60):00}";
    }
}

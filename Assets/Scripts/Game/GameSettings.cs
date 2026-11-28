using UnityEngine;
using UnityEngine.InputSystem;

namespace ZS
{
    /// <summary>Player settings saved with PlayerPrefs: control mode (PC / Mobile / Auto) and volumes.</summary>
    public static class GameSettings
    {
        public enum ControlMode { Auto = 0, PC = 1, Mobile = 2 }

        const string KControls = "cs_controls", KSfx = "cs_sfx", KMusic = "cs_music2", KMute = "cs_mute";

        public static ControlMode Controls
        {
            get => (ControlMode)PlayerPrefs.GetInt(KControls, 0);
            set { PlayerPrefs.SetInt(KControls, (int)value); PlayerPrefs.Save(); }
        }

        /// <summary>True when the on-screen joysticks and buttons should be shown.</summary>
        public static bool TouchControls
        {
            get
            {
                switch (Controls)
                {
                    case ControlMode.PC: return false;
                    case ControlMode.Mobile: return true;
                    default: return Application.isMobilePlatform || (Touchscreen.current != null && Mouse.current == null);
                }
            }
        }

        public static string ControlsLabel => Controls == ControlMode.Auto ? (TouchControls ? "AUTO (MOBILE)" : "AUTO (PC)") : Controls.ToString().ToUpper();

        public static float Sfx
        {
            get => PlayerPrefs.GetFloat(KSfx, 0.8f);
            set { PlayerPrefs.SetFloat(KSfx, Mathf.Clamp01(value)); PlayerPrefs.Save(); }
        }

        public static float Music
        {
            get => PlayerPrefs.GetFloat(KMusic, 1f);                                              // 0..2 = 0%..200%
            set { PlayerPrefs.SetFloat(KMusic, Mathf.Clamp(value, 0f, 2f)); PlayerPrefs.Save(); }
        }

        public static bool Muted
        {
            get => PlayerPrefs.GetInt(KMute, 0) == 1;
            set { PlayerPrefs.SetInt(KMute, value ? 1 : 0); PlayerPrefs.Save(); }
        }

        /// <summary>Final volume multipliers used by the sound code.</summary>
        public static float SfxVolume => Muted ? 0f : Sfx;
        public static float MusicVolume => Muted ? 0f : Music;
    }
}

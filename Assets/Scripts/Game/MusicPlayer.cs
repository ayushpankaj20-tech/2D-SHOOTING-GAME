using UnityEngine;

namespace ZS
{
    /// <summary>Background music for a scene: loops, fades in, follows the MUSIC volume in AUDIO settings, quieter while paused.</summary>
    public class MusicPlayer : MonoBehaviour
    {
        public AudioClip clip;
        [Range(0, 1)] public float volume = 0.3f;
        public bool waitForFirstPick = true;   // levels: music starts once you've chosen your first upgrade

        AudioSource src; float fade;

        void Start()
        {
            if (Progress.Endless) { enabled = false; return; }   // endless has its own playlist (EndlessMusic)
            src = gameObject.AddComponent<AudioSource>();
            src.clip = clip; src.loop = true; src.playOnAwake = false; src.spatialBlend = 0f;
            src.ignoreListenerPause = true;   // keeps playing (softly) in the pause menu
            src.volume = 0f;
        }

        void Update()
        {
            if (src == null || clip == null) return;
            var wm = WaveManager.I;
            if (!src.isPlaying)
            {
                if (waitForFirstPick && wm != null && wm.WaveIndex < 0) return;
                src.Play();
            }
            fade = Mathf.MoveTowards(fade, 1f, Time.unscaledDeltaTime / 2f);
            float duck = wm != null && (wm.Paused || wm.state == WaveManager.State.GameOver) ? 0.4f : 1f;
            src.volume = volume * GameSettings.MusicVolume * fade * duck;
        }
    }
}

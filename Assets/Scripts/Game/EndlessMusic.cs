using UnityEngine;

namespace ZS
{
    /// <summary>
    /// ENDLESS music: survives the map changes and plays all 6 themes in a row (levels 1-5, then the menu theme),
    /// moving to the next one when a track ends. Removed when you leave endless.
    /// </summary>
    public class EndlessMusic : MonoBehaviour
    {
        static EndlessMusic inst;
        AudioClip[] tracks; int index; AudioSource src; float fade;
        const float Volume = 0.3f;

        public static void Ensure(AudioClip[] clips)
        {
            if (inst != null || clips == null || clips.Length == 0) return;
            var go = new GameObject("EndlessMusic");
            DontDestroyOnLoad(go);
            inst = go.AddComponent<EndlessMusic>();
            inst.tracks = clips;
            inst.src = go.AddComponent<AudioSource>();
            inst.src.loop = false; inst.src.spatialBlend = 0f; inst.src.ignoreListenerPause = true; inst.src.volume = 0f;
            inst.index = -1;
        }

        public static void StopAll() { if (inst != null) { Destroy(inst.gameObject); inst = null; } }

        void Update()
        {
            if (src == null) return;
            var wm = WaveManager.I;
            if (!src.isPlaying)
            {
                if (index < 0 && wm != null && wm.WaveIndex < 0) return;   // first track starts after the first upgrade pick
                index = (index + 1) % tracks.Length;
                src.clip = tracks[index];
                if (src.clip != null) src.Play();
                fade = 0f;
            }
            fade = Mathf.MoveTowards(fade, 1f, Time.unscaledDeltaTime / 2f);
            float duck = wm != null && (wm.Paused || wm.state == WaveManager.State.GameOver) ? 0.4f : 1f;
            src.volume = Volume * GameSettings.MusicVolume * fade * duck;
        }
    }
}

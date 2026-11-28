// Cuts the downloaded sound files into game-ready clips and puts a SoundLibrary in each scene.
// Sources: Assets/Audio/Source (copied from D:\UNITY N GERNE\SOUNDS). Output: Assets/Audio/SFX/*.wav
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace ZS.EditorTools
{
    public class AudioImportRules : AssetPostprocessor
    {
        void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith("Assets/Audio/")) return;
            var ai = (AudioImporter)assetImporter;
            ai.forceToMono = true;
            var s = ai.defaultSampleSettings;
            s.loadType = assetPath.Contains("/Music/") ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
            s.compressionFormat = AudioCompressionFormat.Vorbis;
            s.quality = 0.7f;
            ai.defaultSampleSettings = s;
        }
    }

    public static class AudioBuilder
    {
        const string Src = "Assets/Audio/Source/";
        const string Out = "Assets/Audio/SFX/";

        [MenuItem("ZS/Rebuild Sound Clips")]
        /// <summary>Old tool that cut clips out of downloaded sounds. All sounds are now original files in Assets/Audio/SFX.</summary>
        [MenuItem("ZS/Rebuild Sound Clips")]
        public static void BuildClips() { Debug.Log("[ZS] Sounds are ready-made in Assets/Audio/SFX - nothing to cut."); }

        static AudioClip Clip(string path) => AssetDatabase.LoadAssetAtPath<AudioClip>(path);

        /// <summary>Puts the SoundLibrary (all clip references) into the open scene.</summary>
        public static ZS.SoundLibrary BuildLibrary()
        {
            // all sound effects are original (generated) - see CREDITS.txt
            var lib = new GameObject("SoundLibrary").AddComponent<ZS.SoundLibrary>();
            // weapon order: 0 pistol, 1 SMG, 2 shotgun, 3 minigun, 4 bomb launcher
            lib.fire = new[] { Clip(Out + "pistol_shot.wav"), Clip(Out + "smg_shot.wav"), Clip(Out + "shotgun_shot.wav"), null, Clip(Out + "launcher_thump.wav") };
            lib.reload = new[] { Clip(Out + "reload_pistol.wav"), Clip(Out + "reload_smg.wav"), Clip(Out + "reload_shotgun.wav"), Clip(Out + "reload_heavy.wav"), Clip(Out + "reload_heavy.wav") };
            lib.fireVolume = new[] { 0.6f, 0.4f, 0.75f, 0f, 0.6f };
            lib.minigunSpinUp = Clip(Out + "minigun_spinup.wav");
            lib.minigunLoop = Clip(Out + "minigun_loop.wav");
            lib.minigunEnd = Clip(Out + "minigun_end.wav");
            lib.explosion = Clip(Out + "explosion.wav");
            lib.waveStart = Clip(Out + "wave_start.wav");
            lib.waveClear = Clip(Out + "wave_clear.wav");
            lib.enemyShot = Clip(Out + "pistol_shot.wav");
            lib.legendaryFire = new[] { null, Clip(Out + "flame_loop.wav"), Clip(Out + "laser_shot.wav"), Clip(Out + "rocket_launch.wav"), Clip(Out + "tesla_zap.wav"), Clip(Out + "freeze_shot.wav") };
            lib.flameLoop = Clip(Out + "flame_loop.wav");
            lib.rocketExplosion = Clip(Out + "rocket_explosion.wav");
            lib.zombieDeath = Clip(Out + "zombie_death.wav");
            lib.zombieGroan = Clip(Out + "zombie_groan.wav");
            lib.humanDeath = Clip(Out + "human_death.wav");
            lib.upgradePick = Clip(Out + "upgrade_pick.wav");
            lib.playerDeath = Clip(Out + "player_death.wav");
            lib.bossDeath = Clip(Out + "boss_death.wav");
            lib.musicTracks = new[] { "level1", "level2", "level3", "level4", "level5", "menu" }.Select(n => Clip("Assets/Audio/Music/" + n + ".mp3")).Where(c => c != null).ToArray();
            return lib;
        }

        /// <summary>Background music for the open scene: "menu", "level1".."level5" (Assets/Audio/Music).</summary>
        public static void BuildMusic(string name, float volume = 0.3f)
        {
            var mp = new GameObject("Music").AddComponent<ZS.MusicPlayer>();
            mp.clip = Clip("Assets/Audio/Music/" + name + ".mp3");
            mp.volume = volume;
            mp.waitForFirstPick = name != "menu";
            if (mp.clip == null) Debug.LogWarning("[ZS] Missing music " + name);
        }

        static void Slice(string src, string dst, float start, float end, float fadeIn, float fadeOut, bool zeroCross = false)
        {
            var c = Clip(Src + src);
            if (c == null) { Debug.LogWarning("[ZS] Missing sound " + src); return; }
            c.LoadAudioData();
            var all = new float[c.samples * c.channels];
            c.GetData(all, 0);
            int f = c.frequency;
            int a = Mathf.Clamp((int)(start * f), 0, all.Length - 1), b = Mathf.Clamp((int)(end * f), a + 1, all.Length);
            if (zeroCross) { a = NearestZero(all, a); b = NearestZero(all, b); }
            int n = b - a;
            var s = new float[n];
            System.Array.Copy(all, a, s, 0, n);
            int fi = (int)(fadeIn * f), fo = (int)(fadeOut * f);
            for (int i = 0; i < fi && i < n; i++) s[i] *= i / (float)fi;
            for (int i = 0; i < fo && i < n; i++) s[n - 1 - i] *= i / (float)fo;
            float peak = 0.0001f; foreach (var v in s) peak = Mathf.Max(peak, Mathf.Abs(v));
            float g = 0.9f / peak;
            for (int i = 0; i < n; i++) s[i] *= g;
            WriteWav(Out + dst, s, f);
        }

        static int NearestZero(float[] d, int i)
        {
            for (int k = 0; k < 2000; k++)
            {
                int x = i + k; if (x > 0 && x < d.Length && d[x - 1] <= 0f && d[x] > 0f) return x;
                x = i - k; if (x > 0 && x < d.Length && d[x - 1] <= 0f && d[x] > 0f) return x;
            }
            return i;
        }

        static void WriteWav(string path, float[] s, int freq)
        {
            using (var fs = File.Create(path))
            using (var w = new BinaryWriter(fs))
            {
                int bytes = s.Length * 2;
                w.Write(Encoding.ASCII.GetBytes("RIFF")); w.Write(36 + bytes); w.Write(Encoding.ASCII.GetBytes("WAVE"));
                w.Write(Encoding.ASCII.GetBytes("fmt ")); w.Write(16); w.Write((short)1); w.Write((short)1);
                w.Write(freq); w.Write(freq * 2); w.Write((short)2); w.Write((short)16);
                w.Write(Encoding.ASCII.GetBytes("data")); w.Write(bytes);
                foreach (var v in s) w.Write((short)Mathf.Clamp(Mathf.RoundToInt(v * 32767f), -32768, 32767));
            }
        }
    }
}

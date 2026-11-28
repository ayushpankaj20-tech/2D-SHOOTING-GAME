using UnityEngine;

namespace ZS
{
    /// <summary>All game sounds (filled in by the scene builder) + a small pool of 2D audio sources.</summary>
    public class SoundLibrary : MonoBehaviour
    {
        public static SoundLibrary I { get; private set; }
        public static float SfxVolume => GameSettings.SfxVolume;

        [Header("Per weapon: 0 pistol, 1 SMG, 2 shotgun, 3 minigun, 4 bomb launcher")]
        public AudioClip[] fire;
        public AudioClip[] reload;
        public float[] fireVolume;
        [Header("Minigun (spin-up -> loop while firing -> wind-down)")]
        public AudioClip minigunSpinUp, minigunLoop, minigunEnd;
        [Header("World / waves")]
        public AudioClip explosion, waveStart, waveClear, enemyShot;
        [Header("Legendary guns (index = WeaponDef.Special: 1 flame, 2 laser, 3 rocket, 4 tesla, 5 freeze)")]
        public AudioClip[] legendaryFire;
        [Header("All music (endless plays them one after another)")]
        public AudioClip[] musicTracks;
        public AudioClip flameLoop, rocketExplosion;
        [Header("Zombies / UI")]
        public AudioClip zombieDeath, zombieGroan, humanDeath, upgradePick, playerDeath, bossDeath;

        float lastDeath, groanT = 3f;

        AudioSource[] pool; int next;
        const int PoolSize = 20;

        void Awake()
        {
            I = this;
            pool = new AudioSource[PoolSize];
            for (int i = 0; i < PoolSize; i++)
            {
                var s = gameObject.AddComponent<AudioSource>();
                s.playOnAwake = false; s.spatialBlend = 0f;
                pool[i] = s;
            }
        }
        void OnDestroy() { if (I == this) I = null; }

        /// <summary>Death sound by enemy type: humans scream, zombies croak, bugs squeak, bosses roar.</summary>
        public static void EnemyDeath(EnemyHealth e)
        {
            if (I == null || e == null) return;
            if (e.isBoss && I.bossDeath != null) { Play(I.bossDeath, 1f, 0f); return; }
            if (Time.time - I.lastDeath < 0.06f) return;
            I.lastDeath = Time.time;
            var ch = e.GetComponent<EnemyChase>();
            string t = ch != null ? ch.typeName : "";
            bool human = t == "Gunman" || t == "Headless" || t == "BossWarlord";
            bool bug = t.StartsWith("Bug") || t == "Splitter" || t == "BossQueen";
            float pitch = e.isBoss ? 0.7f : bug ? 1.6f : 1f;
            PlayAt(human ? I.humanDeath : I.zombieDeath, e.transform.position, e.isBoss ? 1f : 0.55f, 0.1f, pitch);
        }

        void Update()
        {
            // random groans from zombies near the player while fighting
            var wm = WaveManager.I;
            if (zombieGroan == null || wm == null || wm.state != WaveManager.State.Fighting || wm.Paused) return;
            groanT -= Time.deltaTime;
            if (groanT > 0f) return;
            groanT = Random.Range(2.5f, 5f);
            var p = PlayerController.Instance; if (p == null || EnemyChase.All.Count == 0) return;
            for (int tries = 0; tries < 6; tries++)
            {
                var c = EnemyChase.All[Random.Range(0, EnemyChase.All.Count)];
                if (c == null || c.typeName.StartsWith("Bug") || c.typeName == "Splitter" || c.typeName == "Gunman") continue;
                if (Vector2.Distance(c.transform.position, p.transform.position) > 10f) continue;
                PlayAt(zombieGroan, c.transform.position, 0.5f, 0.15f, c.typeName.StartsWith("Boss") || c.typeName == "Brute" ? 0.7f : 1f);
                return;
            }
        }

        /// <summary>Make a dedicated source (e.g. for the minigun loop).</summary>
        public AudioSource NewSource()
        {
            var s = gameObject.AddComponent<AudioSource>();
            s.playOnAwake = false; s.spatialBlend = 0f;
            return s;
        }

        public static void Play(AudioClip clip, float volume = 1f, float pitchJitter = 0.05f, float pitch = 1f)
        {
            if (I == null || clip == null) return;
            var s = I.pool[I.next];
            I.next = (I.next + 1) % PoolSize;
            s.pitch = pitch * (1f + Random.Range(-pitchJitter, pitchJitter));
            s.PlayOneShot(clip, volume * SfxVolume);
        }

        /// <summary>World sound: quieter the further it is from the player.</summary>
        public static void PlayAt(AudioClip clip, Vector2 pos, float volume = 1f, float pitchJitter = 0.05f, float pitch = 1f)
        {
            var p = PlayerController.Instance;
            float d = p != null ? Vector2.Distance(p.transform.position, pos) : 0f;
            float v = volume * Mathf.Clamp01(1.15f - d / 16f);
            if (v > 0.02f) Play(clip, v, pitchJitter, pitch);
        }
    }
}

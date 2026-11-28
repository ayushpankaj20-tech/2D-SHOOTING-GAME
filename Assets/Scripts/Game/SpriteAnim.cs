using System;
using UnityEngine;

namespace ZS
{
    /// <summary>Tiny frame-by-frame sprite player (no Animator needed).</summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class SpriteAnim : MonoBehaviour
    {
        public Sprite[] frames;
        public float fps = 12f;
        public bool loop = true;
        public float speedMultiplier = 1f;

        SpriteRenderer sr;
        float t;
        int index;
        Action onDone;

        public bool IsPlaying(Sprite[] clip) => frames == clip;
        public bool Finished { get; private set; }

        void Awake() { sr = GetComponent<SpriteRenderer>(); }

        public void Play(Sprite[] clip, float clipFps, bool clipLoop, Action done = null, bool restart = false)
        {
            if (clip == null || clip.Length == 0) return;
            if (!restart && frames == clip) return;
            frames = clip; fps = clipFps; loop = clipLoop; onDone = done;
            t = 0f; index = 0; Finished = false;
            if (sr == null) sr = GetComponent<SpriteRenderer>();
            sr.sprite = frames[0];
        }

        void Update()
        {
            if (frames == null || frames.Length == 0 || Finished) return;
            t += Time.deltaTime * fps * speedMultiplier;
            while (t >= 1f)
            {
                t -= 1f;
                index++;
                if (index >= frames.Length)
                {
                    if (loop) index = 0;
                    else
                    {
                        index = frames.Length - 1; Finished = true;
                        var cb = onDone; onDone = null; cb?.Invoke();
                        break;
                    }
                }
            }
            sr.sprite = frames[index];
        }
    }
}

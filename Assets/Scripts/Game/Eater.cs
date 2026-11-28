using UnityEngine;

namespace ZS
{
    /// <summary>Ambusher: crouched over a body, eating. Ignores you until you come close or shoot it, then lunges.</summary>
    [RequireComponent(typeof(EnemyChase))]
    public class Eater : MonoBehaviour
    {
        public Sprite[] eatFrames;
        public float wakeDistance = 4.2f, maxSleep = 30f, lungeTime = 0.8f, lungeSpeed = 3.2f;

        EnemyChase chase; EnemyHealth eh; float t; bool awake;

        void Awake()
        {
            chase = GetComponent<EnemyChase>();
            eh = GetComponent<EnemyHealth>();
            chase.dormant = true;
        }

        void Start()
        {
            if (chase.body != null) chase.body.rotation = Quaternion.Euler(0, 0, Random.Range(0f, 360f));
            if (chase.anim != null && eatFrames != null && eatFrames.Length > 0) chase.anim.Play(eatFrames, 10f, true, null, true);
            var L = FxLibrary.I;
            if (L != null && L.blood != null && L.blood.Length > 0)
                Fx.Decal(L.blood[Random.Range(0, L.blood.Length)], transform.position, 1.1f, new Color(0.55f, 0.05f, 0.05f, 0.9f));
        }

        void Update()
        {
            if (awake || eh == null || eh.IsDead) return;
            t += Time.deltaTime;
            var p = PlayerController.Instance;
            bool near = p != null && Vector2.Distance(p.transform.position, transform.position) < wakeDistance;
            if (near || eh.Health < eh.maxHealth || t > maxSleep) Wake();
        }

        void Wake()
        {
            awake = true;
            chase.dormant = false;
            if (chase.anim != null && chase.walkFrames != null && chase.walkFrames.Length > 0) chase.anim.Play(chase.walkFrames, chase.walkFps, true, null, true);
            chase.Lunge(lungeTime, lungeSpeed);
            if (SoundLibrary.I != null) SoundLibrary.PlayAt(SoundLibrary.I.zombieGroan, transform.position, 0.8f, 0.05f, 0.85f);
            var L = FxLibrary.I;
            if (L != null) Fx.Spawn(L.ring, transform.position, 0, 0.4f, new Color(1f, 0.3f, 0.25f, 0.9f), 0.3f, 22, default, 0, 0, 3f, 0f, true);
        }
    }
}

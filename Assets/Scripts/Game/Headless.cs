using UnityEngine;

namespace ZS
{
    /// <summary>Zombie officer: when killed, his headless body keeps running at you for a couple of seconds.</summary>
    [RequireComponent(typeof(EnemyHealth))]
    public class Headless : MonoBehaviour
    {
        public Sprite[] headlessFrames;
        public float runTime = 2.2f, runSpeed = 3.6f, damage = 14f;

        void Awake() { GetComponent<EnemyHealth>().Died += OnDied; }

        void OnDied(EnemyHealth eh)
        {
            if (headlessFrames == null || headlessFrames.Length == 0) return;
            var chase = eh.GetComponent<EnemyChase>();
            if (chase == null || chase.body == null) return;
            var bodySR = chase.body.GetComponent<SpriteRenderer>();
            if (bodySR != null) bodySR.enabled = false;

            var go = new GameObject("HeadlessBody");
            go.transform.SetPositionAndRotation(transform.position, chase.body.rotation);
            go.transform.localScale = chase.body.lossyScale;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = headlessFrames[0]; sr.sortingOrder = 4;
            if (bodySR != null) sr.color = bodySR.color;
            var anim = go.AddComponent<SpriteAnim>();
            anim.Play(headlessFrames, 12f, true);
            var r = go.AddComponent<HeadlessRunner>();
            r.life = runTime; r.speed = runSpeed; r.damage = damage * WaveManager.EnemyDamageMul; r.sr = sr; r.anim = anim;
        }
    }
}

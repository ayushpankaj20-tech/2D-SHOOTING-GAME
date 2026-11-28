using UnityEngine;

namespace ZS
{
    /// <summary>Main-menu background: an enemy that shuffles around aimlessly.</summary>
    public class MenuWanderer : MonoBehaviour
    {
        public Rect area = new Rect(-14, -8, 28, 16);
        public float speed = 0.8f;
        public Sprite[] frames; public float fps = 12f;
        public Transform body;
        Vector2 dir; float turnT;

        void Start()
        {
            dir = Random.insideUnitCircle.normalized;
            var anim = body != null ? body.GetComponent<SpriteAnim>() : null;
            if (anim != null && frames != null && frames.Length > 0) anim.Play(frames, fps, true);
        }

        void Update()
        {
            turnT -= Time.deltaTime;
            Vector2 p = transform.position;
            if (turnT <= 0f || !area.Contains(p))
            {
                turnT = Random.Range(2f, 5f);
                Vector2 toCenter = (area.center - p).normalized;
                dir = area.Contains(p) ? (Random.insideUnitCircle.normalized + toCenter * 0.3f).normalized : toCenter;
            }
            transform.position = p + dir * speed * Time.deltaTime;
            if (body != null)
                body.rotation = Quaternion.RotateTowards(body.rotation, Quaternion.Euler(0, 0, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg), 120f * Time.deltaTime);
        }
    }
}

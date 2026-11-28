using UnityEngine;

namespace ZS
{
    /// <summary>Smooth follow with a little look-ahead toward where the player aims. Clamped to the map.</summary>
    public class CameraFollow : MonoBehaviour
    {
        public Transform target;
        public float smoothTime = 0.15f;
        public float lookAhead = 1.5f;
        public bool clampToBounds = true;
        public Rect bounds = new Rect(-20, -20, 40, 40);

        Vector3 velocity;
        Camera cam;
        Vector3 smoothPos;
        static float shake;

        /// <summary>Screen shake. Bigger guns pass bigger numbers (0.05 pistol .. 0.45 explosion).</summary>
        public static void Shake(float amount) { shake = Mathf.Min(0.6f, Mathf.Max(shake, amount)); }

        void Awake() { cam = GetComponent<Camera>(); smoothPos = transform.position; }

        void LateUpdate()
        {
            if (target == null && PlayerController.Instance != null) target = PlayerController.Instance.transform;
            if (target == null) return;

            Vector2 ahead = Vector2.zero;
            var p = PlayerController.Instance;
            if (p != null) ahead = p.AimDirection * lookAhead;

            Vector3 goal = target.position + (Vector3)ahead;
            goal.z = transform.position.z;

            if (clampToBounds && cam != null && cam.orthographic)
            {
                float h = cam.orthographicSize, w = h * cam.aspect;
                goal.x = bounds.width > 2 * w ? Mathf.Clamp(goal.x, bounds.xMin + w, bounds.xMax - w) : bounds.center.x;
                goal.y = bounds.height > 2 * h ? Mathf.Clamp(goal.y, bounds.yMin + h, bounds.yMax - h) : bounds.center.y;
            }

            smoothPos = Vector3.SmoothDamp(smoothPos, goal, ref velocity, smoothTime);
            Vector3 offset = Vector3.zero;
            if (shake > 0.001f)
            {
                offset = (Vector3)(Random.insideUnitCircle * shake * 0.35f);
                shake = Mathf.MoveTowards(shake, 0f, Time.deltaTime * 2.5f);
            }
            transform.position = smoothPos + offset;
        }

        public void SnapToTarget()
        {
            if (target == null) return;
            smoothPos = new Vector3(target.position.x, target.position.y, transform.position.z);
            transform.position = smoothPos;
            velocity = Vector3.zero;
        }
    }
}

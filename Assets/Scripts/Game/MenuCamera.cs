using UnityEngine;

namespace ZS
{
    /// <summary>Slow drifting camera behind the main menu.</summary>
    public class MenuCamera : MonoBehaviour
    {
        public float radius = 3f, speed = 0.05f;
        Vector3 start;
        void Start() { start = transform.position; }
        void Update()
        {
            float t = Time.time * speed * Mathf.PI * 2f;
            transform.position = start + new Vector3(Mathf.Cos(t) * radius, Mathf.Sin(t * 0.7f) * radius * 0.5f, 0);
        }
    }
}

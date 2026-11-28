using UnityEngine;

namespace ZS
{
    /// <summary>Tree tops draw above characters; they turn see-through while the player is underneath.</summary>
    public class TreeCanopy : MonoBehaviour
    {
        public SpriteRenderer canopy;
        public float radius = 1.6f;
        public float fadedAlpha = 0.4f;

        void Update()
        {
            var p = PlayerController.Instance;
            if (canopy == null || p == null) return;
            bool under = ((Vector2)p.transform.position - (Vector2)transform.position).sqrMagnitude < radius * radius;
            var c = canopy.color;
            c.a = Mathf.MoveTowards(c.a, under ? fadedAlpha : 1f, Time.deltaTime * 4f);
            canopy.color = c;
        }
    }
}

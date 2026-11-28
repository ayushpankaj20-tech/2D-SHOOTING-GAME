using TMPro;
using UnityEngine;

namespace ZS
{
    /// <summary>Bends a TextMeshPro line along an arc (a "smile" under a title) with a gentle per-letter wave.</summary>
    [RequireComponent(typeof(TMP_Text))]
    public class CurvedText : MonoBehaviour
    {
        [Tooltip("Arc radius in UI pixels. Smaller = stronger curve. Negative curves the other way.")]
        public float radius = 2000f;
        public float wave = 4f, waveSpeed = 2.5f;

        TMP_Text t;

        void Awake() { t = GetComponent<TMP_Text>(); }

        void LateUpdate()
        {
            if (t == null) return;
            t.ForceMeshUpdate();
            var ti = t.textInfo;
            float time = Time.unscaledTime;
            for (int i = 0; i < ti.characterCount; i++)
            {
                var ci = ti.characterInfo[i];
                if (!ci.isVisible) continue;
                var v = ti.meshInfo[ci.materialReferenceIndex].vertices;
                int vi = ci.vertexIndex;
                Vector3 mid = (v[vi] + v[vi + 2]) * 0.5f;
                float th = mid.x / radius;
                float lift = radius * (1f - Mathf.Cos(th)) + Mathf.Sin(time * waveSpeed + i * 0.45f) * wave;
                var np = new Vector3(radius * Mathf.Sin(th), mid.y + lift, mid.z);
                var q = Quaternion.Euler(0, 0, th * Mathf.Rad2Deg);
                for (int k = 0; k < 4; k++) v[vi + k] = np + q * (v[vi + k] - mid);
            }
            t.UpdateVertexData(TMP_VertexDataUpdateFlags.Vertices);
        }
    }
}

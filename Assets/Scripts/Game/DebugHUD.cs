using UnityEngine;

namespace ZS
{
    /// <summary>Temporary test HUD (big, top-left). Real UI comes with the mobile controls.</summary>
    public class DebugHUD : MonoBehaviour
    {
        public float scale = 1.5f;
        GUIStyle big, mid, small;

        void OnGUI()
        {
            float k = Screen.height / 720f * scale;
            if (big == null)
            {
                big = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold };
                mid = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold };
                small = new GUIStyle(GUI.skin.label);
            }
            big.fontSize = Mathf.RoundToInt(26 * k); mid.fontSize = Mathf.RoundToInt(17 * k); small.fontSize = Mathf.RoundToInt(11 * k);

            var pc = PlayerController.Instance;
            var sh = pc != null ? pc.GetComponent<PlayerShooter>() : null;
            var ph = PlayerHealth.Instance;
            float x = 14 * k, y = 10 * k, w = 230 * k;

            // panel
            GUI.color = new Color(0, 0, 0, 0.35f);
            GUI.DrawTexture(new Rect(x - 8 * k, y - 4 * k, w + 16 * k, 132 * k), Texture2D.whiteTexture);
            GUI.color = Color.white;

            // weapon + ammo
            string weapon = sh != null ? sh.Current.name.ToUpper() : "-";
            Shadow(new Rect(x, y, 600 * k, 34 * k), weapon, big);
            y += 32 * k;
            if (sh != null)
            {
                string ammo = sh.Reloading ? "RELOADING..." : $"{sh.Ammo} / {sh.Current.magazine}";
                if (sh.Current.spinUp > 0f && !sh.Reloading && sh.Spin > 0f) ammo += $"   spin {Mathf.RoundToInt(sh.Spin * 100)}%";
                Shadow(new Rect(x, y, 600 * k, 24 * k), ammo, mid);
                y += 24 * k;
                float a = sh.Reloading ? 0f : (float)sh.Ammo / Mathf.Max(1, sh.Current.magazine);
                Bar(new Rect(x, y, w, 7 * k), a, new Color(1f, 0.8f, 0.3f));
                y += 13 * k;
            }

            // health + stamina
            if (ph != null)
            {
                Bar(new Rect(x, y, w, 10 * k), ph.Health / ph.maxHealth, new Color(0.85f, 0.2f, 0.2f));
                Shadow(new Rect(x + w + 6 * k, y - 6 * k, 300 * k, 20 * k), ph.godMode ? "HP  (GOD MODE)" : $"HP {Mathf.CeilToInt(ph.Health)}", small);
                y += 15 * k;
            }
            if (pc != null)
            {
                Bar(new Rect(x, y, w, 8 * k), pc.Stamina / pc.maxStamina, pc.Exhausted ? new Color(0.6f, 0.6f, 0.6f) : new Color(0.3f, 0.75f, 1f));
                Shadow(new Rect(x + w + 6 * k, y - 6 * k, 300 * k, 20 * k), pc.Sprinting ? "SPRINT!" : "STAMINA", small);
                y += 14 * k;
            }
            Shadow(new Rect(x, y, 600 * k, 22 * k), $"Kills {EnemyHealth.Kills}     Enemies {EnemyChase.All.Count}", mid);

            Shadow(new Rect(14 * k, Screen.height - 22 * k, 2000, 22 * k),
                   "WASD move | Mouse aim | LMB fire | SHIFT sprint | R reload | 1-5 / Q / wheel guns", small);
        }

        static void Bar(Rect r, float v, Color c)
        {
            GUI.color = new Color(0, 0, 0, 0.6f); GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = c; GUI.DrawTexture(new Rect(r.x, r.y, r.width * Mathf.Clamp01(v), r.height), Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        static void Shadow(Rect r, string t, GUIStyle s)
        {
            var c = s.normal.textColor;
            s.normal.textColor = new Color(0, 0, 0, 0.85f); GUI.Label(new Rect(r.x + 2, r.y + 2, r.width, r.height), t, s);
            s.normal.textColor = Color.white; GUI.Label(r, t, s);
            s.normal.textColor = c;
        }
    }
}

using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace ZS
{
    /// <summary>
    /// Touch controls: left stick moves, right stick aims + fires (auto-fire while pushed),
    /// SPRINT (hold), RELOAD and SWAP buttons. Shown on phones/tablets or when CONTROLS is set to MOBILE; F2 or the HUD TOUCH button toggles them.
    /// </summary>
    public class MobileControls : MonoBehaviour
    {
        public VirtualJoystick moveStick, aimStick;
        public HoldButton sprint, reload, swap;
        public RectTransform root;

        bool wasAiming;

        public static bool ShouldShow => GameSettings.TouchControls;

        /// <summary>Switch the touch controls on/off (saved). Used by the HUD button and F2.</summary>
        public static void Toggle() => GameSettings.Controls = GameSettings.TouchControls ? GameSettings.ControlMode.PC : GameSettings.ControlMode.Mobile;

        public static MobileControls Build(Transform canvas)
        {
            var root = UIKit.Stretch(canvas, "MobileControls");
            var mc = root.gameObject.AddComponent<MobileControls>();
            mc.root = root;
            mc.moveStick = Stick(root, "MoveStick", new Vector2(0f, 0f), new Vector2(0.45f, 0.75f), new Vector2(260, 260), UIKit.Cyan);
            mc.aimStick = Stick(root, "AimStick", new Vector2(0.55f, 0f), new Vector2(1f, 0.75f), new Vector2(-260, 260), UIKit.Pink);
            mc.sprint = RoundButton(root, "SPRINT", new Vector2(1, 0), new Vector2(-560, 140), 150, UIKit.Yellow);
            mc.reload = RoundButton(root, "RELOAD", new Vector2(1, 0), new Vector2(-470, 330), 120, UIKit.Green);
            mc.swap = RoundButton(root, "SWAP", new Vector2(1, 0), new Vector2(-290, 470), 120, UIKit.Purple);
            return mc;
        }

        static VirtualJoystick Stick(RectTransform parent, string name, Vector2 zoneMin, Vector2 zoneMax, Vector2 home, Color c)
        {
            // invisible touch zone
            var zone = UIKit.Stretch(parent, name + "Zone");
            zone.anchorMin = zoneMin; zone.anchorMax = zoneMax;
            var zimg = zone.gameObject.AddComponent<Image>(); zimg.color = new Color(0, 0, 0, 0);
            // stick graphics
            Vector2 anchor = new Vector2(zoneMin.x < 0.5f ? 0f : 1f, 0f);
            var baseRt = UIKit.Rect(zone, "Base", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(260, 260));
            baseRt.gameObject.AddComponent<CanvasGroup>().blocksRaycasts = false;
            var ring = UIKit.Image(baseRt, UISkin.I != null ? UISkin.I.ring : null, new Color(c.r, c.g, c.b, 0.85f));
            UIKit.Fill(ring.rectTransform);
            var fill = UIKit.Image(baseRt, UISkin.I != null ? UISkin.I.circle : null, new Color(0, 0, 0, 0.25f));
            UIKit.Fill(fill.rectTransform);
            var knobRt = UIKit.Rect(baseRt, "Knob", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(120, 120));
            var knob = knobRt.gameObject.AddComponent<Image>(); knob.sprite = UISkin.I != null ? UISkin.I.circle : null;
            knob.color = new Color(c.r, c.g, c.b, 0.9f); knob.raycastTarget = false;

            var js = zone.gameObject.AddComponent<VirtualJoystick>();
            js.baseRect = baseRt; js.knob = knobRt; js.radius = 110f;
            js.screenAnchor = anchor; js.cornerOffset = home;
            return js;
        }

        static HoldButton RoundButton(RectTransform parent, string label, Vector2 anchor, Vector2 pos, float size, Color c)
        {
            var rt = UIKit.Rect(parent, label, anchor, pos, new Vector2(size, size));
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = UISkin.I != null ? UISkin.I.circle : null;
            img.color = new Color(c.r * 0.35f, c.g * 0.35f, c.b * 0.35f, 0.75f);
            var ring = UIKit.Image(rt, UISkin.I != null ? UISkin.I.ring : null, c); UIKit.Fill(ring.rectTransform);
            var t = UIKit.Text(rt, label, size * 0.2f, Color.white, Color.Lerp(c, Color.white, 0.3f), TextAlignmentOptions.Center, 0.15f, true, 1f);
            UIKit.Fill(t.rectTransform);
            return rt.gameObject.AddComponent<HoldButton>();
        }

        void Start()
        {
            reload.Tapped += () => PlayerController.Instance?.GetComponent<PlayerShooter>()?.Reload();
            swap.Tapped += () =>
            {
                var pc = PlayerController.Instance; if (pc == null || WaveManager.BlockGameplayInput) return;
                var sh = pc.GetComponent<PlayerShooter>(); int n = sh != null ? sh.weapons.Length : 5;
                pc.SetWeapon((pc.WeaponIndex + 1) % n);
            };
        }

        void Update()
        {
            var kb = Keyboard.current;
            if (kb != null && kb.f2Key.wasPressedThisFrame) Toggle();
            bool show = ShouldShow && !WaveManager.BlockGameplayInput;
            foreach (Transform t in root) if (t.gameObject.activeSelf != show) t.gameObject.SetActive(show);

            var pc = PlayerController.Instance;
            if (pc == null || !show) { if (wasAiming) Release(pc); return; }
            var sh = pc.GetComponent<PlayerShooter>();

            pc.SetMoveInput(moveStick.Value);
            pc.SetSprintHeld(sprint.Held);
            bool aiming = aimStick.Active && aimStick.Value.magnitude > 0.2f;
            if (aiming) { pc.SetAimInput(aimStick.Value); sh?.SetFireHeld(true); }
            else if (wasAiming) { pc.SetAimInput(Vector2.zero); sh?.SetFireHeld(false); }
            wasAiming = aiming;
        }

        void Release(PlayerController pc)
        {
            wasAiming = false;
            if (pc == null) return;
            pc.SetAimInput(Vector2.zero); pc.SetMoveInput(Vector2.zero); pc.SetSprintHeld(false);
            pc.GetComponent<PlayerShooter>()?.SetFireHeld(false);
        }

    }
}

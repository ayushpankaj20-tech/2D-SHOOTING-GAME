using UnityEngine;
using UnityEngine.InputSystem;

namespace ZS
{
    /// <summary>
    /// Top-down player: moves in 8 directions, the whole body rotates to face the aim.
    /// PC: WASD/arrows + mouse. Gamepad: left stick + right stick. Mobile sticks feed SetMoveInput/SetAimInput.
    /// Keys 1-5 switch weapon pose (pistol, SMG, shotgun, minigun, launcher placeholder).
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class PlayerController : MonoBehaviour
    {
        public static PlayerController Instance { get; private set; }
        /// <summary>The car/rock/tree the player is standing inside right now (the player walks through cover).</summary>
        public static Collider2D InsideObstacle { get; private set; }

        [Header("Movement")]
        public float moveSpeed = 4.5f;
        public float acceleration = 40f;

        [Header("Sprint (Shift / left-stick click)")]
        public float sprintMultiplier = 1.7f;
        public float maxStamina = 100f;
        public float sprintDrain = 40f;      // per second (~2.5 s of sprint from full)
        public float staminaRegen = 25f;     // per second
        public float regenDelay = 0.7f;      // pause after sprinting before stamina comes back
        public float exhaustedUntil = 25f;   // after running dry, need this much stamina to sprint again

        public float Stamina { get; private set; }
        public bool Sprinting { get; private set; }
        public bool Exhausted { get; private set; }
        float regenWait; bool externalSprint; float dustT;

        [Header("Visuals")]
        public Transform body;               // rotates to aim; holds the SpriteRenderer
        public SpriteRenderer bodyRenderer;
        public Sprite[] weaponPoses;         // 0 pistol, 1 smg, 2 shotgun, 3 minigun, 4 launcher (placeholder)
        public string[] weaponNames = { "Pistol", "SMG", "Shotgun", "Minigun", "Bomb Launcher" };
        public float bobAmount = 0.06f;
        public float bobSpeed = 14f;

        public Vector2 AimDirection { get; private set; } = Vector2.right;
        public float AimDistance { get; private set; } = 6f;   // distance to the mouse point (for grenades)
        public Vector2 MoveInput { get; private set; }
        public int WeaponIndex { get; private set; }
        [HideInInspector] public float speedMultiplier = 1f;
        float kick;
        float slowT, slowMul = 1f;
        static readonly Collider2D[] insideBuf = new Collider2D[6];

        /// <summary>Frost Titan's nova etc.</summary>
        public void Slow(float mul, float seconds) { slowMul = mul; slowT = seconds; }
        public bool Slowed => slowT > 0f;

        Rigidbody2D rb;
        Vector3 bodyBaseScale;
        float bobT;
        Vector2 externalMove; bool hasExternalMove;
        Vector2 externalAim; bool hasExternalAim;

        void Awake()
        {
            Instance = this;
            InsideObstacle = null;
            rb = GetComponent<Rigidbody2D>();
            if (GetComponent<PlayerStats>() == null) gameObject.AddComponent<PlayerStats>();
            if (body != null) bodyBaseScale = body.localScale;
        }

        void OnDestroy() { if (Instance == this) { Instance = null; InsideObstacle = null; } }

        void Start() { SetWeapon(0); Stamina = maxStamina; IgnoreCover(); }

        /// <summary>The player walks through cars, rocks, trees, barrels and crates (zombies still go round them). Map walls still block.</summary>
        void IgnoreCover()
        {
            var me = GetComponent<Collider2D>(); if (me == null) return;
            foreach (var o in FindObjectsByType<Obstacle>())
                foreach (var c in o.GetComponentsInChildren<Collider2D>()) Physics2D.IgnoreCollision(me, c, true);
            foreach (var d in FindObjectsByType<Destructible>())
                foreach (var c in d.GetComponentsInChildren<Collider2D>()) Physics2D.IgnoreCollision(me, c, true);
        }

        void UpdateInside()
        {
            InsideObstacle = null;
            int n = Physics2D.OverlapPoint(rb.position, ContactFilter2D.noFilter, insideBuf);
            for (int i = 0; i < n; i++)
            {
                var c = insideBuf[i];
                if (c == null || c.isTrigger) continue;
                if (c.GetComponentInParent<Obstacle>() != null || c.GetComponentInParent<Destructible>() != null) { InsideObstacle = c; return; }
            }
        }

        public void SetSprintHeld(bool held) { externalSprint = held; }
        public void MultiplyMaxStamina(float m) { maxStamina *= m; Stamina = maxStamina; Exhausted = false; }

        void UpdateSprint()
        {
            var kb = Keyboard.current; var gp = Gamepad.current;
            bool want = externalSprint
                        || (kb != null && (kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed))
                        || (gp != null && gp.leftStickButton.isPressed);
            bool moving = MoveInput.sqrMagnitude > 0.05f;
            if (Exhausted && Stamina >= exhaustedUntil) Exhausted = false;
            Sprinting = want && moving && !Exhausted && Stamina > 0f;

            if (Sprinting)
            {
                if (PlayerStats.I == null || !PlayerStats.I.SprintBuff) Stamina = Mathf.Max(0f, Stamina - sprintDrain * Time.deltaTime);   // SPRINT power-up: no drain
                regenWait = regenDelay;
                if (Stamina <= 0f) Exhausted = true;
                dustT -= Time.deltaTime;
                if (dustT <= 0f && FxLibrary.I != null)
                {
                    dustT = 0.09f;
                    Fx.Spawn(FxLibrary.I.smoke, (Vector2)transform.position - MoveInput * 0.3f + Random.insideUnitCircle * 0.1f,
                             Random.Range(0, 360f), 0.25f, new Color(0.55f, 0.5f, 0.42f, 0.45f), 0.5f, 5,
                             -MoveInput * 0.6f, 2f, 0f, 2.2f, 0f);
                }
            }
            else
            {
                regenWait -= Time.deltaTime;
                if (regenWait <= 0f) Stamina = Mathf.Min(maxStamina, Stamina + staminaRegen * Time.deltaTime);
            }
        }

        // ---- API used by touch controls and by automated tests ----
        public void SetMoveInput(Vector2 v) { externalMove = Vector2.ClampMagnitude(v, 1f); hasExternalMove = v.sqrMagnitude > 0.0001f; }
        public void SetAimInput(Vector2 v) { externalAim = v; hasExternalAim = v.sqrMagnitude > 0.0001f; }
        public void ClearExternalInput() { hasExternalMove = hasExternalAim = false; }

        /// <summary>Gun recoil: pushes the body back a little along the aim; it springs back.</summary>
        public void Kick(float amount) { kick = Mathf.Max(kick, amount); }

        public void SetWeapon(int i)
        {
            if (weaponPoses == null || weaponPoses.Length == 0) return;
            WeaponIndex = Mathf.Clamp(i, 0, weaponPoses.Length - 1);
            if (bodyRenderer != null) bodyRenderer.sprite = weaponPoses[WeaponIndex];
        }

        void Update()
        {
            ReadMove();
            ReadAim();
            if (!WaveManager.BlockGameplayInput) ReadWeaponKeys();
            UpdateSprint();

            float angle = Mathf.Atan2(AimDirection.y, AimDirection.x) * Mathf.Rad2Deg;
            if (body != null)
            {
                body.rotation = Quaternion.Euler(0, 0, angle);
                // walk bob: small breathing scale while moving
                float speed01 = rb.linearVelocity.magnitude / Mathf.Max(0.01f, moveSpeed);
                bobT += Time.deltaTime * bobSpeed * speed01;
                float s = 1f + Mathf.Sin(bobT) * bobAmount * speed01;
                body.localScale = new Vector3(bodyBaseScale.x * s, bodyBaseScale.y * (2f - s), bodyBaseScale.z);
                kick = Mathf.MoveTowards(kick, 0f, Time.deltaTime * 1.2f);
                body.localPosition = -(Vector3)(AimDirection * kick);
            }
        }

        void FixedUpdate()
        {
            UpdateInside();
            slowT -= Time.fixedDeltaTime;
            float extra = (slowT > 0f ? slowMul : 1f) * (PlayerStats.I != null ? PlayerStats.I.SpeedBonus : 1f);
            Vector2 target = MoveInput * moveSpeed * speedMultiplier * extra * (Sprinting ? sprintMultiplier : 1f);
            rb.linearVelocity = Vector2.MoveTowards(rb.linearVelocity, target, acceleration * Time.fixedDeltaTime);
        }

        void ReadMove()
        {
            Vector2 m = Vector2.zero;
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) m.y += 1;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) m.y -= 1;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) m.x += 1;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) m.x -= 1;
            }
            var gp = Gamepad.current;
            if (gp != null && gp.leftStick.ReadValue().sqrMagnitude > 0.04f) m = gp.leftStick.ReadValue();
            if (hasExternalMove) m = externalMove;
            MoveInput = Vector2.ClampMagnitude(m, 1f);
        }

        void ReadAim()
        {
            if (hasExternalAim) { AimDirection = externalAim.normalized; AimDistance = 6f; return; }

            var gp = Gamepad.current;
            if (gp != null && gp.rightStick.ReadValue().sqrMagnitude > 0.09f) { AimDirection = gp.rightStick.ReadValue().normalized; return; }

            var mouse = Mouse.current;
            var cam = Camera.main;
            if (mouse != null && cam != null && Application.isFocused)
            {
                Vector3 mp = mouse.position.ReadValue();
                mp.z = -cam.transform.position.z;
                Vector2 world = cam.ScreenToWorldPoint(mp);
                Vector2 d = world - (Vector2)transform.position;
                if (d.sqrMagnitude > 0.04f) { AimDirection = d.normalized; AimDistance = d.magnitude; return; }
            }
            // fallback: face where we walk
            if (MoveInput.sqrMagnitude > 0.01f) AimDirection = MoveInput.normalized;
        }

        void ReadWeaponKeys()
        {
            var kb = Keyboard.current;
            if (kb == null) return;
            if (kb.digit1Key.wasPressedThisFrame) SetWeapon(0);
            if (kb.digit2Key.wasPressedThisFrame) SetWeapon(1);
            if (kb.digit3Key.wasPressedThisFrame) SetWeapon(2);
            if (kb.digit4Key.wasPressedThisFrame) SetWeapon(3);
            if (kb.digit5Key.wasPressedThisFrame) SetWeapon(4);
        }
    }
}

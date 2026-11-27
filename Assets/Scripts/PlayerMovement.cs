using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class PlayerMovement : MonoBehaviour
{
    [Header("Configuracion de Movimiento")]
    [SerializeField] private float moveSpeed = 5f;
    [SerializeField] private float dashMultiplier = 2.1f;
    [SerializeField] private float dashDuration = 0.22f;
    [SerializeField] private float dashCooldown = 1.6f;

    private Rigidbody2D rb;
    private Animator animator;
    private SpriteRenderer sr;
    private Color baseColor = Color.white;

    private Vector2 movement;
    private Vector2 lastMoveDirection = Vector2.down;
    private float dashTimer;
    private float dashCooldownTimer;
    private float flashTimer;

    public Vector2 Movement => movement;
    public Vector2 LastMoveDirection => lastMoveDirection;
    public bool IsMoving => movement.sqrMagnitude > 0.001f;
    public bool InputBlocked { get; set; }
    public float DashCooldownNormalized => dashCooldown <= 0f ? 0f : Mathf.Clamp01(dashCooldownTimer / dashCooldown);
    public bool CanDash => dashCooldownTimer <= 0f && !InputBlocked;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>();
        sr = GetComponent<SpriteRenderer>();
        if (sr != null) baseColor = sr.color;

        if (animator != null)
        {
            animator.SetFloat("LastMoveX", 0f);
            animator.SetFloat("LastMoveY", -1f);
            animator.SetBool("IsMoving", false);
        }
    }

    public void SetBaseColor(Color c)
    {
        baseColor = c;
        if (sr == null) sr = GetComponent<SpriteRenderer>();
        if (sr != null) sr.color = c;
    }

    public void TriggerDash()
    {
        if (!CanDash) return;
        dashTimer = dashDuration;
        dashCooldownTimer = dashCooldown;
        SoundFX.EnsureExists();
        SoundFX.Instance?.PlayClick();
    }

    public void FlashDamage()
    {
        flashTimer = 0.35f;
    }

    void Update()
    {
        if (dashTimer > 0f) dashTimer -= Time.deltaTime;
        if (dashCooldownTimer > 0f) dashCooldownTimer -= Time.deltaTime;

        if (flashTimer > 0f && sr != null)
        {
            flashTimer -= Time.deltaTime;
            sr.color = flashTimer > 0f ? new Color(1f, 0.35f, 0.35f, 1f) : baseColor;
        }

        if (InputBlocked)
        {
            movement = Vector2.zero;
            UpdateAnimator(false);
            return;
        }

        float moveX = 0f;
        float moveY = 0f;

        // 1. Joystick virtual en pantalla
        if (VirtualJoystick.Active != null && VirtualJoystick.Active.Direction.sqrMagnitude > 0.01f)
        {
            moveX = VirtualJoystick.Active.Direction.x;
            moveY = VirtualJoystick.Active.Direction.y;
        }

#if ENABLE_INPUT_SYSTEM
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null)
        {
            if (moveX == 0f && moveY == 0f)
            {
                if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed) moveY += 1f;
                if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed) moveY -= 1f;
                if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed) moveX -= 1f;
                if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) moveX += 1f;
            }
            if (keyboard.leftShiftKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame)
            {
                TriggerDash();
            }
        }

        Gamepad gamepad = Gamepad.current;
        if (gamepad != null)
        {
            if (moveX == 0f && moveY == 0f)
            {
                Vector2 stick = gamepad.leftStick.ReadValue();
                if (stick.sqrMagnitude > 0.05f)
                {
                    moveX = stick.x;
                    moveY = stick.y;
                }
                else
                {
                    if (gamepad.dpad.up.isPressed) moveY += 1f;
                    if (gamepad.dpad.down.isPressed) moveY -= 1f;
                    if (gamepad.dpad.left.isPressed) moveX -= 1f;
                    if (gamepad.dpad.right.isPressed) moveX += 1f;
                }
            }
            if (gamepad.buttonSouth.wasPressedThisFrame)
            {
                TriggerDash();
            }
        }
#endif

        if (moveX == 0f && moveY == 0f)
        {
            try
            {
                moveX = Input.GetAxisRaw("Horizontal");
                moveY = Input.GetAxisRaw("Vertical");
                if (Input.GetKeyDown(KeyCode.LeftShift) || Input.GetKeyDown(KeyCode.Space))
                {
                    TriggerDash();
                }
            }
            catch { }
        }

        Vector2 raw = new Vector2(moveX, moveY);
        movement = raw.sqrMagnitude > 1f ? raw.normalized : raw;

        bool isMoving = movement.sqrMagnitude > 0.001f;
        if (isMoving)
        {
            if (Mathf.Abs(movement.x) > Mathf.Abs(movement.y))
                lastMoveDirection = new Vector2(Mathf.Sign(movement.x), 0f);
            else
                lastMoveDirection = new Vector2(0f, Mathf.Sign(movement.y));
        }

        UpdateAnimator(isMoving);
    }

    private void UpdateAnimator(bool isMoving)
    {
        if (animator == null) return;
        animator.SetBool("IsMoving", isMoving);
        animator.SetFloat("MoveX", movement.x);
        animator.SetFloat("MoveY", movement.y);
        animator.SetFloat("LastMoveX", lastMoveDirection.x);
        animator.SetFloat("LastMoveY", lastMoveDirection.y);
    }

    void FixedUpdate()
    {
        float speed = dashTimer > 0f ? moveSpeed * dashMultiplier : moveSpeed;
        Vector2 dir = (dashTimer > 0f && !IsMoving) ? lastMoveDirection : movement;
#if UNITY_6000_0_OR_NEWER
        rb.linearVelocity = dir * speed;
#else
        rb.velocity = dir * speed;
#endif
    }
}

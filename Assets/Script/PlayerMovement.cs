using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D))]
public class PlayerMovement : MonoBehaviour
{
    [Header("Pergerakan & Lompat")]
    [SerializeField] private float moveSpeed = 6f;
    [SerializeField] private float jumpForce = 12f;

    [Header("Cek Tanah (Ground Check)")]
    [SerializeField] private Transform groundCheck;
    [SerializeField] private float groundCheckRadius = 0.2f;
    [SerializeField] private LayerMask groundLayer;

    [Header("Dash (cooldown singkat + i-frame)")]
    [SerializeField] private float dashSpeed = 16f;
    [SerializeField] private float dashDuration = 0.15f;
    [SerializeField] private float dashCooldown = 0.8f;

    [Header("Aksesoris")]
    [SerializeField] private float speedBootsMultiplier = 1.3f;

    public float FacingDirection => facingDirection;
    public float DashCooldownLeft => Mathf.Max(0f, dashCooldownTimer);

    private Rigidbody2D rb;
    private SurvivalAndCamp survival;
    private float moveInput;
    private float facingDirection = 1f;
    private bool isGrounded;
    private bool isDashing;
    private float dashTimer, dashCooldownTimer;
    private int airJumpsLeft;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.freezeRotation = true;
        survival = GetComponent<SurvivalAndCamp>();
        groundLayer = groundLayer | GameLayers.GroundMask; // tilemap procedural berada di layer "Ground"
    }

    private bool Has(ItemType t) => Inventory.Instance != null && Inventory.Instance.Has(t, 1);

    private void Update()
    {
        if (dashCooldownTimer > 0f) dashCooldownTimer -= Time.deltaTime;

        if (isDashing)
        {
            dashTimer -= Time.deltaTime;
            if (dashTimer <= 0f) isDashing = false;
            return;
        }
        ReadInput();
    }

    private void FixedUpdate()
    {
        if (groundCheck != null)
            isGrounded = Physics2D.OverlapCircle(groundCheck.position, groundCheckRadius, groundLayer);
        if (isGrounded) airJumpsLeft = 1;

        if (isDashing)
        {
            rb.linearVelocity = new Vector2(facingDirection * dashSpeed, 0f);
            return;
        }

        float speed = moveSpeed * (Has(ItemType.SpeedBoots) ? speedBootsMultiplier : 1f);
        rb.linearVelocity = new Vector2(moveInput * speed, rb.linearVelocity.y);
    }

    private void ReadInput()
    {
        var kb = Keyboard.current;
        if (kb == null) { moveInput = 0f; return; }

        float left = (kb.aKey.isPressed || kb.leftArrowKey.isPressed) ? -1f : 0f;
        float right = (kb.dKey.isPressed || kb.rightArrowKey.isPressed) ? 1f : 0f;
        moveInput = left + right;
        bool jumpPressed = kb.spaceKey.wasPressedThisFrame;
        bool dashPressed = kb.leftShiftKey.wasPressedThisFrame;

        if (moveInput != 0f) facingDirection = Mathf.Sign(moveInput);

        if (jumpPressed)
        {
            if (isGrounded) rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
            else if (airJumpsLeft > 0 && Has(ItemType.DoubleJumpCharm))
            {
                airJumpsLeft--;
                rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
            }
        }

        if (dashPressed && dashCooldownTimer <= 0f)
        {
            isDashing = true;
            dashTimer = dashDuration;
            dashCooldownTimer = dashCooldown;
            if (survival != null) survival.GrantInvulnerability(dashDuration + 0.05f); // menghindari serangan
        }
    }

    private void OnDrawGizmosSelected()
    {
        if (groundCheck != null)
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(groundCheck.position, groundCheckRadius);
        }
    }
}
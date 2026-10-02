using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(SpriteRenderer))]
public class PlayerController : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float moveSpeed = 7f;
    [SerializeField] private float acceleration = 50f;
    [SerializeField] private float deceleration = 60f;

    [Header("Jump")]
    [SerializeField] private float jumpVelocity = 13f;

    [SerializeField, Range(0.1f, 1f)]
    private float jumpCutMultiplier = 0.5f;

    [SerializeField] private float coyoteTime = 0.10f;
    [SerializeField] private float jumpBufferTime = 0.12f;

    [Header("Ground Check")]
    [SerializeField] private Transform groundCheck;
    [SerializeField] private float groundCheckRadius = 0.12f;
    [SerializeField] private LayerMask groundLayer;

    [Header("Runtime Debug")]
    [SerializeField] private bool isGrounded;
    [SerializeField] private bool isFacingRight = true;

    private Rigidbody2D rb;
    private SpriteRenderer spriteRenderer;
    private PlayerControls controls;

    private Vector2 moveInput;

    private float coyoteCounter;
    private float jumpBufferCounter;

    private bool jumpRequested;
    private bool jumpCutRequested;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();

        controls = new PlayerControls();
    }

    private void OnEnable()
    {
        controls.Gameplay.Enable();
    }

    private void OnDisable()
    {
        controls.Gameplay.Disable();
    }

    private void Update()
    {
        ReadMovementInput();

        UpdateGroundedState();

        UpdateJumpBuffer();

        TryQueueJump();

        CheckJumpRelease();

        UpdateFacingDirection();
    }

    private void FixedUpdate()
    {
        ApplyHorizontalMovement();

        ApplyJump();

        ApplyJumpCut();
    }

    private void ReadMovementInput()
    {
        moveInput = controls.Gameplay.Move.ReadValue<Vector2>();
    }

    private void UpdateGroundedState()
    {
        isGrounded = Physics2D.OverlapCircle(
            groundCheck.position,
            groundCheckRadius,
            groundLayer
        ) != null;

        if (isGrounded && rb.linearVelocityY <= 0.01f)
        {
            coyoteCounter = coyoteTime;
        }
        else
        {
            coyoteCounter = Mathf.Max(
                coyoteCounter - Time.deltaTime,
                0f
            );
        }
    }

    private void UpdateJumpBuffer()
    {
        if (controls.Gameplay.Jump.WasPressedThisFrame())
        {
            jumpBufferCounter = jumpBufferTime;
        }
        else
        {
            jumpBufferCounter = Mathf.Max(
                jumpBufferCounter - Time.deltaTime,
                0f
            );
        }
    }

    private void TryQueueJump()
    {
        if (jumpBufferCounter > 0f && coyoteCounter > 0f)
        {
            jumpRequested = true;

            jumpBufferCounter = 0f;
            coyoteCounter = 0f;
        }
    }

    private void CheckJumpRelease()
    {
        if (controls.Gameplay.Jump.WasReleasedThisFrame())
        {
            jumpCutRequested = true;
        }
    }

    private void ApplyHorizontalMovement()
    {
        float targetSpeed = moveInput.x * moveSpeed;

        float accelerationRate;

        if (Mathf.Abs(targetSpeed) > 0.01f)
        {
            accelerationRate = acceleration;
        }
        else
        {
            accelerationRate = deceleration;
        }

        rb.linearVelocityX = Mathf.MoveTowards(
            rb.linearVelocityX,
            targetSpeed,
            accelerationRate * Time.fixedDeltaTime
        );
    }

    private void ApplyJump()
    {
        if (!jumpRequested)
        {
            return;
        }

        rb.linearVelocityY = jumpVelocity;

        jumpRequested = false;
    }

    private void ApplyJumpCut()
    {
        if (!jumpCutRequested)
        {
            return;
        }

        if (rb.linearVelocityY > 0f)
        {
            rb.linearVelocityY *= jumpCutMultiplier;
        }

        jumpCutRequested = false;
    }

    private void UpdateFacingDirection()
    {
        if (moveInput.x > 0.01f)
        {
            isFacingRight = true;
        }
        else if (moveInput.x < -0.01f)
        {
            isFacingRight = false;
        }

        spriteRenderer.flipX = !isFacingRight;
    }

    private void OnDrawGizmosSelected()
    {
        if (groundCheck == null)
        {
            return;
        }

        Gizmos.DrawWireSphere(
            groundCheck.position,
            groundCheckRadius
        );
    }
}
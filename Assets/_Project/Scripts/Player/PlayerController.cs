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

    [Header("Wall Check")]
    [SerializeField] private Transform wallCheckLeft;
    [SerializeField] private Transform wallCheckRight;
    [SerializeField] private float wallCheckRadius = 0.12f;

    [Header("Wall Slide")]
    [SerializeField] private float wallSlideSpeed = 2.5f;

    [Header("Wall Jump")]
    [SerializeField] private float wallJumpHorizontalVelocity = 8f;
    [SerializeField] private float wallJumpVerticalVelocity = 12f;
    [SerializeField] private float wallJumpControlLockTime = 0.12f;

    [Header("Runtime Debug")]
    [SerializeField] private bool isGrounded;
    [SerializeField] private bool isTouchingWallLeft;
    [SerializeField] private bool isTouchingWallRight;
    [SerializeField] private bool isWallSliding;
    [SerializeField] private bool isFacingRight = true;

    private Rigidbody2D rb;
    private SpriteRenderer spriteRenderer;
    private PlayerControls controls;

    private Vector2 moveInput;

    private float coyoteCounter;
    private float jumpBufferCounter;
    private float wallJumpControlLockCounter;

    private bool groundJumpRequested;
    private bool wallJumpRequested;
    private bool jumpCutRequested;

    private int wallJumpDirection;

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
        UpdateWallState();

        UpdateJumpBuffer();
        TryQueueJump();

        CheckJumpRelease();

        UpdateFacingDirection();
    }

    private void FixedUpdate()
    {
        ApplyQueuedJump();

        UpdateWallJumpControlLock();

        ApplyHorizontalMovement();
        ApplyWallSlide();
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

    private void UpdateWallState()
    {
        isTouchingWallLeft = Physics2D.OverlapCircle(
            wallCheckLeft.position,
            wallCheckRadius,
            groundLayer
        ) != null;

        isTouchingWallRight = Physics2D.OverlapCircle(
            wallCheckRight.position,
            wallCheckRadius,
            groundLayer
        ) != null;

        bool pressingIntoLeftWall =
            isTouchingWallLeft &&
            moveInput.x < -0.01f;

        bool pressingIntoRightWall =
            isTouchingWallRight &&
            moveInput.x > 0.01f;

        bool pressingIntoWall =
            pressingIntoLeftWall ||
            pressingIntoRightWall;

        isWallSliding =
            !isGrounded &&
            pressingIntoWall &&
            rb.linearVelocityY < 0f;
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
        if (jumpBufferCounter <= 0f)
        {
            return;
        }

        int touchingWallSide = GetTouchingWallSide();

        if (!isGrounded && touchingWallSide != 0)
        {
            wallJumpRequested = true;

            wallJumpDirection = -touchingWallSide;

            jumpBufferCounter = 0f;
            coyoteCounter = 0f;

            return;
        }

        if (coyoteCounter > 0f)
        {
            groundJumpRequested = true;

            jumpBufferCounter = 0f;
            coyoteCounter = 0f;
        }
    }

    private int GetTouchingWallSide()
    {
        if (isTouchingWallLeft && !isTouchingWallRight)
        {
            return -1;
        }

        if (isTouchingWallRight && !isTouchingWallLeft)
        {
            return 1;
        }

        if (isTouchingWallLeft && isTouchingWallRight)
        {
            if (moveInput.x < -0.01f)
            {
                return -1;
            }

            if (moveInput.x > 0.01f)
            {
                return 1;
            }
        }

        return 0;
    }

    private void CheckJumpRelease()
    {
        if (controls.Gameplay.Jump.WasReleasedThisFrame())
        {
            jumpCutRequested = true;
        }
    }

    private void ApplyQueuedJump()
    {
        if (wallJumpRequested)
        {
            ApplyWallJump();

            wallJumpRequested = false;
            groundJumpRequested = false;

            return;
        }

        if (groundJumpRequested)
        {
            rb.linearVelocityY = jumpVelocity;

            groundJumpRequested = false;
        }
    }

    private void ApplyWallJump()
    {
        rb.linearVelocity = new Vector2(
            wallJumpDirection * wallJumpHorizontalVelocity,
            wallJumpVerticalVelocity
        );

        wallJumpControlLockCounter =
            wallJumpControlLockTime;

        isFacingRight =
            wallJumpDirection > 0;

        ApplySpriteFacing();
    }

    private void UpdateWallJumpControlLock()
    {
        if (wallJumpControlLockCounter <= 0f)
        {
            return;
        }

        wallJumpControlLockCounter = Mathf.Max(
            wallJumpControlLockCounter -
            Time.fixedDeltaTime,
            0f
        );
    }

    private void ApplyHorizontalMovement()
    {
        if (wallJumpControlLockCounter > 0f)
        {
            return;
        }

        float targetSpeed =
            moveInput.x * moveSpeed;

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
            accelerationRate *
            Time.fixedDeltaTime
        );
    }

    private void ApplyWallSlide()
    {
        if (!isWallSliding)
        {
            return;
        }

        if (rb.linearVelocityY < -wallSlideSpeed)
        {
            rb.linearVelocityY =
                -wallSlideSpeed;
        }
    }

    private void ApplyJumpCut()
    {
        if (!jumpCutRequested)
        {
            return;
        }

        if (rb.linearVelocityY > 0f)
        {
            rb.linearVelocityY *=
                jumpCutMultiplier;
        }

        jumpCutRequested = false;
    }

    private void UpdateFacingDirection()
    {
        if (wallJumpControlLockCounter > 0f)
        {
            return;
        }

        if (moveInput.x > 0.01f)
        {
            isFacingRight = true;
        }
        else if (moveInput.x < -0.01f)
        {
            isFacingRight = false;
        }

        ApplySpriteFacing();
    }

    private void ApplySpriteFacing()
    {
        spriteRenderer.flipX =
            !isFacingRight;
    }

    private void OnDrawGizmosSelected()
    {
        if (groundCheck != null)
        {
            Gizmos.DrawWireSphere(
                groundCheck.position,
                groundCheckRadius
            );
        }

        if (wallCheckLeft != null)
        {
            Gizmos.DrawWireSphere(
                wallCheckLeft.position,
                wallCheckRadius
            );
        }

        if (wallCheckRight != null)
        {
            Gizmos.DrawWireSphere(
                wallCheckRight.position,
                wallCheckRadius
            );
        }
    }
}
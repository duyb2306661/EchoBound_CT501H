using System.Collections;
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

    [Header("Echo Dash Ability")]
    [SerializeField] private bool dashUnlocked = false;
    [SerializeField] private float dashSpeed = 16f;
    [SerializeField] private float dashDuration = 0.15f;
    [SerializeField] private float dashCooldown = 0.30f;
    [SerializeField] private TrailRenderer dashTrail;

    [Header("Runtime Debug")]
    [SerializeField] private bool isGrounded;
    [SerializeField] private bool isTouchingWallLeft;
    [SerializeField] private bool isTouchingWallRight;
    [SerializeField] private bool isWallSliding;
    [SerializeField] private bool isFacingRight = true;

    [SerializeField] private bool isDashing;
    [SerializeField] private bool airDashAvailable = true;
    [SerializeField] private float dashCooldownCounter;

    private Rigidbody2D rb;
    private SpriteRenderer spriteRenderer;
    private PlayerControls controls;

    private Vector2 moveInput;

    private float coyoteCounter;
    private float jumpBufferCounter;
    private float wallJumpControlLockCounter;

    private float defaultGravityScale;

    private bool groundJumpRequested;
    private bool wallJumpRequested;
    private bool jumpCutRequested;

    private int wallJumpDirection;
    private int dashDirection = 1;

    private Coroutine dashCoroutine;

    public bool DashUnlocked => dashUnlocked;
    public bool IsDashing => isDashing;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();

        controls = new PlayerControls();

        defaultGravityScale = rb.gravityScale;

        if (dashTrail != null)
        {
            dashTrail.emitting = false;
            dashTrail.Clear();
        }
    }

    private void OnEnable()
    {
        controls.Gameplay.Enable();
    }

    private void OnDisable()
    {
        if (controls != null)
        {
            controls.Gameplay.Disable();
        }

        if (rb != null)
        {
            rb.gravityScale = defaultGravityScale;
        }

        if (dashTrail != null)
        {
            dashTrail.emitting = false;
        }

        isDashing = false;
    }

    private void Update()
    {
        ReadMovementInput();

        UpdateGroundedState();
        UpdateWallState();

        UpdateDashCooldown();
        UpdateAirDashAvailability();

        if (TryStartDash())
        {
            return;
        }

        if (isDashing)
        {
            return;
        }

        UpdateJumpBuffer();

        TryQueueJump();

        CheckJumpRelease();

        UpdateFacingDirection();
    }

    private void FixedUpdate()
    {
        if (isDashing)
        {
            return;
        }

        ApplyQueuedJump();

        UpdateWallJumpControlLock();

        ApplyHorizontalMovement();

        ApplyWallSlide();

        ApplyJumpCut();
    }

    private void ReadMovementInput()
    {
        moveInput =
            controls.Gameplay.Move.ReadValue<Vector2>();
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
            !isDashing &&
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

        int touchingWallSide =
            GetTouchingWallSide();

        if (!isGrounded && touchingWallSide != 0)
        {
            wallJumpRequested = true;

            wallJumpDirection =
                -touchingWallSide;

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
        if (isTouchingWallLeft &&
            !isTouchingWallRight)
        {
            return -1;
        }

        if (isTouchingWallRight &&
            !isTouchingWallLeft)
        {
            return 1;
        }

        if (isTouchingWallLeft &&
            isTouchingWallRight)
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
            rb.linearVelocityY =
                jumpVelocity;

            groundJumpRequested = false;
        }
    }

    private void ApplyWallJump()
    {
        rb.linearVelocity = new Vector2(
            wallJumpDirection *
            wallJumpHorizontalVelocity,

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
            accelerationRate =
                acceleration;
        }
        else
        {
            accelerationRate =
                deceleration;
        }

        rb.linearVelocityX =
            Mathf.MoveTowards(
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

        if (rb.linearVelocityY <
            -wallSlideSpeed)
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

    private void UpdateDashCooldown()
    {
        if (dashCooldownCounter <= 0f)
        {
            return;
        }

        dashCooldownCounter = Mathf.Max(
            dashCooldownCounter -
            Time.deltaTime,
            0f
        );
    }

    private void UpdateAirDashAvailability()
    {
        if (isGrounded && !isDashing)
        {
            airDashAvailable = true;
        }
    }

    private bool TryStartDash()
    {
        if (!controls.Gameplay.Dash.WasPressedThisFrame())
        {
            return false;
        }

        if (!CanStartDash())
        {
            return false;
        }

        StartDash();

        return true;
    }

    private bool CanStartDash()
    {
        if (!dashUnlocked)
        {
            return false;
        }

        if (isDashing)
        {
            return false;
        }

        if (dashCooldownCounter > 0f)
        {
            return false;
        }

        if (!isGrounded &&
            !airDashAvailable)
        {
            return false;
        }

        return true;
    }

    private void StartDash()
    {
        dashDirection =
            GetDashDirection();

        if (!isGrounded)
        {
            airDashAvailable = false;
        }

        isDashing = true;
        isWallSliding = false;

        groundJumpRequested = false;
        wallJumpRequested = false;
        jumpCutRequested = false;

        jumpBufferCounter = 0f;
        coyoteCounter = 0f;
        wallJumpControlLockCounter = 0f;

        isFacingRight =
            dashDirection > 0;

        ApplySpriteFacing();

        if (dashCoroutine != null)
        {
            StopCoroutine(dashCoroutine);
        }

        dashCoroutine =
            StartCoroutine(DashRoutine());
    }

    private int GetDashDirection()
    {
        if (moveInput.x > 0.01f)
        {
            return 1;
        }

        if (moveInput.x < -0.01f)
        {
            return -1;
        }

        return isFacingRight ? 1 : -1;
    }

    private IEnumerator DashRoutine()
    {
        rb.gravityScale = 0f;

        rb.linearVelocity = new Vector2(
            dashDirection * dashSpeed,
            0f
        );

        if (dashTrail != null)
        {
            dashTrail.Clear();
            dashTrail.emitting = true;
        }

        yield return new WaitForSeconds(
            dashDuration
        );

        FinishDash();
    }

    private void FinishDash()
    {
        isDashing = false;

        rb.gravityScale =
            defaultGravityScale;

        if (dashTrail != null)
        {
            dashTrail.emitting = false;
        }

        rb.linearVelocity = new Vector2(
            moveInput.x * moveSpeed,
            0f
        );

        dashCooldownCounter =
            dashCooldown;

        dashCoroutine = null;
    }

    public void UnlockDash()
    {
        if (dashUnlocked)
        {
            return;
        }

        dashUnlocked = true;
        airDashAvailable = true;

        Debug.Log(
            "ECHO DASH UNLOCKED"
        );
    }

    public void LockDashForTesting()
    {
        dashUnlocked = false;

        dashCooldownCounter = 0f;
        airDashAvailable = true;

        ForceStopDash();

        Debug.Log(
            "DEBUG: Echo Dash locked."
        );
    }

    private void ForceStopDash()
    {
        if (dashCoroutine != null)
        {
            StopCoroutine(dashCoroutine);
            dashCoroutine = null;
        }

        isDashing = false;

        if (rb != null)
        {
            rb.gravityScale =
                defaultGravityScale;
        }

        if (dashTrail != null)
        {
            dashTrail.emitting = false;
            dashTrail.Clear();
        }
    }

    [ContextMenu("DEBUG - Unlock Echo Dash")]
    private void DebugUnlockDash()
    {
        UnlockDash();
    }

    [ContextMenu("DEBUG - Lock Echo Dash")]
    private void DebugLockDash()
    {
        LockDashForTesting();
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
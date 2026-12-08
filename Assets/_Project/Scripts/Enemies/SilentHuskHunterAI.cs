using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Collider2D))]
[RequireComponent(typeof(SpriteRenderer))]
[RequireComponent(typeof(Health))]
public sealed class SilentHuskHunterAI : MonoBehaviour
{
    public enum HunterState
    {
        Patrol,
        Chase,
        Attack,
        Hurt,
        Incapacitated
    }

    [Header("References")]
    [SerializeField] private PlayerHealth playerTarget;
    [SerializeField] private LayerMask groundLayer;

    [Header("Movement")]
    [SerializeField, Min(0.1f)] private float patrolSpeed = 1.35f;
    [SerializeField, Min(0.1f)] private float chaseSpeed = 2.7f;
    [SerializeField, Min(0.5f)] private float patrolHalfRange = 2.0f;
    [SerializeField, Min(1f)] private float chaseLeashRadius = 5.0f;
    [SerializeField] private bool startFacingRight = true;
    [SerializeField, Tooltip("True only when the unflipped source sheet faces right.")]
    private bool sourceFacesRight = true;
    [SerializeField, Min(0f)] private float turnPauseDuration = 0.14f;

    [Header("Perception")]
    [SerializeField, Min(0.5f)] private float detectionRange = 6.0f;
    [SerializeField, Min(0.1f)] private float detectionVerticalTolerance = 1.25f;
    [SerializeField, Min(0.1f)] private float loseSightDuration = 1.2f;
    [SerializeField, Min(0.05f)] private float attackEnterRange = 1.45f;
    [SerializeField, Min(0.05f)] private float attackVerticalTolerance = 1.0f;

    [Header("Ground & Wall Sensors")]
    [SerializeField, Min(0.02f)] private float forwardFootOffset = 0.24f;
    [SerializeField, Min(0.02f)] private float probeHeight = 0.18f;
    [SerializeField, Min(0.1f)] private float groundProbeLength = 0.60f;
    [SerializeField, Min(0.01f)] private float wallProbeExtra = 0.12f;

    [Header("Hunter Attack")]
    [SerializeField, Min(1)] private int attackDamage = 1;
    [SerializeField, Min(0.05f)] private float attackWindup = 0.28f;
    [SerializeField, Min(0.05f)] private float attackRecovery = 0.55f;
    [SerializeField, Min(0.1f)] private float attackHitOffset = 0.88f;
    [SerializeField, Min(0.1f)] private float attackHitRadius = 0.80f;
    [SerializeField] private Color windupColor = new Color(1f, 0.82f, 0.35f, 1f);

    [Header("Hurt")]
    [SerializeField, Min(0.01f)] private float hurtStun = 0.20f;

    [Header("Runtime State - Inspector")]
    [SerializeField] private HunterState currentState = HunterState.Patrol;
    [SerializeField] private bool facingRight;
    [SerializeField] private bool targetVisible;
    [SerializeField] private bool groundAhead;
    [SerializeField] private bool wallAhead;
    [SerializeField] private int totalAttacks;
    [SerializeField] private int landedAttacks;
    [SerializeField] private float originX;
    [SerializeField] private float distanceToTarget;

    private Rigidbody2D body;
    private Collider2D bodyCollider;
    private SpriteRenderer spriteRenderer;
    private Health health;
    private Health targetHealth;
    private Color baseColor;

    private float turnTimer;
    private float sightTimer;
    private float hurtTimer;
    private float windupTimer;
    private float recoveryTimer;
    private int lastHealth;
    private bool attackResolved;

    public HunterState State => currentState;
    public int TotalAttacks => totalAttacks;
    public int LandedAttacks => landedAttacks;

    private void Awake()
    {
        // All active ArtV5 enemy source frames face right when unflipped.
        sourceFacesRight = true;
        body = GetComponent<Rigidbody2D>();
        bodyCollider = GetComponent<Collider2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        health = GetComponent<Health>();

        if (playerTarget == null)
            playerTarget = FindFirstObjectByType<PlayerHealth>();

        if (playerTarget != null)
            targetHealth = playerTarget.GetComponent<Health>();

        baseColor = spriteRenderer.color;
        originX = body.position.x;
        facingRight = startFacingRight;
        currentState = HunterState.Patrol;
        sightTimer = loseSightDuration;
        lastHealth = health.CurrentHealth;
        ApplyFacing();
    }

    private void OnEnable()
    {
        if (health != null)
        {
            health.HealthChanged += HandleHealthChanged;
            health.Died += HandleIncapacitated;
        }
    }

    private void Start()
    {
        lastHealth = health.CurrentHealth;
    }

    private void OnDisable()
    {
        if (health != null)
        {
            health.HealthChanged -= HandleHealthChanged;
            health.Died -= HandleIncapacitated;
        }

        if (body != null && body.simulated)
            body.linearVelocityX = 0f;
    }

    private void FixedUpdate()
    {
        if (health.IsDead || !body.simulated || !bodyCollider.enabled)
        {
            currentState = HunterState.Incapacitated;
            return;
        }

        targetVisible = CanSeeTarget();
        distanceToTarget = playerTarget == null
            ? 0f
            : Vector2.Distance(body.position, playerTarget.transform.position);

        switch (currentState)
        {
            case HunterState.Patrol:
                TickPatrol();
                break;
            case HunterState.Chase:
                TickChase();
                break;
            case HunterState.Attack:
                TickAttack();
                break;
            case HunterState.Hurt:
                TickHurt();
                break;
            case HunterState.Incapacitated:
                StopMoving();
                break;
        }
    }

    private void TickPatrol()
    {
        if (targetVisible && WithinLeash())
        {
            currentState = HunterState.Chase;
            sightTimer = loseSightDuration;
            StopMoving();
            return;
        }

        if (turnTimer > 0f)
        {
            turnTimer = Mathf.Max(0f, turnTimer - Time.fixedDeltaTime);
            StopMoving();
            return;
        }

        float delta = body.position.x - originX;
        if ((facingRight && delta >= patrolHalfRange) ||
            (!facingRight && delta <= -patrolHalfRange))
        {
            TurnAround();
            return;
        }

        int direction = facingRight ? 1 : -1;
        if (PathIsClear(direction))
            Move(direction * patrolSpeed);
        else
            TurnAround();
    }

    private void TickChase()
    {
        if (!WithinLeash())
        {
            ReturnToPatrol();
            return;
        }

        if (targetVisible)
            sightTimer = loseSightDuration;
        else
            sightTimer -= Time.fixedDeltaTime;

        if (sightTimer <= 0f)
        {
            ReturnToPatrol();
            return;
        }

        if (playerTarget == null)
        {
            ReturnToPatrol();
            return;
        }

        float dx = playerTarget.transform.position.x - body.position.x;
        int direction = dx >= 0f ? 1 : -1;
        SetFacing(direction);

        float dy = Mathf.Abs(playerTarget.transform.position.y - body.position.y);
        if (targetVisible && Mathf.Abs(dx) <= attackEnterRange &&
            dy <= attackVerticalTolerance)
        {
            BeginAttack();
            return;
        }

        if (targetVisible && PathIsClear(direction))
            Move(direction * chaseSpeed);
        else
            StopMoving();
    }

    private void TickAttack()
    {
        StopMoving();

        if (!attackResolved)
        {
            windupTimer -= Time.fixedDeltaTime;
            if (windupTimer <= 0f)
            {
                ResolveAttack();
                attackResolved = true;
                recoveryTimer = attackRecovery;
                spriteRenderer.color = baseColor;
            }
            return;
        }

        recoveryTimer -= Time.fixedDeltaTime;
        if (recoveryTimer <= 0f)
        {
            currentState = targetVisible && WithinLeash()
                ? HunterState.Chase
                : HunterState.Patrol;
        }
    }

    private void TickHurt()
    {
        StopMoving();
        hurtTimer -= Time.fixedDeltaTime;
        if (hurtTimer <= 0f)
        {
            currentState = targetVisible && WithinLeash()
                ? HunterState.Chase
                : HunterState.Patrol;
            sightTimer = loseSightDuration;
        }
    }

    private void BeginAttack()
    {
        currentState = HunterState.Attack;
        attackResolved = false;
        windupTimer = attackWindup;
        totalAttacks++;
        spriteRenderer.color = windupColor;
        StopMoving();
    }

    private void ResolveAttack()
    {
        int direction = facingRight ? 1 : -1;
        Vector2 hitCenter = (Vector2)transform.position +
                            Vector2.right * (direction * attackHitOffset);

        Collider2D[] hits = Physics2D.OverlapCircleAll(hitCenter, attackHitRadius);
        foreach (Collider2D hit in hits)
        {
            PlayerHealth victim = hit.GetComponentInParent<PlayerHealth>();
            if (victim == null || victim != playerTarget)
                continue;

            if (victim.TakeDamage(attackDamage, transform.position))
                landedAttacks++;

            break;
        }
    }

    private void HandleHealthChanged(int current, int maximum)
    {
        if (current > 0 && current < lastHealth &&
            currentState != HunterState.Incapacitated)
        {
            currentState = HunterState.Hurt;
            hurtTimer = hurtStun;
            attackResolved = true;
            spriteRenderer.color = baseColor;
            StopMoving();
        }
        lastHealth = current;
    }

    private void HandleIncapacitated()
    {
        currentState = HunterState.Incapacitated;
        if (body != null && body.simulated)
            body.linearVelocityX = 0f;
    }

    private bool CanSeeTarget()
    {
        if (playerTarget == null || targetHealth == null || targetHealth.IsDead)
            return false;

        Vector2 delta = (Vector2)playerTarget.transform.position - body.position;
        if (Mathf.Abs(delta.y) > detectionVerticalTolerance ||
            delta.magnitude > detectionRange)
            return false;

        RaycastHit2D obstruction = Physics2D.Raycast(
            bodyCollider.bounds.center, delta.normalized,
            delta.magnitude, groundLayer);
        return obstruction.collider == null;
    }

    private bool WithinLeash()
    {
        return Mathf.Abs(body.position.x - originX) <= chaseLeashRadius;
    }

    private bool PathIsClear(int direction)
    {
        Bounds b = bodyCollider.bounds;
        Vector2 under = new Vector2(b.center.x, b.min.y + probeHeight);
        Vector2 ahead = new Vector2(
            b.center.x + direction * (b.extents.x + forwardFootOffset),
            b.min.y + probeHeight);

        bool supported = Physics2D.Raycast(
            under, Vector2.down, groundProbeLength, groundLayer).collider != null;
        groundAhead = Physics2D.Raycast(
            ahead, Vector2.down, groundProbeLength, groundLayer).collider != null;
        wallAhead = Physics2D.Raycast(
            b.center, Vector2.right * direction,
            b.extents.x + wallProbeExtra, groundLayer).collider != null;

        return supported && groundAhead && !wallAhead;
    }

    private void Move(float horizontalSpeed)
    {
        body.linearVelocityX = horizontalSpeed;
    }

    private void StopMoving()
    {
        if (body != null && body.simulated)
            body.linearVelocityX = 0f;
    }

    private void TurnAround()
    {
        facingRight = !facingRight;
        turnTimer = turnPauseDuration;
        ApplyFacing();
        StopMoving();
    }

    private void SetFacing(int direction)
    {
        facingRight = direction > 0;
        ApplyFacing();
    }

    private void ApplyFacing()
    {
        if (spriteRenderer != null)
            spriteRenderer.flipX = SpriteFacingPolicy.ShouldFlip(facingRight, sourceFacesRight);
    }

    private void ReturnToPatrol()
    {
        currentState = HunterState.Patrol;
        spriteRenderer.color = baseColor;
        StopMoving();
    }

    private void OnDrawGizmosSelected()
    {
        Collider2D c = GetComponent<Collider2D>();
        if (c == null)
            return;

        Bounds b = c.bounds;
        int direction = Application.isPlaying
            ? (facingRight ? 1 : -1)
            : (startFacingRight ? 1 : -1);

        Gizmos.color = new Color(0.2f, 0.9f, 0.95f, 0.75f);
        Gizmos.DrawWireSphere(b.center, detectionRange);
        Gizmos.color = new Color(1f, 0.45f, 0.3f, 0.75f);
        Vector3 hit = transform.position + Vector3.right * (direction * attackHitOffset);
        Gizmos.DrawWireSphere(hit, attackHitRadius);
        Gizmos.color = Color.yellow;
        float homeX = Application.isPlaying ? originX : transform.position.x;
        Gizmos.DrawLine(new Vector3(homeX - chaseLeashRadius, b.min.y, 0f),
                        new Vector3(homeX + chaseLeashRadius, b.min.y, 0f));
        Gizmos.color = Color.green;
        Vector3 ahead = new Vector3(
            b.center.x + direction * (b.extents.x + forwardFootOffset),
            b.min.y + probeHeight, 0f);
        Gizmos.DrawLine(ahead, ahead + Vector3.down * groundProbeLength);
    }
}

using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Collider2D))]
[RequireComponent(typeof(Health))]
[RequireComponent(typeof(SpriteRenderer))]
public sealed class SilentHuskCrawlerPatrol : MonoBehaviour
{
    [Header("Patrol Movement")]
    [SerializeField, Min(0.1f)] private float patrolSpeed = 1.6f;
    [SerializeField, Min(0.5f)] private float patrolHalfRange = 2.6f;
    [SerializeField] private bool startFacingRight = true;
    [SerializeField, Tooltip("True only when the unflipped source sheet faces right.")]
    private bool sourceFacesRight;
    [SerializeField, Min(0f)] private float turnDelay = 0.18f;

    [Header("Ground Detection")]
    [SerializeField] private LayerMask groundLayer;
    [SerializeField, Min(0.05f)] private float forwardFootOffset = 0.25f;
    [SerializeField, Min(0.05f)] private float probeHeight = 0.18f;
    [SerializeField, Min(0.1f)] private float groundProbeLength = 0.60f;
    [SerializeField, Min(0.05f)] private float wallProbeExtra = 0.18f;

    [Header("Sensor Stability")]
    [SerializeField] private bool detectEdgesAndWalls = true;
    [SerializeField, Range(1, 10)] private int obstacleConfirmationFrames = 3;
    [SerializeField, Min(0f)] private float sensorGraceAfterTurning = 0.25f;

    [Header("Runtime Inspection - Read During Play")]
    [SerializeField] private bool facingRight;
    [SerializeField] private bool groundUnderBody;
    [SerializeField] private bool groundAhead;
    [SerializeField] private bool wallAhead;
    [SerializeField] private float originX;
    [SerializeField] private int turnCount;
    [SerializeField] private float currentX;
    [SerializeField] private float commandedVelocityX;
    [SerializeField] private float actualVelocityX;
    [SerializeField] private string patrolState;
    [SerializeField] private string lastTurnReason;

    private Rigidbody2D body;
    private Collider2D bodyCollider;
    private SpriteRenderer spriteRenderer;
    private Health health;

    private float turnRemaining;
    private float sensorGraceRemaining;
    private int obstacleFrames;
    private int lostGroundFrames;

    public int TurnCount => turnCount;

    private void Awake()
    {
        // All active ArtV5 enemy source frames face right when unflipped.
        sourceFacesRight = true;
        body = GetComponent<Rigidbody2D>();
        bodyCollider = GetComponent<Collider2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        health = GetComponent<Health>();

        // Day 10 crawler physics: Dynamic body, regular gravity, and velocity patrol.
        // The previous version forced Kinematic + zero gravity in Awake.
        body.bodyType = RigidbodyType2D.Dynamic;
        body.gravityScale = 3f;

        originX = body.position.x;
        currentX = originX;
        facingRight = startFacingRight;
        turnCount = 0;
        turnRemaining = 0f;
        sensorGraceRemaining = sensorGraceAfterTurning;
        obstacleFrames = 0;
        lostGroundFrames = 0;
        commandedVelocityX = 0f;
        lastTurnReason = "None";
        patrolState = "Starting";

        ApplyFacing();
        body.WakeUp();
    }

    private void FixedUpdate()
    {
        currentX = body.position.x;
        actualVelocityX = body.linearVelocityX;

        if (health.IsDead || !body.simulated || !bodyCollider.enabled)
        {
            StopHorizontalMotion("Incapacitated or physics disabled");
            return;
        }

        Bounds bounds = bodyCollider.bounds;
        int direction = facingRight ? 1 : -1;

        Vector2 underBodyOrigin = new Vector2(
            bounds.center.x,
            bounds.min.y + probeHeight
        );

        Vector2 aheadOrigin = new Vector2(
            bounds.center.x + direction * (bounds.extents.x + forwardFootOffset),
            bounds.min.y + probeHeight
        );

        Vector2 wallOrigin = bounds.center;

        groundUnderBody = Physics2D.Raycast(
            underBodyOrigin, Vector2.down, groundProbeLength, groundLayer
        ).collider != null;

        groundAhead = Physics2D.Raycast(
            aheadOrigin, Vector2.down, groundProbeLength, groundLayer
        ).collider != null;

        wallAhead = Physics2D.Raycast(
            wallOrigin,
            Vector2.right * direction,
            bounds.extents.x + wallProbeExtra,
            groundLayer
        ).collider != null;

        if (groundUnderBody)
            lostGroundFrames = 0;
        else
            lostGroundFrames++;

        if (sensorGraceRemaining > 0f)
            sensorGraceRemaining = Mathf.Max(0f, sensorGraceRemaining - Time.fixedDeltaTime);

        if (turnRemaining > 0f)
        {
            turnRemaining = Mathf.Max(0f, turnRemaining - Time.fixedDeltaTime);
            StopHorizontalMotion("Turning pause");
            return;
        }

        float distanceFromOrigin = body.position.x - originX;
        bool reachedLimit = facingRight
            ? distanceFromOrigin >= patrolHalfRange
            : distanceFromOrigin <= -patrolHalfRange;

        if (reachedLimit)
        {
            TurnAround("Patrol range limit");
            return;
        }

        // A few missing raycast frames are tolerated while physics settles.
        if (lostGroundFrames >= 4)
        {
            obstacleFrames = 0;
            StopHorizontalMotion("No supporting ground");
            return;
        }

        if (detectEdgesAndWalls && sensorGraceRemaining <= 0f)
        {
            bool obstacle = !groundAhead || wallAhead;

            if (obstacle)
            {
                obstacleFrames++;
                if (obstacleFrames >= obstacleConfirmationFrames)
                {
                    TurnAround(!groundAhead ? "Ground edge" : "Wall ahead");
                    return;
                }

                StopHorizontalMotion("Checking edge or wall");
                return;
            }
        }

        obstacleFrames = 0;
        commandedVelocityX = direction * patrolSpeed;
        patrolState = facingRight ? "Moving right" : "Moving left";

        body.WakeUp();
        body.linearVelocity = new Vector2(commandedVelocityX, body.linearVelocityY);
    }

    private void StopHorizontalMotion(string status)
    {
        commandedVelocityX = 0f;
        patrolState = status;
        if (body != null && body.simulated)
            body.linearVelocityX = 0f;
    }

    private void TurnAround(string reason)
    {
        facingRight = !facingRight;
        turnRemaining = turnDelay;
        sensorGraceRemaining = sensorGraceAfterTurning;
        obstacleFrames = 0;
        turnCount++;
        lastTurnReason = reason;
        StopHorizontalMotion("Turning: " + reason);
        ApplyFacing();
    }

    private void ApplyFacing()
    {
        if (spriteRenderer != null)
            spriteRenderer.flipX = SpriteFacingPolicy.ShouldFlip(facingRight, sourceFacesRight);
    }

    private void OnDisable()
    {
        if (body != null && body.simulated)
            body.linearVelocityX = 0f;
    }

    private void OnDrawGizmosSelected()
    {
        Collider2D collider = GetComponent<Collider2D>();
        if (collider == null)
            return;

        Bounds bounds = collider.bounds;
        bool right = Application.isPlaying ? facingRight : startFacingRight;
        int direction = right ? 1 : -1;

        Vector3 under = new Vector3(
            bounds.center.x, bounds.min.y + probeHeight, bounds.center.z
        );
        Vector3 ahead = new Vector3(
            bounds.center.x + direction * (bounds.extents.x + forwardFootOffset),
            bounds.min.y + probeHeight, bounds.center.z
        );
        Vector3 wall = bounds.center;

        Gizmos.color = Color.green;
        Gizmos.DrawLine(under, under + Vector3.down * groundProbeLength);

        Gizmos.color = Color.yellow;
        Gizmos.DrawLine(ahead, ahead + Vector3.down * groundProbeLength);

        Gizmos.color = Color.red;
        Gizmos.DrawLine(
            wall,
            wall + Vector3.right * direction * (bounds.extents.x + wallProbeExtra)
        );

        Gizmos.color = new Color(0.2f, 0.9f, 1f, 0.8f);
        float middle = Application.isPlaying ? originX : transform.position.x;
        Gizmos.DrawLine(
            new Vector3(middle - patrolHalfRange, bounds.min.y, 0f),
            new Vector3(middle + patrolHalfRange, bounds.min.y, 0f)
        );
    }
}

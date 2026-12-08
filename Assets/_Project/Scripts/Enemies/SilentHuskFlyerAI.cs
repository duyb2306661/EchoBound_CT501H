using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Collider2D))]
[RequireComponent(typeof(SpriteRenderer))]
[RequireComponent(typeof(Health))]
public sealed class SilentHuskFlyerAI : MonoBehaviour
{
    public enum FlyerState { Patrol, Dive, Return, Hurt, Incapacitated }

    [Header("References")]
    [SerializeField] private PlayerHealth playerTarget;
    [SerializeField] private LayerMask groundLayer;
    [SerializeField, Tooltip("True only when the unflipped source sheet faces right.")]
    private bool sourceFacesRight;

    [Header("Patrol")]
    [SerializeField, Min(0.1f)] private float patrolSpeed = 1.3f;
    [SerializeField, Min(0.3f)] private float patrolHalfRange = 1.1f;
    [SerializeField, Min(0f)] private float hoverAmplitude = 0.12f;
    [SerializeField, Min(0.1f)] private float hoverFrequency = 2.0f;

    [Header("Dive")]
    [SerializeField, Min(0.1f)] private float detectionHorizontalRange = 2.7f;
    [SerializeField, Min(0.1f)] private float detectionVerticalRange = 5.5f;
    [SerializeField, Min(0.1f)] private float diveSpeed = 7.5f;
    [SerializeField, Min(0.1f)] private float maximumDiveDuration = 1.05f;
    [SerializeField, Min(0.1f)] private float contactRadius = 0.72f;
    [SerializeField, Min(1)] private int contactDamage = 1;
    [SerializeField, Min(0.1f)] private float returnSpeed = 3.6f;
    [SerializeField, Min(0f)] private float recoveryAfterReturn = 1.25f;

    [Header("Hurt")]
    [SerializeField, Min(0.05f)] private float hurtStunDuration = 0.20f;
    [SerializeField] private Color diveColor = new Color(1f, .64f, .40f, 1f);
    [SerializeField] private Color hurtColor = new Color(1f, .42f, .42f, 1f);

    [Header("Runtime State")]
    [SerializeField] private FlyerState currentState = FlyerState.Patrol;
    [SerializeField] private int diveCount;
    [SerializeField] private int confirmedHits;
    [SerializeField] private float cooldownRemaining;
    [SerializeField] private bool hasAppliedDiveHit;

    private Rigidbody2D body;
    private SpriteRenderer visual;
    private Health health;
    private Health playerHealth;
    private Vector2 home;
    private Vector2 diveDestination;
    private Color baseColor;
    private float patrolClock;
    private float diveTimer;
    private float hurtTimer;

    public FlyerState State => currentState;
    public int DiveCount => diveCount;
    public int ConfirmedHits => confirmedHits;

    private void Awake()
    {
        // All active ArtV5 enemy source frames face right when unflipped.
        sourceFacesRight = true;
        body = GetComponent<Rigidbody2D>();
        visual = GetComponent<SpriteRenderer>();
        health = GetComponent<Health>();
        if (playerTarget == null)
            playerTarget = FindFirstObjectByType<PlayerHealth>();
        if (playerTarget != null)
            playerHealth = playerTarget.GetComponent<Health>();
        body.bodyType = RigidbodyType2D.Kinematic;
        body.gravityScale = 0f;
        body.linearVelocity = Vector2.zero;
        home = body.position;
        baseColor = visual.color;
    }

    private void OnEnable()
    {
        if (health == null) health = GetComponent<Health>();
        health.HealthChanged += OnHealthChanged;
        health.Died += OnIncapacitated;
    }

    private void OnDisable()
    {
        if (health != null)
        {
            health.HealthChanged -= OnHealthChanged;
            health.Died -= OnIncapacitated;
        }
    }

    private void FixedUpdate()
    {
        if (health.IsDead || !body.simulated)
        {
            currentState = FlyerState.Incapacitated;
            return;
        }
        float dt = Time.fixedDeltaTime;
        cooldownRemaining = Mathf.Max(0f, cooldownRemaining - dt);
        switch (currentState)
        {
            case FlyerState.Patrol: TickPatrol(dt); break;
            case FlyerState.Dive: TickDive(dt); break;
            case FlyerState.Return: TickReturn(dt); break;
            case FlyerState.Hurt: TickHurt(dt); break;
        }
    }

    private Vector2 PatrolPoint()
    {
        float phase = Mathf.PingPong(patrolClock * patrolSpeed, 2f * patrolHalfRange);
        float x = home.x + phase - patrolHalfRange;
        float y = home.y + Mathf.Sin(patrolClock * hoverFrequency) * hoverAmplitude;
        return new Vector2(x, y);
    }

    private void TickPatrol(float dt)
    {
        patrolClock += dt;
        Vector2 point = PatrolPoint();
        body.MovePosition(Vector2.MoveTowards(body.position, point, patrolSpeed * dt));
        visual.flipX = SpriteFacingPolicy.ShouldFlip(point.x >= body.position.x, sourceFacesRight);
        if (cooldownRemaining <= 0f && TargetBelowAndVisible()) BeginDive();
    }

    private bool TargetBelowAndVisible()
    {
        if (playerTarget == null || (playerHealth != null && playerHealth.IsDead)) return false;
        Vector2 target = playerTarget.transform.position;
        Vector2 delta = target - body.position;
        if (Mathf.Abs(delta.x) > detectionHorizontalRange) return false;
        if (delta.y > -0.7f || delta.y < -detectionVerticalRange) return false;
        RaycastHit2D obstruction = Physics2D.Linecast(body.position, target, groundLayer);
        return obstruction.collider == null;
    }

    private void BeginDive()
    {
        currentState = FlyerState.Dive;
        diveTimer = maximumDiveDuration;
        hasAppliedDiveHit = false;
        diveCount++;
        diveDestination = (Vector2)playerTarget.transform.position;
        visual.color = diveColor;
        visual.flipX = SpriteFacingPolicy.ShouldFlip(diveDestination.x >= body.position.x, sourceFacesRight);
    }

    private void TickDive(float dt)
    {
        diveTimer -= dt;
        Vector2 next = Vector2.MoveTowards(body.position, diveDestination, diveSpeed * dt);
        body.MovePosition(next);
        Collider2D[] contacts = Physics2D.OverlapCircleAll(next, contactRadius);
        foreach (Collider2D col in contacts)
        {
            PlayerHealth found = col.GetComponentInParent<PlayerHealth>();
            if (found == null || found != playerTarget) continue;
            if (!hasAppliedDiveHit)
            {
                hasAppliedDiveHit = true;
                if (found.TakeDamage(contactDamage, transform.position)) confirmedHits++;
            }
            currentState = FlyerState.Return;
            visual.color = baseColor;
            return;
        }
        if (diveTimer <= 0f || Vector2.Distance(next, diveDestination) <= 0.12f)
        {
            currentState = FlyerState.Return;
            visual.color = baseColor;
        }
    }

    private void TickReturn(float dt)
    {
        Vector2 next = Vector2.MoveTowards(body.position, home, returnSpeed * dt);
        body.MovePosition(next);
        if (Vector2.Distance(next, home) <= 0.09f)
        {
            currentState = FlyerState.Patrol;
            cooldownRemaining = recoveryAfterReturn;
            visual.color = baseColor;
        }
    }

    private void TickHurt(float dt)
    {
        hurtTimer -= dt;
        if (hurtTimer <= 0f)
        {
            currentState = FlyerState.Return;
            visual.color = baseColor;
        }
    }

    private void OnHealthChanged(int current, int maximum)
    {
        if (current <= 0 || health.IsDead) return;
        currentState = FlyerState.Hurt;
        hurtTimer = hurtStunDuration;
        visual.color = hurtColor;
    }

    private void OnIncapacitated()
    {
        currentState = FlyerState.Incapacitated;
        StartCoroutine(SettleSilhouetteOnGround());
    }

    private IEnumerator SettleSilhouetteOnGround()
    {
        yield return null;
        RaycastHit2D hit = Physics2D.Raycast(transform.position, Vector2.down, 16f, groundLayer);
        if (hit.collider == null) yield break;
        float halfHeight = Mathf.Max(0.08f, visual.bounds.extents.y);
        Vector3 pos = transform.position;
        pos.y = hit.point.y + halfHeight;
        transform.position = pos;
    }

}

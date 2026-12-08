using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Collider2D))]
[RequireComponent(typeof(SpriteRenderer))]
[RequireComponent(typeof(Health))]
public sealed class SilentHuskSpitterAI : MonoBehaviour
{
    public enum SpitterState { Idle, Aim, Shoot, Cooldown, Hurt, Incapacitated }

    [Header("References")]
    [SerializeField] private PlayerHealth playerTarget;
    [SerializeField] private Transform muzzle;
    [SerializeField] private RootSplinterProjectile projectilePrefab;
    [SerializeField] private LayerMask groundLayer;
    [SerializeField, Tooltip("True only when the unflipped source sheet faces right.")]
    private bool sourceFacesRight;

    [Header("Perception")]
    [SerializeField, Min(0.5f)] private float detectionRange = 6.5f;
    [SerializeField, Min(0.5f)] private float verticalTolerance = 2.2f;

    [Header("Attack Timing")]
    [SerializeField, Min(0.1f)] private float aimDuration = 0.65f;
    [SerializeField, Min(0.1f)] private float cooldownDuration = 1.6f;
    [SerializeField, Min(0.05f)] private float hurtStunDuration = 0.20f;
    [SerializeField] private Color telegraphColor = new Color(1f, .76f, .30f, 1f);

    [Header("Runtime State")]
    [SerializeField] private SpitterState currentState = SpitterState.Idle;
    [SerializeField] private int firedCount;
    [SerializeField] private float stateTimer;
    [SerializeField] private bool targetVisible;

    private Rigidbody2D body;
    private SpriteRenderer visual;
    private Health health;
    private Health targetHealth;
    private Color baseColor;
    private Vector2 lockedAimPoint;

    public SpitterState State => currentState;
    public int FiredCount => firedCount;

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
            targetHealth = playerTarget.GetComponent<Health>();
        baseColor = visual.color;
        if (muzzle == null)
            Debug.LogWarning("SilentHuskSpitterAI: assign Muzzle transform.", this);
        if (projectilePrefab == null)
            Debug.LogWarning("SilentHuskSpitterAI: assign RootSplinterProjectile prefab.", this);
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
        if (body != null && body.simulated)
            body.linearVelocityX = 0f;
    }

    private void FixedUpdate()
    {
        if (health.IsDead || !body.simulated)
        {
            currentState = SpitterState.Incapacitated;
            return;
        }
        body.linearVelocityX = 0f;
        float dt = Time.fixedDeltaTime;
        targetVisible = CanAimAtPlayer();
        switch (currentState)
        {
            case SpitterState.Idle:
                if (targetVisible) BeginAim();
                break;
            case SpitterState.Aim:
                if (!targetVisible)
                {
                    EnterCooldown();
                    break;
                }
                stateTimer -= dt;
                if (stateTimer <= 0f)
                {
                    currentState = SpitterState.Shoot;
                    Fire();
                    EnterCooldown();
                }
                break;
            case SpitterState.Cooldown:
                stateTimer -= dt;
                if (stateTimer <= 0f)
                    currentState = SpitterState.Idle;
                break;
            case SpitterState.Hurt:
                stateTimer -= dt;
                if (stateTimer <= 0f)
                    EnterCooldown();
                break;
        }
    }

    private bool CanAimAtPlayer()
    {
        if (playerTarget == null || (targetHealth != null && targetHealth.IsDead))
            return false;
        Vector2 from = muzzle != null ? muzzle.position : transform.position;
        Vector2 target = playerTarget.transform.position;
        Vector2 delta = target - from;
        if (Mathf.Abs(delta.x) > detectionRange || Mathf.Abs(delta.y) > verticalTolerance)
            return false;
        return Physics2D.Linecast(from, target, groundLayer).collider == null;
    }

    private void BeginAim()
    {
        currentState = SpitterState.Aim;
        stateTimer = aimDuration;
        visual.color = telegraphColor;
        bool facingRight = playerTarget.transform.position.x >= transform.position.x;
        visual.flipX = SpriteFacingPolicy.ShouldFlip(facingRight, sourceFacesRight);
        if (muzzle != null)
        {
            Vector3 offset = muzzle.localPosition;
            offset.x = Mathf.Abs(offset.x) * (facingRight ? 1f : -1f);
            muzzle.localPosition = offset;
        }
        lockedAimPoint = playerTarget.transform.position;
    }

    private void Fire()
    {
        if (muzzle == null || projectilePrefab == null) return;
        RootSplinterProjectile projectile = Instantiate(
            projectilePrefab, muzzle.position, Quaternion.identity);
        Vector2 direction = lockedAimPoint - (Vector2)muzzle.position;
        projectile.Launch(direction);
        firedCount++;
    }

    private void EnterCooldown()
    {
        currentState = SpitterState.Cooldown;
        stateTimer = cooldownDuration;
        visual.color = baseColor;
    }

    private void OnHealthChanged(int current, int maximum)
    {
        if (current <= 0 || health.IsDead) return;
        currentState = SpitterState.Hurt;
        stateTimer = hurtStunDuration;
        visual.color = new Color(1f, .48f, .48f, baseColor.a);
    }

    private void OnIncapacitated()
    {
        currentState = SpitterState.Incapacitated;
        visual.color = baseColor;
    }

}

using System;
using UnityEngine;

public enum BossState
{
    Intro,
    Idle,
    Attack,
    Hurt,
    Incapacitated
}

[DisallowMultipleComponent]
[RequireComponent(typeof(BossHealth))]
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(SpriteRenderer))]
public sealed class BossController : MonoBehaviour
{
    [Header("Encounter References")]
    [SerializeField] private BossHealth bossHealth;
    [SerializeField] private PlayerController player;

    [Header("Arena Limits / World X")]
    [SerializeField] private float leftBoundaryX = 142.5f;
    [SerializeField] private float rightBoundaryX = 162f;

    [Header("Combat Timing")]
    [SerializeField, Min(0.1f)] private float introSeconds = 0.8f;
    [SerializeField, Min(0.01f)] private float hurtSeconds = 0.20f;
    [SerializeField, Min(0.01f)] private float strikeWindupSeconds = 0.55f;
    [SerializeField, Min(0f)] private float strikeRecoverySeconds = 0.65f;

    [Header("Basic Strike")]
    [SerializeField, Min(0f)] private float walkSpeed = 2.2f;
    [SerializeField, Min(0.1f)] private float attackDistance = 1.65f;
    [SerializeField, Min(0.1f)] private float strikeDistance = 1.85f;
    [SerializeField, Min(0.1f)] private float strikeHeightTolerance = 1.45f;
    [SerializeField, Min(1)] private int strikeDamage = 1;

    [Header("Runtime State")]
    [SerializeField] private BossState currentState = BossState.Intro;
    [SerializeField] private bool encounterActive;
    [SerializeField] private int phase = 1;

    public BossState CurrentState => currentState;
    public bool EncounterActive => encounterActive;
    public int Phase => phase;
    public event Action<BossState> StateChanged;
    public event Action<int> PhaseChanged;
    public event Action Defeated;

    private Rigidbody2D body;
    private SpriteRenderer visuals;
    private Collider2D physicalCollider;
    private RigidbodyType2D originalBodyType;
    private bool originalColliderEnabled;
    private bool originalColliderTrigger;
    private Vector3 startPosition;
    private Quaternion startRotation;
    private Color normalColor;
    private float stateSeconds;
    private int previousHealth;
    private bool strikeApplied;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        visuals = GetComponent<SpriteRenderer>();
        physicalCollider = GetComponent<Collider2D>();
        if (bossHealth == null) bossHealth = GetComponent<BossHealth>();
        if (player == null) player = FindFirstObjectByType<PlayerController>();

        startPosition = transform.position;
        startRotation = transform.rotation;
        normalColor = visuals.color;
        originalBodyType = body.bodyType;
        if (physicalCollider != null)
        {
            originalColliderEnabled = physicalCollider.enabled;
            originalColliderTrigger = physicalCollider.isTrigger;
        }
        previousHealth = bossHealth.MaxHealth;
    }

    private void OnEnable()
    {
        if (bossHealth == null) bossHealth = GetComponent<BossHealth>();
        bossHealth.HealthChanged += HandleHealthChanged;
        bossHealth.Incapacitated += HandleIncapacitated;
    }

    private void OnDisable()
    {
        if (bossHealth == null) return;
        bossHealth.HealthChanged -= HandleHealthChanged;
        bossHealth.Incapacitated -= HandleIncapacitated;
    }

    private void Start()
    {
        ResetEncounter();
    }

    private void Update()
    {
        if (!encounterActive || currentState == BossState.Incapacitated) return;
        stateSeconds += Time.deltaTime;

        switch (currentState)
        {
            case BossState.Intro:
                if (stateSeconds >= introSeconds)
                    ChangeState(BossState.Idle);
                break;

            case BossState.Idle:
                if (IsPlayerWithin(attackDistance, strikeHeightTolerance))
                    ChangeState(BossState.Attack);
                break;

            case BossState.Attack:
                if (!strikeApplied && stateSeconds >= strikeWindupSeconds)
                {
                    strikeApplied = true;
                    PerformStrike();
                }
                if (stateSeconds >= strikeWindupSeconds + strikeRecoverySeconds)
                    ChangeState(BossState.Idle);
                break;

            case BossState.Hurt:
                if (stateSeconds >= hurtSeconds)
                    ChangeState(BossState.Idle);
                break;
        }

        if (player != null)
            visuals.flipX = player.transform.position.x < transform.position.x;
    }

    private void FixedUpdate()
    {
        if (body == null || body.bodyType != RigidbodyType2D.Dynamic) return;

        float horizontal = 0f;
        if (encounterActive && currentState == BossState.Idle && player != null)
        {
            float delta = player.transform.position.x - transform.position.x;
            if (Mathf.Abs(delta) > attackDistance * 0.82f)
            {
                float dir = Mathf.Sign(delta);
                float nextX = transform.position.x + dir * walkSpeed * Time.fixedDeltaTime;
                if (nextX >= leftBoundaryX && nextX <= rightBoundaryX)
                    horizontal = dir * walkSpeed;
            }
        }
        body.linearVelocityX = horizontal;
    }

    public void ActivateEncounter()
    {
        if (encounterActive || bossHealth.IsIncapacitated) return;
        encounterActive = true;
        ChangeState(BossState.Intro);
    }

    public void ResetEncounter()
    {
        encounterActive = false;
        phase = 1;
        body.bodyType = originalBodyType;
        transform.SetPositionAndRotation(startPosition, startRotation);
        body.linearVelocity = Vector2.zero;
        if (physicalCollider != null)
        {
            physicalCollider.enabled = originalColliderEnabled;
            physicalCollider.isTrigger = originalColliderTrigger;
        }
        bossHealth.RestoreForEncounter();
        previousHealth = bossHealth.MaxHealth;
        visuals.color = normalColor;
        ChangeState(BossState.Intro);
        PhaseChanged?.Invoke(1);
    }

    private bool IsPlayerWithin(float horizontal, float vertical)
    {
        return player != null &&
            Mathf.Abs(player.transform.position.x - transform.position.x) <= horizontal &&
            Mathf.Abs(player.transform.position.y - transform.position.y) <= vertical;
    }

    private void PerformStrike()
    {
        if (!IsPlayerWithin(strikeDistance, strikeHeightTolerance)) return;
        PlayerHealth target = player.GetComponent<PlayerHealth>();
        if (target != null)
            target.TakeDamage(strikeDamage, transform.position);
    }

    private void HandleHealthChanged(int current, int maximum)
    {
        if (phase == 1 && maximum > 0 && current > 0 && current * 2 <= maximum)
        {
            phase = 2;
            PhaseChanged?.Invoke(2);
        }
        if (current < previousHealth && current > 0 && encounterActive)
            ChangeState(BossState.Hurt);
        previousHealth = current;
    }

    private void HandleIncapacitated()
    {
        encounterActive = false;
        body.linearVelocity = Vector2.zero;
        body.bodyType = RigidbodyType2D.Static;
        if (physicalCollider != null) physicalCollider.isTrigger = true;
        transform.rotation = startRotation * Quaternion.Euler(0f, 0f, -72f);
        ChangeState(BossState.Incapacitated);
        Defeated?.Invoke();
    }

    private void ChangeState(BossState next)
    {
        currentState = next;
        stateSeconds = 0f;
        strikeApplied = false;
        if (visuals != null)
        {
            switch (next)
            {
                case BossState.Hurt:
                    visuals.color = new Color(1f, 0.55f, 0.48f, normalColor.a);
                    break;
                case BossState.Attack:
                    visuals.color = new Color(1f, 0.77f, 0.48f, normalColor.a);
                    break;
                case BossState.Incapacitated:
                    visuals.color = new Color(normalColor.r * 0.60f,
                        normalColor.g * 0.70f, normalColor.b * 0.80f, normalColor.a);
                    break;
                default:
                    visuals.color = normalColor;
                    break;
            }
        }
        StateChanged?.Invoke(next);
    }
}

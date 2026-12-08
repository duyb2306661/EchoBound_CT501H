using System;
using UnityEngine;

public enum BossState
{
    Intro,
    Idle,
    Attack,
    Hurt,
    Incapacitated,
    PhaseTransition,
    GuardReturn,
    ComboPause
}

public enum BellKeeperAttackKind
{
    Slash,
    Rush,
    ResonanceWave,
    FallingEcho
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
    [SerializeField] private SpriteRenderer attackTelegraph;
    [SerializeField] private BellKeeperResonanceWave resonanceWavePrefab;
    [SerializeField] private Transform projectileRoot;

    [Header("Arena Limits / World X")]
    [SerializeField] private float leftBoundaryX = 142.5f;
    [SerializeField] private float rightBoundaryX = 162f;

    [Header("State Timings")]
    [SerializeField, Min(0.1f)] private float introSeconds = 0.8f;
    [SerializeField, Min(0.01f)] private float hurtSeconds = 0.20f;
    [SerializeField, Min(0.1f)] private float idleDecisionSeconds = 0.45f;

    [Header("Basic Slash - Phase 1")]
    [SerializeField, Min(0f)] private float walkSpeed = 2.2f;
    [SerializeField, Min(0.1f)] private float attackDistance = 1.65f;
    [SerializeField, Min(0.1f)] private float strikeDistance = 1.85f;
    [SerializeField, Min(0.1f)] private float strikeHeightTolerance = 1.45f;
    [SerializeField, Min(1)] private int strikeDamage = 1;
    [SerializeField, Min(0.01f)] private float strikeWindupSeconds = 0.55f;
    [SerializeField, Min(0f)] private float strikeRecoverySeconds = 0.65f;
    [SerializeField] private Vector2 slashHitboxOffset = new Vector2(0.98f, -0.05f);
    [SerializeField] private Vector2 slashHitboxSize = new Vector2(1.85f, 1.35f);

    [Header("Rush - Phase 1")]
    [SerializeField, Min(0.01f)] private float rushWindupSeconds = 0.48f;
    [SerializeField, Min(0.01f)] private float rushDurationSeconds = 0.27f;
    [SerializeField, Min(0f)] private float rushRecoverySeconds = 0.62f;
    [SerializeField, Min(0f)] private float rushSpeed = 12f;
    [SerializeField, Min(1)] private int rushDamage = 1;
    [SerializeField] private Vector2 rushHitboxSize = new Vector2(1.25f, 1.35f);

    [Header("Resonance Wave - Phase 1")]
    [SerializeField, Min(0.01f)] private float waveWindupSeconds = 0.70f;
    [SerializeField, Min(0f)] private float waveRecoverySeconds = 0.75f;
    [SerializeField, Min(0f)] private float waveSpeed = 7.5f;
    [SerializeField, Min(0.1f)] private float waveLifetime = 1.8f;
    [SerializeField, Min(1)] private int waveDamage = 1;
    [SerializeField] private Vector2 waveSpawnOffset = new Vector2(0.90f, -0.18f);

    [Header("Phase 2 - Canonical Guarding")]
    [SerializeField] private Transform bellDoorGuardAnchor;
    [SerializeField, Min(1f)] private float phaseTwoSpeedMultiplier = 1.20f;
    [SerializeField, Min(0.1f)] private float guardMoveSpeed = 7.5f;
    [SerializeField, Min(0.1f)] private float guardArrivalDistance = 0.22f;
    [SerializeField, Min(0.1f)] private float guardReturnTimeoutSeconds = 3.6f;
    [SerializeField, Min(0.1f)] private float guardPlayerSeparation = 0.75f;
    [SerializeField, Min(0.01f)] private float phaseTwoComboPauseSeconds = 0.24f;

    [Header("Phase 2 - Falling Echo")]
    [SerializeField] private BellKeeperFallingEcho fallingEchoPrefab;
    [SerializeField, Min(1)] private int fallingEchoCount = 2;
    [SerializeField, Min(0.1f)] private float fallingEchoSpacing = 1.45f;
    [SerializeField] private float fallingEchoGroundY = -9.47f;
    [SerializeField, Min(0.5f)] private float fallingEchoStartHeight = 6.0f;
    [SerializeField, Min(0.01f)] private float fallingEchoWindupSeconds = 0.62f;
    [SerializeField, Min(0.01f)] private float fallingEchoWarningSeconds = 0.72f;
    [SerializeField, Min(0.1f)] private float fallingEchoFallSpeed = 14f;
    [SerializeField, Min(1)] private int fallingEchoDamage = 1;
    [SerializeField, Min(0.01f)] private float fallingEchoRecoverySeconds = 0.72f;

    [Header("Target Detection")]
    [SerializeField, Min(0.5f)] private float decisionRange = 12f;
    [SerializeField, Min(0.1f)] private float closeRange = 2.30f;
    [SerializeField, Min(0.1f)] private float middleRange = 7.50f;
    [SerializeField] private LayerMask playerLayer = 1 << 8;

    [Header("Attack Telegraph Colors")]
    [SerializeField] private Color slashWarningColor = new Color(0.96f, 0.70f, 0.42f, 0.52f);
    [SerializeField] private Color rushWarningColor = new Color(0.87f, 0.48f, 0.38f, 0.52f);
    [SerializeField] private Color waveWarningColor = new Color(0.56f, 0.81f, 0.93f, 0.58f);
    [SerializeField] private Color fallingWarningColor = new Color(0.60f, 0.83f, 0.96f, 0.50f);

    [Header("Runtime State")]
    [SerializeField] private BossState currentState = BossState.Intro;
    [SerializeField] private BellKeeperAttackKind currentAttack = BellKeeperAttackKind.Slash;
    [SerializeField] private bool encounterActive;
    [SerializeField] private int phase = 1;

    public BossState CurrentState => currentState;
    public BellKeeperAttackKind CurrentAttack => currentAttack;
    public bool EncounterActive => encounterActive;
    public int Phase => phase;
    public event Action<BossState> StateChanged;
    public event Action<int> PhaseChanged;
    public event Action Defeated;
    public event Action<int> GuardReturned;
    public event Action<BellKeeperAttackKind> AttackExecuted;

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
    private float nextInterruptAt;
    private const float MinimumInterruptInterval = 1.2f;
    private int previousHealth;
    private int attackSequence;
    private int facing = 1;
    private bool actionApplied;
    private bool dashHitApplied;
    private int phaseTwoComboStep;
    private int completedGuardReturns;
    private float guardGoalX;
    private int phaseTwoComboNumber;
    private bool phaseTwoTransitionComplete;
    private Collider2D playerPhysicalCollider;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        visuals = GetComponent<SpriteRenderer>();
        physicalCollider = GetComponent<Collider2D>();
        if (bossHealth == null) bossHealth = GetComponent<BossHealth>();
        if (player == null) player = FindFirstObjectByType<PlayerController>();
        if (player != null) playerPhysicalCollider = player.GetComponent<Collider2D>();
        if (attackTelegraph == null)
        {
            Transform child = transform.Find("BellKeeperAttackTelegraph");
            if (child != null) attackTelegraph = child.GetComponent<SpriteRenderer>();
        }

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
        ShowTelegraph(false);
    }

    private void OnEnable()
    {
        if (bossHealth == null) bossHealth = GetComponent<BossHealth>();
        bossHealth.HealthChanged += HandleHealthChanged;
        bossHealth.Incapacitated += HandleIncapacitated;
    }

    private void OnDisable()
    {
        if (bossHealth != null)
        {
            bossHealth.HealthChanged -= HandleHealthChanged;
            bossHealth.Incapacitated -= HandleIncapacitated;
        }
        ShowTelegraph(false);
    }

    private void Start()
    {
        ResetEncounter();
    }

    private void Update()
    {
        if (!encounterActive || currentState == BossState.Incapacitated) return;
        stateSeconds += Time.deltaTime;
        UpdateFacing();

        switch (currentState)
        {
            case BossState.Intro:
                if (stateSeconds >= introSeconds) ChangeState(BossState.Idle);
                break;
            case BossState.Idle:
                if (stateSeconds >= idleDecisionSeconds &&
                    IsPlayerWithin(decisionRange, strikeHeightTolerance * 1.8f))
                    BeginAttack();
                break;
            case BossState.Attack:
                UpdateAttack();
                break;
            case BossState.Hurt:
                if (stateSeconds >= hurtSeconds)
                {
                    if (phase == 2) BeginGuardReturn();
                    else ChangeState(BossState.Idle);
                }
                break;
            case BossState.PhaseTransition:
                break;
            case BossState.GuardReturn:
                if (Mathf.Abs(transform.position.x - guardGoalX) <= guardArrivalDistance ||
                    stateSeconds >= guardReturnTimeoutSeconds)
                    CompleteGuardReturn();
                break;
            case BossState.ComboPause:
                if (stateSeconds >= phaseTwoComboPauseSeconds)
                    BeginPhaseTwoAttack();
                break;
        }
    }

    private void FixedUpdate()
    {
        if (body == null || body.bodyType != RigidbodyType2D.Dynamic) return;
        float horizontal = 0f;
        if (encounterActive && player != null && currentState == BossState.Idle)
        {
            float dx = player.transform.position.x - transform.position.x;
            if (phase == 1 && Mathf.Abs(dx) > attackDistance * 0.82f)
                horizontal = Mathf.Sign(dx) * walkSpeed;
            else if (phase == 2 && dx > attackDistance * 1.5f &&
                     transform.position.x < Mathf.Min(guardGoalX, rightBoundaryX))
                horizontal = walkSpeed * phaseTwoSpeedMultiplier;
        }
        else if (encounterActive && player != null && currentState == BossState.Hurt)
        {
            float dx = transform.position.x - player.transform.position.x;
            horizontal = (Mathf.Abs(dx) > 0.01f ? Mathf.Sign(dx) : -facing) * walkSpeed * 1.45f;
        }
        else if (encounterActive && currentState == BossState.GuardReturn)
        {
            float remaining = guardGoalX - transform.position.x;
            if (Mathf.Abs(remaining) > guardArrivalDistance)
                horizontal = Mathf.Sign(remaining) * guardMoveSpeed;
        }
        else if (encounterActive && currentState == BossState.Attack &&
                 currentAttack == BellKeeperAttackKind.Rush &&
                 stateSeconds >= CurrentWindup() &&
                 stateSeconds < CurrentWindup() + CurrentActiveTime())
        {
            horizontal = facing * rushSpeed * PhaseSpeed();
            TryDealRushDamage();
        }

        float nextX = transform.position.x + horizontal * Time.fixedDeltaTime;
        if (nextX <= leftBoundaryX || nextX >= rightBoundaryX) horizontal = 0f;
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
        nextInterruptAt = 0f;
        phase = 1;
        attackSequence = 0;
        actionApplied = false;
        dashHitApplied = false;
        phaseTwoComboStep = 0;
        phaseTwoComboNumber = 0;
        completedGuardReturns = 0;
        phaseTwoTransitionComplete = false;
        guardGoalX = Mathf.Clamp(160.2f, leftBoundaryX, rightBoundaryX);
        SetIgnorePlayerCollision(false);
        body.bodyType = originalBodyType;
        transform.SetPositionAndRotation(startPosition, startRotation);
        body.linearVelocity = Vector2.zero;
        if (physicalCollider != null)
        {
            physicalCollider.enabled = originalColliderEnabled;
            physicalCollider.isTrigger = originalColliderTrigger;
        }
        RemoveActiveWaves();
        bossHealth.RestoreForEncounter();
        previousHealth = bossHealth.MaxHealth;
        visuals.color = normalColor;
        ShowTelegraph(false);
        ChangeState(BossState.Intro);
        PhaseChanged?.Invoke(1);
    }

    public void RestoreIncapacitatedForSave()
    {
        encounterActive = false;
        bossHealth.GetComponent<Health>().RestoreSnapshot(bossHealth.MaxHealth, 0, false);
        body.linearVelocity = Vector2.zero;
        body.bodyType = RigidbodyType2D.Static;
        SetIgnorePlayerCollision(false);
        if (physicalCollider != null) physicalCollider.isTrigger = true;
        phaseTwoTransitionComplete = false;
        transform.rotation = startRotation; // Kneeling artwork already encodes the incapacitated pose.
        RemoveActiveWaves();
        ChangeState(BossState.Incapacitated);
    }

    public void CompletePhaseTwoTransition()
    {
        if (!encounterActive || phase != 2 ||
            currentState != BossState.PhaseTransition) return;
        phaseTwoTransitionComplete = true;
        BeginGuardReturn();
    }

    private float PhaseSpeed() => phase == 2 ? phaseTwoSpeedMultiplier : 1f;

    private void BeginGuardReturn()
    {
        if (phase != 2 || !phaseTwoTransitionComplete) return;
        float anchor = bellDoorGuardAnchor != null
            ? bellDoorGuardAnchor.position.x : 160.2f;
        float target = anchor;
        if (player != null)
            target = Mathf.Max(target, player.transform.position.x + guardPlayerSeparation);
        guardGoalX = Mathf.Clamp(target, leftBoundaryX + 0.2f, rightBoundaryX - 0.05f);
        SetIgnorePlayerCollision(true);
        ChangeState(BossState.GuardReturn);
    }

    private void CompleteGuardReturn()
    {
        SetIgnorePlayerCollision(false);
        body.linearVelocityX = 0f;
        completedGuardReturns++;
        GuardReturned?.Invoke(completedGuardReturns);
        ChangeState(BossState.Idle);
    }

    private void SetIgnorePlayerCollision(bool ignore)
    {
        if (physicalCollider != null && playerPhysicalCollider != null)
            Physics2D.IgnoreCollision(physicalCollider, playerPhysicalCollider, ignore);
    }

    private void BeginPhaseTwoAttack()
    {
        if (player == null || phase != 2) return;
        currentAttack = phaseTwoComboStep switch
        {
            0 => BellKeeperAttackKind.Rush,
            1 => BellKeeperAttackKind.Slash,
            _ => BellKeeperAttackKind.FallingEcho
        };
        facing = player.transform.position.x < transform.position.x ? -1 : 1;
        visuals.flipX = facing < 0;
        ChangeState(BossState.Attack);
        ShowAttackTelegraph();
    }

    private void BeginAttack()
    {
        if (phase == 2)
        {
            BeginPhaseTwoAttack();
            return;
        }
        float distance = Mathf.Abs(player.transform.position.x - transform.position.x);
        if (distance <= Mathf.Max(closeRange, strikeDistance))
            currentAttack = attackSequence % 3 == 2
                ? BellKeeperAttackKind.ResonanceWave : BellKeeperAttackKind.Slash;
        else if (distance <= middleRange)
            currentAttack = attackSequence % 3 == 2
                ? BellKeeperAttackKind.ResonanceWave : BellKeeperAttackKind.Rush;
        else
            currentAttack = BellKeeperAttackKind.ResonanceWave;

        attackSequence++;
        facing = player.transform.position.x < transform.position.x ? -1 : 1;
        visuals.flipX = facing < 0;
        ChangeState(BossState.Attack);
        ShowAttackTelegraph();
    }

    private void UpdateAttack()
    {
        float windup = CurrentWindup();
        float active = CurrentActiveTime();
        float recovery = CurrentRecovery();
        if (!actionApplied && stateSeconds >= windup)
        {
            actionApplied = true;
            ShowTelegraph(false);
            switch (currentAttack)
            {
                case BellKeeperAttackKind.Slash:
                    TryDealSlashDamage();
                    break;
                case BellKeeperAttackKind.ResonanceWave:
                    SpawnResonanceWave();
                    break;
                case BellKeeperAttackKind.FallingEcho:
                    SpawnFallingEchoes();
                    break;
            }
            AttackExecuted?.Invoke(currentAttack);
        }
        if (stateSeconds >= windup + active + recovery)
        {
            if (phase == 2)
            {
                phaseTwoComboStep++;
                if (phaseTwoComboStep < 3) ChangeState(BossState.ComboPause);
                else
                {
                    phaseTwoComboStep = 0;
                    phaseTwoComboNumber++;
                    BeginGuardReturn();
                }
            }
            else ChangeState(BossState.Idle);
        }
    }

    private float CurrentWindup()
    {
        float raw = currentAttack switch
        {
            BellKeeperAttackKind.Slash => strikeWindupSeconds,
            BellKeeperAttackKind.Rush => rushWindupSeconds,
            BellKeeperAttackKind.FallingEcho => fallingEchoWindupSeconds,
            _ => waveWindupSeconds
        };
        return raw / PhaseSpeed();
    }

    private float CurrentActiveTime()
    {
        return currentAttack == BellKeeperAttackKind.Rush
            ? rushDurationSeconds / PhaseSpeed() : 0f;
    }

    private float CurrentRecovery()
    {
        float raw = currentAttack switch
        {
            BellKeeperAttackKind.Slash => strikeRecoverySeconds,
            BellKeeperAttackKind.Rush => rushRecoverySeconds,
            BellKeeperAttackKind.FallingEcho => fallingEchoRecoverySeconds,
            _ => waveRecoverySeconds
        };
        return raw / PhaseSpeed();
    }

    private void TryDealSlashDamage()
    {
        Vector2 center = (Vector2)transform.position +
                         new Vector2(facing * slashHitboxOffset.x, slashHitboxOffset.y);
        Collider2D[] hits = Physics2D.OverlapBoxAll(center, slashHitboxSize, 0f, playerLayer);
        foreach (Collider2D hit in hits)
        {
            PlayerHealth target = hit.GetComponentInParent<PlayerHealth>();
            if (target == null) continue;
            target.TakeDamage(strikeDamage, transform.position);
            return;
        }
    }

    private void TryDealRushDamage()
    {
        if (dashHitApplied) return;
        Collider2D[] hits = Physics2D.OverlapBoxAll(transform.position,
            rushHitboxSize, 0f, playerLayer);
        foreach (Collider2D hit in hits)
        {
            PlayerHealth target = hit.GetComponentInParent<PlayerHealth>();
            if (target == null) continue;
            target.TakeDamage(rushDamage, transform.position);
            dashHitApplied = true;
            return;
        }
    }

    private void SpawnResonanceWave()
    {
        if (resonanceWavePrefab == null)
        {
            Debug.LogError("BellKeeperResonanceWave prefab reference is missing.", this);
            return;
        }
        Vector3 spawn = transform.position +
            new Vector3(facing * waveSpawnOffset.x, waveSpawnOffset.y, 0f);
        BellKeeperResonanceWave wave = Instantiate(
            resonanceWavePrefab, spawn, Quaternion.identity, projectileRoot);
        wave.Initialize(facing, waveSpeed, waveDamage, waveLifetime,
            leftBoundaryX, rightBoundaryX);
    }

    private void SpawnFallingEchoes()
    {
        if (fallingEchoPrefab == null)
        {
            Debug.LogError("BellKeeperFallingEcho prefab reference needs assignment.", this);
            return;
        }
        if (player == null) return;
        float baseX = player.transform.position.x;
        float startX = baseX - (fallingEchoCount - 1) * fallingEchoSpacing * 0.5f;
        for (int i = 0; i < fallingEchoCount; i++)
        {
            float x = Mathf.Clamp(startX + i * fallingEchoSpacing,
                leftBoundaryX + 0.45f, rightBoundaryX - 0.45f);
            BellKeeperFallingEcho shard = Instantiate(fallingEchoPrefab,
                new Vector3(x, fallingEchoGroundY + fallingEchoStartHeight, 0f),
                Quaternion.identity, projectileRoot);
            shard.Initialize(fallingEchoGroundY, fallingEchoWarningSeconds,
                fallingEchoFallSpeed * PhaseSpeed(), fallingEchoDamage);
        }
    }

    private void RemoveActiveWaves()
    {
        if (projectileRoot == null) return;
        for (int i = projectileRoot.childCount - 1; i >= 0; i--)
        {
            Transform child = projectileRoot.GetChild(i);
            if (child.GetComponent<BellKeeperResonanceWave>() != null ||
                child.GetComponent<BellKeeperFallingEcho>() != null)
            {
                foreach (Collider2D collider in child.GetComponentsInChildren<Collider2D>())
                    collider.enabled = false;
                Destroy(child.gameObject);
            }
        }
    }

    private void UpdateFacing()
    {
        if (player == null || currentState == BossState.Attack ||
            currentState == BossState.PhaseTransition) return;
        facing = player.transform.position.x < transform.position.x ? -1 : 1;
        visuals.flipX = facing < 0;
    }

    private bool IsPlayerWithin(float horizontal, float vertical)
    {
        return player != null &&
            Mathf.Abs(player.transform.position.x - transform.position.x) <= horizontal &&
            Mathf.Abs(player.transform.position.y - transform.position.y) <= vertical;
    }

    private void ShowAttackTelegraph()
    {
        if (attackTelegraph == null) return;
        float worldWidth;
        float worldHeight;
        float centerOffset;
        Color color;
        switch (currentAttack)
        {
            case BellKeeperAttackKind.Slash:
                worldWidth = slashHitboxSize.x;
                worldHeight = slashHitboxSize.y;
                centerOffset = slashHitboxOffset.x;
                color = slashWarningColor;
                break;
            case BellKeeperAttackKind.FallingEcho:
                worldWidth = 1.4f;
                worldHeight = 0.35f;
                centerOffset = 0f;
                color = fallingWarningColor;
                break;
            case BellKeeperAttackKind.Rush:
                worldWidth = 4.0f;
                worldHeight = 0.55f;
                centerOffset = 2.0f;
                color = rushWarningColor;
                break;
            default:
                worldWidth = 1.0f;
                worldHeight = 1.0f;
                centerOffset = waveSpawnOffset.x;
                color = waveWarningColor;
                break;
        }
        float sx = Mathf.Max(0.001f, Mathf.Abs(transform.lossyScale.x));
        float sy = Mathf.Max(0.001f, Mathf.Abs(transform.lossyScale.y));
        Transform tr = attackTelegraph.transform;
        tr.localPosition = new Vector3(facing * centerOffset / sx,
            currentAttack == BellKeeperAttackKind.Slash ? slashHitboxOffset.y / sy :
            currentAttack == BellKeeperAttackKind.ResonanceWave ? waveSpawnOffset.y / sy :
            currentAttack == BellKeeperAttackKind.FallingEcho ? -0.7f / sy : -0.2f / sy, -0.05f);
        tr.localScale = new Vector3(worldWidth / sx, worldHeight / sy, 1f);
        attackTelegraph.color = color;
        ShowTelegraph(true);
    }

    private void ShowTelegraph(bool visible)
    {
        if (attackTelegraph != null) attackTelegraph.enabled = visible;
    }

    private void HandleHealthChanged(int current, int maximum)
    {
        if (encounterActive && phase == 1 && maximum > 0 && current > 0 &&
            current * 2 <= maximum)
        {
            previousHealth = current;
            phase = 2;
            phaseTwoComboStep = 0;
            phaseTwoTransitionComplete = false;
            body.linearVelocityX = 0f;
            RemoveActiveWaves();
            ChangeState(BossState.PhaseTransition);
            PhaseChanged?.Invoke(2);
            return;
        }
        // Damage is always applied. Only interrupt a neutral decision state,
        // never restart Hurt or cancel a committed attack on every hit.
        if (current < previousHealth && current > 0 && encounterActive &&
            Time.time >= nextInterruptAt &&
            (currentState == BossState.Idle || currentState == BossState.ComboPause))
        {
            nextInterruptAt = Time.time + MinimumInterruptInterval;
            if (phase == 2) phaseTwoComboStep = 0;
            ChangeState(BossState.Hurt);
        }
        previousHealth = current;
    }

    private void HandleIncapacitated()
    {
        encounterActive = false;
        body.linearVelocity = Vector2.zero;
        body.bodyType = RigidbodyType2D.Static;
        SetIgnorePlayerCollision(false);
        if (physicalCollider != null) physicalCollider.isTrigger = true;
        phaseTwoTransitionComplete = false;
        transform.rotation = startRotation; // Kneeling artwork already encodes the incapacitated pose.
        RemoveActiveWaves();
        ChangeState(BossState.Incapacitated);
        Defeated?.Invoke();
    }

    private void ChangeState(BossState next)
    {
        currentState = next;
        stateSeconds = 0f;
        actionApplied = false;
        dashHitApplied = false;
        if (next != BossState.Attack) ShowTelegraph(false);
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
                case BossState.PhaseTransition:
                    visuals.color = new Color(0.68f, 0.80f, 0.94f, normalColor.a);
                    break;
                case BossState.GuardReturn:
                    visuals.color = new Color(0.69f, 0.66f, 0.79f, normalColor.a);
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

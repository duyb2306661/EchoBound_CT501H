using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public class PlayerCombat : MonoBehaviour
{
    [Header("Attack")]
    [SerializeField]
    private Transform attackPoint;

    [SerializeField]
    private float attackPointDistance = 0.75f;

    [SerializeField]
    private float attackRadius = 0.65f;

    [SerializeField]
    private int attackDamage = 1;

    [SerializeField]
    private float attackCooldown = 0.35f;

    [SerializeField]
    private LayerMask enemyLayer;

    [Header("Animation Integration")]
    [SerializeField]
    private Animator animator;

    [SerializeField]
    private bool useAnimationEvent = false;

    [SerializeField]
    private string attackTriggerName = "Attack";

    [Header("Runtime Debug")]
    [SerializeField]
    private bool attackReady;

    [SerializeField]
    private float attackCooldownCounter;

    [SerializeField]
    private int lastHitCount;

    private SpriteRenderer spriteRenderer;
    private PlayerController playerController;
    private PlayerControls controls;

    private int attackTriggerHash;

    private void Awake()
    {
        spriteRenderer =
            GetComponent<SpriteRenderer>();

        playerController =
            GetComponent<PlayerController>();

        controls =
            new PlayerControls();

        attackTriggerHash =
            Animator.StringToHash(
                attackTriggerName
            );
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
    }

    private void Update()
    {
        UpdateAttackCooldown();

        UpdateAttackPointDirection();

        attackReady = CanAttack();

        if (
            controls.Gameplay.Attack
                .WasPressedThisFrame()
        )
        {
            TryAttack();
        }
    }

    private void UpdateAttackCooldown()
    {
        if (attackCooldownCounter <= 0f)
        {
            attackCooldownCounter = 0f;
            return;
        }

        attackCooldownCounter =
            Mathf.Max(
                attackCooldownCounter -
                Time.deltaTime,
                0f
            );
    }

    private bool CanAttack()
    {
        if (attackCooldownCounter > 0f)
        {
            return false;
        }

        if (
            playerController != null &&
            playerController.IsDashing
        )
        {
            return false;
        }

        return true;
    }

    private void TryAttack()
    {
        if (!CanAttack())
        {
            return;
        }

        attackCooldownCounter =
            attackCooldown;

        if (animator != null)
        {
            animator.SetTrigger(
                attackTriggerHash
            );
        }

        if (!useAnimationEvent)
        {
            PerformAttackHit();
        }
    }

    public void PerformAttackHit()
    {
        if (attackPoint == null)
        {
            Debug.LogWarning(
                "PlayerCombat: AttackPoint is not assigned.",
                this
            );

            return;
        }

        Collider2D[] hitColliders =
            Physics2D.OverlapCircleAll(
                attackPoint.position,
                attackRadius,
                enemyLayer
            );

        HashSet<Health> damagedTargets =
            new HashSet<Health>();

        int successfulHits = 0;

        foreach (
            Collider2D hitCollider
            in hitColliders
        )
        {
            Health targetHealth =
                hitCollider
                    .GetComponentInParent<Health>();

            if (targetHealth == null)
            {
                continue;
            }

            if (targetHealth.IsDead)
            {
                continue;
            }

            if (
                !damagedTargets.Add(
                    targetHealth
                )
            )
            {
                continue;
            }

            bool damaged =
                targetHealth.TakeDamage(
                    attackDamage
                );

            if (damaged)
            {
                successfulHits++;
            }
        }

        lastHitCount =
            successfulHits;

        Debug.Log(
            $"Player attack hit " +
            $"{successfulHits} target(s).",
            this
        );
    }

    private void UpdateAttackPointDirection()
    {
        if (attackPoint == null)
        {
            return;
        }

        Vector3 localPosition =
            attackPoint.localPosition;

        if (spriteRenderer.flipX)
        {
            localPosition.x =
                -attackPointDistance;
        }
        else
        {
            localPosition.x =
                attackPointDistance;
        }

        attackPoint.localPosition =
            localPosition;
    }

    private void OnDrawGizmosSelected()
    {
        if (attackPoint == null)
        {
            return;
        }

        Gizmos.DrawWireSphere(
            attackPoint.position,
            attackRadius
        );
    }
}
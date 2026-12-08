using System.Collections;
using UnityEngine;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
using UnityEngine.InputSystem;
#endif

[RequireComponent(typeof(Health))]
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(SpriteRenderer))]
public class PlayerHealth : MonoBehaviour
{
    [Header("Invulnerability")]
    [SerializeField]
    private float invulnerabilityDuration = 0.70f;

    [SerializeField]
    private float flashInterval = 0.08f;

    [SerializeField, Range(0f, 1f)]
    private float invulnerableAlpha = 0.35f;

    [Header("Hit Reaction")]
    [SerializeField]
    private float knockbackHorizontal = 7f;

    [SerializeField]
    private float knockbackVertical = 7f;

    [SerializeField]
    private float hitStunDuration = 0.12f;

    [Header("References")]
    [SerializeField]
    private PlayerController playerController;

    [SerializeField]
    private PlayerCombat playerCombat;

    [Header("Runtime Debug")]
    [SerializeField]
    private bool isInvulnerable;

    private Health health;
    private Rigidbody2D rb;
    private SpriteRenderer spriteRenderer;

    private Color normalColor;

    private Coroutine damageFeedbackCoroutine;

    public bool IsInvulnerable =>
        isInvulnerable;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    // Temporary F8 toggle; instance-only, not serialized or saved.
    public bool DebugGodMode { get; private set; }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null || !keyboard.f8Key.wasPressedThisFrame || health == null || health.IsDead)
            return;

        DebugGodMode = !DebugGodMode;
        if (DebugGodMode) health.HealFull();
        Debug.Log(DebugGodMode ? "[TEST] God mode ON (F8 to disable)" :
            "[TEST] God mode OFF", this);
    }
#endif

    private void Awake()
    {
        health = GetComponent<Health>();
        rb = GetComponent<Rigidbody2D>();
        spriteRenderer =
            GetComponent<SpriteRenderer>();

        normalColor =
            spriteRenderer.color;

        if (playerController == null)
        {
            playerController =
                GetComponent<PlayerController>();
        }

        if (playerCombat == null)
        {
            playerCombat =
                GetComponent<PlayerCombat>();
        }
    }

    public bool TakeDamage(
        int amount,
        Vector2 damageSourcePosition
    )
    {
        if (health.IsDead)
        {
            return false;
        }

        if (isInvulnerable)
        {
            return false;
        }

        bool damaged =
            health.TakeDamage(amount);

        if (!damaged)
        {
            return false;
        }

        if (health.IsDead)
        {
            return true;
        }

        ApplyKnockback(
            damageSourcePosition
        );

        if (damageFeedbackCoroutine != null)
        {
            StopCoroutine(
                damageFeedbackCoroutine
            );
        }

        damageFeedbackCoroutine =
            StartCoroutine(
                DamageFeedbackRoutine()
            );

        return true;
    }

    private void ApplyKnockback(
        Vector2 sourcePosition
    )
    {
        float horizontalDirection =
            transform.position.x >=
            sourcePosition.x
                ? 1f
                : -1f;

        if (
            Mathf.Abs(
                transform.position.x -
                sourcePosition.x
            ) < 0.01f
        )
        {
            horizontalDirection =
                spriteRenderer.flipX
                    ? 1f
                    : -1f;
        }

        if (playerController != null)
        {
            playerController.enabled =
                false;
        }

        if (playerCombat != null)
        {
            playerCombat.enabled =
                false;
        }

        rb.linearVelocity =
            new Vector2(
                horizontalDirection *
                knockbackHorizontal,

                knockbackVertical
            );
    }

    private IEnumerator
        DamageFeedbackRoutine()
    {
        isInvulnerable = true;

        float elapsed = 0f;
        float flashTimer = 0f;

        bool controlsRestored = false;
        bool faded = false;

        while (
            elapsed <
            invulnerabilityDuration
        )
        {
            elapsed += Time.deltaTime;
            flashTimer += Time.deltaTime;

            if (
                !controlsRestored &&
                elapsed >=
                hitStunDuration
            )
            {
                RestorePlayerControl();

                controlsRestored = true;
            }

            if (
                flashTimer >=
                flashInterval
            )
            {
                flashTimer = 0f;
                faded = !faded;

                SetSpriteAlpha(
                    faded
                        ? invulnerableAlpha
                        : normalColor.a
                );
            }

            yield return null;
        }

        if (
            !controlsRestored &&
            !health.IsDead
        )
        {
            RestorePlayerControl();
        }

        spriteRenderer.color =
            normalColor;

        isInvulnerable = false;

        damageFeedbackCoroutine = null;
    }

    private void RestorePlayerControl()
    {
        if (health.IsDead)
        {
            return;
        }

        if (playerController != null)
        {
            playerController.enabled =
                true;
        }

        if (playerCombat != null)
        {
            playerCombat.enabled =
                true;
        }
    }

    private void SetSpriteAlpha(
        float alpha
    )
    {
        Color color =
            spriteRenderer.color;

        color.a = alpha;

        spriteRenderer.color =
            color;
    }

    public void ResetDamageState()
    {
        if (damageFeedbackCoroutine != null)
        {
            StopCoroutine(
                damageFeedbackCoroutine
            );

            damageFeedbackCoroutine =
                null;
        }

        isInvulnerable = false;

        if (spriteRenderer != null)
        {
            spriteRenderer.color =
                normalColor;
        }
    }

    [ContextMenu("DEBUG - Take 1 Damage")]
    private void DebugTakeOneDamage()
    {
        Vector2 fakeSource =
            (Vector2)transform.position +
            Vector2.left;

        TakeDamage(
            1,
            fakeSource
        );
    }
}
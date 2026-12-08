using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Health))]
[RequireComponent(typeof(Rigidbody2D))]
public class PlayerRespawn : MonoBehaviour
{
    [Header("Player References")]
    [SerializeField]
    private PlayerController playerController;

    [SerializeField]
    private PlayerCombat playerCombat;

    [SerializeField]
    private PlayerHealth playerHealth;

    [SerializeField]
    private Collider2D playerCollider;

    [Header("Screen Fade")]
    [SerializeField]
    private CanvasGroup fadeCanvasGroup;

    [SerializeField]
    private float deathDelay = 0.35f;

    [SerializeField]
    private float fadeDuration = 0.25f;

    [Header("Runtime Debug")]
    [SerializeField]
    private Vector3 currentRespawnPosition;

    [SerializeField]
    private bool isRespawning;

    private Health health;
    private Rigidbody2D rb;

    public Vector3 CurrentRespawnPosition =>
        currentRespawnPosition;

    public bool IsRespawning =>
        isRespawning;

    private void Awake()
    {
        health = GetComponent<Health>();
        rb = GetComponent<Rigidbody2D>();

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

        if (playerHealth == null)
        {
            playerHealth =
                GetComponent<PlayerHealth>();
        }

        if (playerCollider == null)
        {
            playerCollider =
                GetComponent<Collider2D>();
        }

        currentRespawnPosition =
            transform.position;

        if (fadeCanvasGroup != null)
        {
            fadeCanvasGroup.alpha = 0f;
            fadeCanvasGroup.interactable =
                false;
            fadeCanvasGroup.blocksRaycasts =
                false;
        }
    }

    private void OnEnable()
    {
        if (health == null)
        {
            health =
                GetComponent<Health>();
        }

        health.Died += HandleDeath;
    }

    private void OnDisable()
    {
        if (health != null)
        {
            health.Died -= HandleDeath;
        }
    }

    public void RecoverOutOfBounds()
    {
        if (!isRespawning) HandleDeath();
    }

    private void HandleDeath()
    {
        if (isRespawning)
        {
            return;
        }

        StartCoroutine(
            RespawnRoutine()
        );
    }

    private IEnumerator RespawnRoutine()
    {
        isRespawning = true;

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

        if (playerHealth != null)
        {
            playerHealth.ResetDamageState();
        }

        if (playerCollider != null)
        {
            playerCollider.enabled =
                false;
        }

        rb.linearVelocity =
            Vector2.zero;

        rb.simulated = false;

        yield return new WaitForSecondsRealtime(
            deathDelay
        );

        yield return FadeTo(
            1f
        );

        transform.position =
            currentRespawnPosition;

        health.ResetHealth();

        rb.simulated = true;
        rb.linearVelocity =
            Vector2.zero;

        if (playerCollider != null)
        {
            playerCollider.enabled =
                true;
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

        yield return null;

        yield return FadeTo(
            0f
        );

        isRespawning = false;
    }

    private IEnumerator FadeTo(
        float targetAlpha
    )
    {
        if (fadeCanvasGroup == null)
        {
            yield break;
        }

        float startAlpha =
            fadeCanvasGroup.alpha;

        float elapsed = 0f;

        while (elapsed < fadeDuration)
        {
            elapsed +=
                Time.unscaledDeltaTime;

            float t =
                fadeDuration <= 0f
                    ? 1f
                    : Mathf.Clamp01(
                        elapsed /
                        fadeDuration
                    );

            fadeCanvasGroup.alpha =
                Mathf.Lerp(
                    startAlpha,
                    targetAlpha,
                    t
                );

            yield return null;
        }

        fadeCanvasGroup.alpha =
            targetAlpha;
    }

    public void SetCheckpoint(
        Vector3 newRespawnPosition
    )
    {
        currentRespawnPosition =
            newRespawnPosition;

        Debug.Log(
            $"Checkpoint updated: " +
            $"{currentRespawnPosition}",
            this
        );
    }

    [ContextMenu("DEBUG - Respawn At Current Checkpoint")]
    private void DebugRespawn()
    {
        if (!isRespawning)
        {
            StartCoroutine(
                DebugRespawnRoutine()
            );
        }
    }

    private IEnumerator
        DebugRespawnRoutine()
    {
        isRespawning = true;

        yield return FadeTo(1f);

        transform.position =
            currentRespawnPosition;

        health.ResetHealth();

        rb.linearVelocity =
            Vector2.zero;

        if (playerHealth != null)
        {
            playerHealth.ResetDamageState();
        }

        yield return FadeTo(0f);

        isRespawning = false;
    }
}
using System.Collections;
using UnityEngine;
using UnityEngine.Events;

[RequireComponent(typeof(Health))]
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Collider2D))]
[RequireComponent(typeof(SpriteRenderer))]
public sealed class SilentHuskIncapacitation : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private SilentHuskCrawlerPatrol patrol;
    [SerializeField] private EnemyContactDamage contactDamage;

    [Header("Damage Feedback")]
    [SerializeField, Min(0.01f)] private float hurtFlashDuration = 0.12f;
    [SerializeField] private Color hurtFlashColor = new Color(1f, 0.46f, 0.46f, 1f);

    [Header("Incapacitated Appearance")]
    [SerializeField, Range(0.2f, 1f)] private float bodyHeightRatio = 0.38f;
    [SerializeField, Range(0.1f, 1f)] private float fadedAlpha = 0.72f;
    [SerializeField] private UnityEvent onIncapacitated;

    [Header("Runtime Inspection")]
    [SerializeField] private bool incapacitated;

    private Health health;
    private Rigidbody2D body;
    private Collider2D bodyCollider;
    private SpriteRenderer spriteRenderer;
    private Color normalColor;
    private Coroutine flashRoutine;

    public bool IsIncapacitated => incapacitated;

    private void Awake()
    {
        health = GetComponent<Health>();
        body = GetComponent<Rigidbody2D>();
        bodyCollider = GetComponent<Collider2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        normalColor = spriteRenderer.color;

        if (patrol == null)
            patrol = GetComponent<SilentHuskCrawlerPatrol>();
        if (contactDamage == null)
            contactDamage = GetComponent<EnemyContactDamage>();
    }

    private void OnEnable()
    {
        health.HealthChanged += HandleHealthChanged;
        health.Died += HandleIncapacitation;
    }

    private void OnDisable()
    {
        if (health == null) return;
        health.HealthChanged -= HandleHealthChanged;
        health.Died -= HandleIncapacitation;
    }

    private void HandleHealthChanged(int current, int maximum)
    {
        if (incapacitated || current <= 0)
            return;
        if (flashRoutine != null)
            StopCoroutine(flashRoutine);
        flashRoutine = StartCoroutine(FlashAfterHit());
    }

    private IEnumerator FlashAfterHit()
    {
        spriteRenderer.color = hurtFlashColor;
        yield return new WaitForSeconds(hurtFlashDuration);
        if (!incapacitated)
            spriteRenderer.color = normalColor;
        flashRoutine = null;
    }

    private void HandleIncapacitation()
    {
        ApplyIncapacitation(true);
    }

    public void RestoreIncapacitated()
    {
        if (incapacitated) return;
        health.RestoreSnapshot(health.MaxHealth, 0, false);
        ApplyIncapacitation(false);
    }

    private void ApplyIncapacitation(bool notify)
    {
        if (incapacitated)
            return;
        incapacitated = true;

        if (flashRoutine != null)
        {
            StopCoroutine(flashRoutine);
            flashRoutine = null;
        }
        if (patrol != null)
            patrol.enabled = false;
        if (contactDamage != null)
            contactDamage.enabled = false;

        float previousHeight = bodyCollider.bounds.size.y;
        body.linearVelocity = Vector2.zero;
        body.simulated = false;
        bodyCollider.enabled = false;

        Vector3 scale = transform.localScale;
        transform.localScale = new Vector3(
            scale.x, scale.y * bodyHeightRatio, scale.z);
        // Keep the collapsed silhouette near its original standing base.
        transform.position += Vector3.down * previousHeight * (1f - bodyHeightRatio) * 0.5f;

        Color fallenColor = normalColor;
        fallenColor.a = fadedAlpha;
        spriteRenderer.color = fallenColor;

        if (notify)
        {
            onIncapacitated?.Invoke();
            Debug.Log($"Silent Husk incapacitated: {gameObject.name}", this);
        }
    }
}

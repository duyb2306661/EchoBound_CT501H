using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(BoxCollider2D))]
[RequireComponent(typeof(SpriteRenderer))]
public sealed class BellKeeperFallingEcho : MonoBehaviour
{
    [Header("Visual References")]
    [SerializeField] private SpriteRenderer landingWarning;

    [Header("Runtime State")]
    [SerializeField] private bool initialized;
    [SerializeField] private bool falling;

    private Rigidbody2D body;
    private BoxCollider2D hitbox;
    private SpriteRenderer shardVisual;
    private float groundY;
    private float warningRemaining;
    private float fallSpeed;
    private int damage;
    private bool consumed;
    private float lifetimeAfterFall;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        hitbox = GetComponent<BoxCollider2D>();
        shardVisual = GetComponent<SpriteRenderer>();
        body.bodyType = RigidbodyType2D.Kinematic;
        body.gravityScale = 0f;
        hitbox.isTrigger = true;
        hitbox.enabled = false;
        shardVisual.enabled = false;
        if (landingWarning != null) landingWarning.enabled = false;
    }

    public void Initialize(float targetGroundY, float warningSeconds,
        float speed, int damageAmount)
    {
        groundY = targetGroundY;
        warningRemaining = Mathf.Max(0.1f, warningSeconds);
        fallSpeed = Mathf.Max(0.1f, speed);
        damage = Mathf.Max(1, damageAmount);
        initialized = true;
        falling = false;
        consumed = false;
        if (landingWarning != null)
        {
            landingWarning.enabled = true;
            UpdateLandingWarningPosition();
        }
    }

    private void FixedUpdate()
    {
        if (!initialized || consumed) return;
        if (!falling)
        {
            warningRemaining -= Time.fixedDeltaTime;
            UpdateLandingWarningPosition();
            if (warningRemaining > 0f) return;
            falling = true;
            lifetimeAfterFall = 2f;
            shardVisual.enabled = true;
            hitbox.enabled = true;
            if (landingWarning != null) landingWarning.enabled = false;
        }

        lifetimeAfterFall -= Time.fixedDeltaTime;
        if (lifetimeAfterFall <= 0f || body.position.y <= groundY + 0.58f)
        {
            Consume();
            return;
        }
        float step = fallSpeed * Time.fixedDeltaTime;
        body.MovePosition(body.position + Vector2.down * step);
    }

    private void UpdateLandingWarningPosition()
    {
        if (landingWarning == null) return;
        landingWarning.transform.position = new Vector3(
            transform.position.x, groundY + 0.10f, transform.position.z - 0.02f);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!initialized || !falling || consumed) return;
        PlayerHealth target = other.GetComponentInParent<PlayerHealth>();
        if (target == null) return;
        target.TakeDamage(damage, transform.position);
        Consume();
    }

    private void Consume()
    {
        if (consumed) return;
        consumed = true;
        hitbox.enabled = false;
        if (landingWarning != null) landingWarning.enabled = false;
        Destroy(gameObject);
    }
}

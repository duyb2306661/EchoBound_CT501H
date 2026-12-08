using UnityEngine;

[DefaultExecutionOrder(1000)]
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Collider2D))]
public sealed class RootSplinterProjectile : MonoBehaviour
{
    [Header("Projectile")]
    [SerializeField, Min(0.1f)] private float speed = 7f;
    [SerializeField, Min(0.1f)] private float lifetime = 3.0f;
    [SerializeField, Min(1)] private int damage = 1;
    [SerializeField] private LayerMask groundLayer;

    private Rigidbody2D body;
    private Vector2 direction = Vector2.right;
    private bool launched;
    private bool impactResolved;
    private SpriteRenderer projectileRenderer;
    private static Sprite splinterSprite;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        body.bodyType = RigidbodyType2D.Kinematic;
        body.gravityScale = 0f;
        projectileRenderer = GetComponent<SpriteRenderer>();
        if (splinterSprite == null) splinterSprite = Resources.Load<Sprite>("EchoBoundOriginalFix/splinter");
        ApplyProjectileArt();
    }

    public void Launch(Vector2 travelDirection)
    {
        direction = travelDirection.sqrMagnitude < 0.0001f
            ? Vector2.right : travelDirection.normalized;
        launched = true;
        Destroy(gameObject, lifetime);
    }

    // Runs after the legacy art director so a projectile cannot be replaced
    // by the pickup's three-fragment icon during its periodic scan.
    private void LateUpdate() { ApplyProjectileArt(); }

    private void ApplyProjectileArt()
    {
        if (projectileRenderer == null || splinterSprite == null) return;
        projectileRenderer.sprite = splinterSprite;
        projectileRenderer.enabled = true;
        projectileRenderer.forceRenderingOff = false;
        projectileRenderer.color = Color.white;
        projectileRenderer.drawMode = SpriteDrawMode.Sliced;
        Vector3 scale = transform.lossyScale;
        const float height = 0.18f;
        projectileRenderer.size = new Vector2(height * splinterSprite.bounds.size.x /
            Mathf.Max(0.01f, splinterSprite.bounds.size.y) / Mathf.Max(0.001f, Mathf.Abs(scale.x)),
            height / Mathf.Max(0.001f, Mathf.Abs(scale.y)));
    }

    private void FixedUpdate()
    {
        if (!launched || impactResolved) return;
        body.MovePosition(body.position + direction * (speed * Time.fixedDeltaTime));
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (impactResolved) return;
        PlayerHealth player = other.GetComponentInParent<PlayerHealth>();
        if (player != null)
        {
            impactResolved = true;
            player.TakeDamage(damage, transform.position);
            Destroy(gameObject);
            return;
        }
        int layerBit = 1 << other.gameObject.layer;
        if ((groundLayer.value & layerBit) != 0)
        {
            impactResolved = true;
            Destroy(gameObject);
        }
    }
}

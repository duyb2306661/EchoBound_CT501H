using UnityEngine;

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

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        body.bodyType = RigidbodyType2D.Kinematic;
        body.gravityScale = 0f;
    }

    public void Launch(Vector2 travelDirection)
    {
        direction = travelDirection.sqrMagnitude < 0.0001f
            ? Vector2.right : travelDirection.normalized;
        launched = true;
        Destroy(gameObject, lifetime);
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

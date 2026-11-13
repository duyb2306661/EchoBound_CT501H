using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(BoxCollider2D))]
public sealed class BellKeeperResonanceWave : MonoBehaviour
{
    private Rigidbody2D body;
    private Collider2D hitbox;
    private int direction;
    private float speed;
    private int damage;
    private float remainingLifetime;
    private float leftBound;
    private float rightBound;
    private bool initialized;
    private bool consumed;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        hitbox = GetComponent<Collider2D>();
        body.bodyType = RigidbodyType2D.Kinematic;
        body.gravityScale = 0f;
        hitbox.isTrigger = true;
    }

    public void Initialize(int travelDirection, float moveSpeed, int hitDamage,
        float lifetime, float minimumX, float maximumX)
    {
        direction = travelDirection < 0 ? -1 : 1;
        speed = Mathf.Max(0f, moveSpeed);
        damage = Mathf.Max(1, hitDamage);
        remainingLifetime = Mathf.Max(0.05f, lifetime);
        leftBound = minimumX;
        rightBound = maximumX;
        initialized = true;
        SpriteRenderer sprite = GetComponent<SpriteRenderer>();
        if (sprite != null) sprite.flipX = direction < 0;
    }

    private void FixedUpdate()
    {
        if (!initialized || consumed) return;
        remainingLifetime -= Time.fixedDeltaTime;
        if (remainingLifetime <= 0f ||
            body.position.x <= leftBound || body.position.x >= rightBound)
        {
            Consume();
            return;
        }
        body.MovePosition(body.position + Vector2.right *
            (direction * speed * Time.fixedDeltaTime));
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!initialized || consumed) return;
        PlayerHealth player = other.GetComponentInParent<PlayerHealth>();
        if (player == null) return;
        player.TakeDamage(damage, transform.position);
        Consume();
    }

    private void Consume()
    {
        if (consumed) return;
        consumed = true;
        if (hitbox != null) hitbox.enabled = false;
        Destroy(gameObject);
    }
}

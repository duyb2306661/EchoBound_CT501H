using UnityEngine;

public class EnemyContactDamage : MonoBehaviour
{
    [Header("Contact Damage")]
    [SerializeField, Min(1)]
    private int contactDamage = 1;

    private void OnCollisionStay2D(
        Collision2D collision
    )
    {
        PlayerHealth playerHealth =
            collision.gameObject
                .GetComponentInParent<PlayerHealth>();

        if (playerHealth == null)
        {
            return;
        }

        playerHealth.TakeDamage(
            contactDamage,
            transform.position
        );
    }
}
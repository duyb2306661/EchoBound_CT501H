using UnityEngine;

public class Health : MonoBehaviour
{
    [Header("Health")]
    [SerializeField, Min(1)]
    private int maxHealth = 3;

    [SerializeField]
    private bool destroyOnDeath = true;

    [SerializeField]
    private bool logDamage = true;

    [Header("Runtime Debug")]
    [SerializeField]
    private int currentHealth;

    [SerializeField]
    private bool isDead;

    public int CurrentHealth => currentHealth;
    public int MaxHealth => maxHealth;
    public bool IsDead => isDead;

    private void Awake()
    {
        ResetHealth();
    }

    public bool TakeDamage(int amount)
    {
        if (isDead)
        {
            return false;
        }

        if (amount <= 0)
        {
            return false;
        }

        currentHealth = Mathf.Max(
            currentHealth - amount,
            0
        );

        if (logDamage)
        {
            Debug.Log(
                $"{gameObject.name} took {amount} damage. " +
                $"HP: {currentHealth}/{maxHealth}",
                this
            );
        }

        if (currentHealth <= 0)
        {
            Die();
        }

        return true;
    }

    public void Heal(int amount)
    {
        if (isDead)
        {
            return;
        }

        if (amount <= 0)
        {
            return;
        }

        currentHealth = Mathf.Min(
            currentHealth + amount,
            maxHealth
        );

        if (logDamage)
        {
            Debug.Log(
                $"{gameObject.name} healed {amount}. " +
                $"HP: {currentHealth}/{maxHealth}",
                this
            );
        }
    }

    public void ResetHealth()
    {
        currentHealth = maxHealth;
        isDead = false;
    }

    private void Die()
    {
        if (isDead)
        {
            return;
        }

        isDead = true;

        Debug.Log(
            $"{gameObject.name} died.",
            this
        );

        if (destroyOnDeath)
        {
            Destroy(gameObject);
        }
    }
}
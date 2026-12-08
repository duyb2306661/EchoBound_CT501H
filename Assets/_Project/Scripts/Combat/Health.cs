using System;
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

    public event Action<int, int> HealthChanged;
    public event Action Died;

    private void Awake()
    {
        ResetHealth();
    }

    public bool TakeDamage(int amount)
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        // Temporary player-only testing aid. Never compiled into release builds.
        if (TryGetComponent<PlayerHealth>(out var playerHealth) && playerHealth.DebugGodMode)
            return false;
#endif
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

        HealthChanged?.Invoke(
            currentHealth,
            maxHealth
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

        HealthChanged?.Invoke(
            currentHealth,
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

    public void HealFull()
    {
        if (isDead)
        {
            return;
        }

        currentHealth = maxHealth;

        HealthChanged?.Invoke(
            currentHealth,
            maxHealth
        );

        if (logDamage)
        {
            Debug.Log(
                $"{gameObject.name} restored to full health. " +
                $"HP: {currentHealth}/{maxHealth}",
                this
            );
        }
    }

    public void IncreaseMaxHealth(
        int amount,
        bool healToFull = true
    )
    {
        if (amount <= 0)
        {
            return;
        }

        maxHealth += amount;

        if (healToFull)
        {
            currentHealth = maxHealth;
        }
        else
        {
            currentHealth = Mathf.Min(
                currentHealth + amount,
                maxHealth
            );
        }

        HealthChanged?.Invoke(
            currentHealth,
            maxHealth
        );
    }

    public void ResetHealth()
    {
        currentHealth = maxHealth;
        isDead = false;

        HealthChanged?.Invoke(
            currentHealth,
            maxHealth
        );
    }

    public void RestoreSnapshot(int savedMaxHealth, int savedHealth, bool notify = true)
    {
        maxHealth = Mathf.Max(1, savedMaxHealth);
        currentHealth = Mathf.Clamp(savedHealth, 0, maxHealth);
        isDead = currentHealth == 0;
        if (notify) HealthChanged?.Invoke(currentHealth, maxHealth);
    }

    private void Die()
    {
        if (isDead)
        {
            return;
        }

        isDead = true;

        Debug.Log(
            $"{gameObject.name} reached 0 HP.",
            this
        );

        Died?.Invoke();

        if (destroyOnDeath)
        {
            Destroy(gameObject);
        }
    }
}
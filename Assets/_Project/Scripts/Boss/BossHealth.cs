using System;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Health))]
public sealed class BossHealth : MonoBehaviour
{
    private Health health;

    private Health HealthComponent
    {
        get
        {
            if (health == null) health = GetComponent<Health>();
            return health;
        }
    }

    public int CurrentHealth => HealthComponent.CurrentHealth;
    public int MaxHealth => HealthComponent.MaxHealth;
    public bool IsIncapacitated => HealthComponent.IsDead;

    public event Action<int, int> HealthChanged;
    public event Action Incapacitated;

    private void Awake()
    {
        health = GetComponent<Health>();
    }

    private void OnEnable()
    {
        if (health == null) health = GetComponent<Health>();
        health.HealthChanged += RelayHealth;
        health.Died += RelayIncapacitation;
    }

    private void OnDisable()
    {
        if (health == null) return;
        health.HealthChanged -= RelayHealth;
        health.Died -= RelayIncapacitation;
    }

    private void RelayHealth(int current, int maximum)
    {
        HealthChanged?.Invoke(current, maximum);
    }

    private void RelayIncapacitation()
    {
        Incapacitated?.Invoke();
    }

    public void RestoreForEncounter()
    {
        HealthComponent.ResetHealth();
    }
}

using System;
using UnityEngine;

public class Checkpoint : MonoBehaviour
{
    public static event Action CheckpointReached;
    [Header("Checkpoint")]
    [SerializeField]
    private Transform respawnPoint;

    [SerializeField]
    private bool healOnActivate = true;

    [Header("Visual Feedback")]
    [SerializeField]
    private SpriteRenderer checkpointSprite;

    [SerializeField]
    private Color activatedColor =
        Color.cyan;

    [Header("Runtime Debug")]
    [SerializeField]
    private bool activated;

    // R11 is a respawn-only checkpoint, including before the first
    // attempt and after defeat. Preserve the original World scene geometry.
    private bool CanHealOnActivate()
    {
        if (!healOnActivate || gameObject.name == "Checkpoint_BellKeeperGate")
            return false;

        // The arena locks before the introductory dialogue. Do not heal at
        // any checkpoint while the encounter is locked, even during a phase change.
        BossArenaTrigger arena = FindFirstObjectByType<BossArenaTrigger>();
        if (arena != null && arena.ArenaLocked)
            return false;

        BossController boss = FindFirstObjectByType<BossController>();
        return boss == null || !boss.EncounterActive;
    }

    private void OnTriggerEnter2D(
        Collider2D other
    )
    {
        PlayerRespawn playerRespawn =
            other.GetComponentInParent<
                PlayerRespawn
            >();

        if (playerRespawn == null)
        {
            return;
        }

        Vector3 spawnPosition =
            respawnPoint != null
                ? respawnPoint.position
                : transform.position;

        playerRespawn.SetCheckpoint(
            spawnPosition
        );

        Health playerHealth =
            other.GetComponentInParent<
                Health
            >();

        if (
            CanHealOnActivate() &&
            playerHealth != null &&
            !playerHealth.IsDead
        )
        {
            playerHealth.HealFull();
        }

        if (!activated)
        {
            activated = true;

            if (checkpointSprite != null)
            {
                checkpointSprite.color =
                    activatedColor;
            }

            Debug.Log(
                $"{gameObject.name} activated.",
                this
            );
        }
        CheckpointReached?.Invoke();
    }
}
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
            healOnActivate &&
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
using System;
using UnityEngine;

public class EchoDashShrine : MonoBehaviour
{
    public event Action<PlayerController> DashAwakened;
    public bool Activated => activated;

    [Header("Visual Feedback")]
    [SerializeField]
    private SpriteRenderer shrineSprite;

    [SerializeField]
    private Color activatedColor = Color.cyan;

    [Header("Runtime Debug")]
    [SerializeField]
    private bool activated;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (activated)
        {
            return;
        }

        PlayerController player =
            other.GetComponentInParent<PlayerController>();

        if (player == null)
        {
            return;
        }

        player.UnlockDash();

        activated = true;

        if (shrineSprite != null)
        {
            shrineSprite.color =
                activatedColor;
        }

        DashAwakened?.Invoke(player);
        Debug.Log("ECHO DASH awakened at the Echo Shrine.", this);
    }

    public void RestoreAwakened(bool wasActivated)
    {
        if (!wasActivated) return;
        activated = true;
        if (shrineSprite != null) shrineSprite.color = activatedColor;
    }
}
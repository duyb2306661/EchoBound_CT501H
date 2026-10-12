using UnityEngine;

public class EchoDashShrine : MonoBehaviour
{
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

        Debug.Log(
            "ECHO MEMORY I PLACEHOLDER: " +
            "Echo Dash unlocked at the Echo Shrine."
        );
    }
}
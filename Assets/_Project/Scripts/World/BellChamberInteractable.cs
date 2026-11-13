using UnityEngine;

public enum BellChamberSite
{
    SourceTraces,
    AnchorPattern,
    PreviewRelease,
    PreviewSeal,
    FinalDecision
}

[DisallowMultipleComponent]
[RequireComponent(typeof(BoxCollider2D))]
public sealed class BellChamberInteractable : MonoBehaviour
{
    [SerializeField] private BellChamberSite site;

    private BoxCollider2D interactionCollider;

    public BellChamberSite Site => site;
    public Collider2D InteractionCollider
    {
        get
        {
            if (interactionCollider == null)
                interactionCollider = GetComponent<BoxCollider2D>();
            return interactionCollider;
        }
    }

    private void Reset()
    {
        BoxCollider2D trigger = GetComponent<BoxCollider2D>();
        trigger.isTrigger = true;
        trigger.size = new Vector2(1.7f, 2.5f);
    }
}

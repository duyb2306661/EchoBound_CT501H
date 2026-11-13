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
    [SerializeField] private BellChamberSequence sequence;
    [SerializeField] private BellChamberSite site;

    private void Reset()
    {
        BoxCollider2D trigger = GetComponent<BoxCollider2D>();
        trigger.isTrigger = true;
        trigger.size = new Vector2(1.7f, 2.5f);
    }

    private void Awake()
    {
        if (sequence == null) sequence = FindFirstObjectByType<BellChamberSequence>();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        PlayerController actor = other.GetComponentInParent<PlayerController>();
        if (actor != null && sequence != null) sequence.EnterSite(this, site, actor);
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        PlayerController actor = other.GetComponentInParent<PlayerController>();
        if (actor != null && sequence != null) sequence.ExitSite(this, actor);
    }
}

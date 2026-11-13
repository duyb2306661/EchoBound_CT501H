using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(BoxCollider2D))]
public sealed class BellChamberEntry : MonoBehaviour
{
    [SerializeField] private BellChamberSequence sequence;

    private void Reset()
    {
        BoxCollider2D trigger = GetComponent<BoxCollider2D>();
        trigger.isTrigger = true;
        trigger.size = new Vector2(1.8f, 3.0f);
    }

    private void Awake()
    {
        if (sequence == null) sequence = FindFirstObjectByType<BellChamberSequence>();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        PlayerController player = other.GetComponentInParent<PlayerController>();
        if (player != null && sequence != null) sequence.EnterChamber(player);
    }
}

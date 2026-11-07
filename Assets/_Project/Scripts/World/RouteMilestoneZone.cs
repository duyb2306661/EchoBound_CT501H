using UnityEngine;

[RequireComponent(typeof(BoxCollider2D))]
public sealed class RouteMilestoneZone : MonoBehaviour
{
    [Header("Progression")]
    [SerializeField] private WorldProgression worldProgression;
    [SerializeField] private RouteMilestone milestone;

    private void Awake()
    {
        if (worldProgression == null)
            worldProgression = FindFirstObjectByType<WorldProgression>();
    }

    private void Reset()
    {
        BoxCollider2D zone = GetComponent<BoxCollider2D>();
        zone.isTrigger = true;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        PlayerController player = other.GetComponentInParent<PlayerController>();
        if (player == null || worldProgression == null)
            return;

        worldProgression.Reach(milestone, player);
    }
}

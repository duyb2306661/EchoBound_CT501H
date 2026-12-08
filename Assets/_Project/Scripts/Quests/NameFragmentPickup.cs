using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public sealed class NameFragmentPickup : MonoBehaviour
{
    [SerializeField] private NameFragmentId fragment = NameFragmentId.Soldier;
    [SerializeField] private NameFragmentQuest quest;
    [SerializeField] private bool collected;

    public NameFragmentId Fragment => fragment;

    private void Awake()
    {
        if (quest == null) quest = FindFirstObjectByType<NameFragmentQuest>();
        Collider2D area = GetComponent<Collider2D>();
        area.isTrigger = true;
        if (fragment == NameFragmentId.Mara)
            ResizeMaraArtwork();
    }

    // Only resize the pickup renderer, not the transform or trigger collider.
    // Awake runs for both the original drop and a restored save's spawned drop.
    private void ResizeMaraArtwork()
    {
        SpriteRenderer artwork = GetComponent<SpriteRenderer>();
        if (artwork == null || artwork.sprite == null) return;
        Vector2 spriteSize = artwork.sprite.bounds.size;
        Vector3 scale = artwork.transform.lossyScale;
        float sx = Mathf.Abs(scale.x);
        float sy = Mathf.Abs(scale.y);
        if (sx < 0.0001f || sy < 0.0001f) return;
        float extent = Mathf.Max(spriteSize.x * sx, spriteSize.y * sy);
        if (extent < 0.0001f) return;
        const float targetWorldSize = 0.30f;
        artwork.drawMode = SpriteDrawMode.Sliced;
        artwork.size = spriteSize * (targetWorldSize / extent);
    }

    private void OnEnable()
    {
        if (quest == null) quest = FindFirstObjectByType<NameFragmentQuest>();
        if (quest != null)
        {
            quest.StateChanged += RefreshCollectedState;
            RefreshCollectedState();
        }
    }
    
    private void OnDisable()
    {
        if (quest != null) quest.StateChanged -= RefreshCollectedState;
    }
    
    private void RefreshCollectedState()
    {
        if (quest != null && quest.HasCollected(fragment)) Destroy(gameObject);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (collected || other.GetComponentInParent<PlayerController>() == null)
            return;
        if (quest == null) quest = FindFirstObjectByType<NameFragmentQuest>();
        if (quest == null) return;

        collected = true;
        quest.Collect(fragment);
        Destroy(gameObject);
    }
}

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

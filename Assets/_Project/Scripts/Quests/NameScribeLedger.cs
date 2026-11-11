using UnityEngine;

[RequireComponent(typeof(DialogueTrigger))]
[RequireComponent(typeof(Collider2D))]
public sealed class NameScribeLedger : MonoBehaviour
{
    [SerializeField] private NameFragmentQuest quest;
    [SerializeField] private Collider2D readableArea;

    private void Awake()
    {
        if (quest == null) quest = FindFirstObjectByType<NameFragmentQuest>();
        if (readableArea == null) readableArea = GetComponent<Collider2D>();
    }

    private void OnEnable()
    {
        if (quest != null) quest.StateChanged += Refresh;
        Refresh();
    }

    private void OnDisable()
    {
        if (quest != null) quest.StateChanged -= Refresh;
    }

    private void Refresh()
    {
        if (readableArea != null)
            readableArea.enabled = quest != null && quest.ArchiveLedgerEstablished;
    }
}

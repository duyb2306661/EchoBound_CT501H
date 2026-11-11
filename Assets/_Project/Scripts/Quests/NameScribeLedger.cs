using UnityEngine;

[RequireComponent(typeof(DialogueTrigger))]
[RequireComponent(typeof(Collider2D))]
public sealed class NameScribeLedger : MonoBehaviour
{
    [SerializeField] private NameFragmentQuest quest;
    [SerializeField] private Collider2D readableArea;
    [SerializeField] private DialogueData initialRecordConversation;

    private DialogueTrigger dialogueTrigger;

    private void Awake()
    {
        if (quest == null) quest = FindFirstObjectByType<NameFragmentQuest>();
        if (readableArea == null) readableArea = GetComponent<Collider2D>();
        dialogueTrigger = GetComponent<DialogueTrigger>();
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
        bool available = quest != null && quest.ArchiveLedgerEstablished;
        if (readableArea != null) readableArea.enabled = available;

        if (dialogueTrigger == null || quest == null) return;
        if (available && !quest.HasDelivered(NameFragmentId.Mara) &&
            initialRecordConversation != null && initialRecordConversation.HasContent())
            dialogueTrigger.SetConversationOverride(initialRecordConversation);
        else
            dialogueTrigger.ClearConversationOverride();
    }
}

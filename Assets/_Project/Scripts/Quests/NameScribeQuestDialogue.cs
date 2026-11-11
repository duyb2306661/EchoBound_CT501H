using UnityEngine;

[RequireComponent(typeof(DialogueTrigger))]
public sealed class NameScribeQuestDialogue : MonoBehaviour
{
    private enum ConversationBranch { Existing, MaraRecord, Delivery, Reward }

    [SerializeField] private NameFragmentQuest quest;
    [SerializeField] private DialogueManager dialogueManager;
    [SerializeField] private DialogueData maraRecordConversation;
    [SerializeField] private DialogueData deliveryConversation;
    [SerializeField] private DialogueData rewardConversation;

    private DialogueTrigger trigger;
    private ConversationBranch selectedBranch;

    private void Awake()
    {
        trigger = GetComponent<DialogueTrigger>();
        if (quest == null) quest = FindFirstObjectByType<NameFragmentQuest>();
        if (dialogueManager == null)
            dialogueManager = FindFirstObjectByType<DialogueManager>();
    }

    private void OnEnable()
    {
        if (trigger == null) trigger = GetComponent<DialogueTrigger>();
        trigger.ConversationCompleted += HandleConversationCompleted;
        if (quest != null) quest.StateChanged += RefreshBranch;
        RefreshBranch();
    }

    private void OnDisable()
    {
        if (trigger != null) trigger.ConversationCompleted -= HandleConversationCompleted;
        if (quest != null) quest.StateChanged -= RefreshBranch;
    }

    private void LateUpdate()
    {
        if (dialogueManager == null || !dialogueManager.IsDialogueOpen)
            RefreshBranch();
    }

    private void RefreshBranch()
    {
        if (trigger == null || quest == null) return;
        if (dialogueManager != null && dialogueManager.IsDialogueOpen) return;

        DialogueData selected = null;
        ConversationBranch branch = ConversationBranch.Existing;

        if (quest.HasCollected(NameFragmentId.Mara) &&
            !quest.HasDelivered(NameFragmentId.Mara))
        {
            selected = maraRecordConversation;
            branch = ConversationBranch.MaraRecord;
        }
        else if (quest.HasUndeliveredFragments)
        {
            selected = deliveryConversation;
            branch = ConversationBranch.Delivery;
        }
        else if (quest.ReadyForReward)
        {
            selected = rewardConversation;
            branch = ConversationBranch.Reward;
        }

        if (selected != null && selected.HasContent())
            trigger.SetConversationOverride(selected);
        else
            trigger.ClearConversationOverride();
        selectedBranch = branch;
    }

    private void HandleConversationCompleted(DialogueTrigger source)
    {
        if (quest == null) return;

        switch (selectedBranch)
        {
            case ConversationBranch.MaraRecord:
            case ConversationBranch.Delivery:
                quest.DeliverCollectedFragments();
                break;
            case ConversationBranch.Reward:
                quest.ClaimMaxHealthReward();
                break;
        }
    }
}

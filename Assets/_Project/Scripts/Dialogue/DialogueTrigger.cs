using System;
using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public sealed class DialogueTrigger : MonoBehaviour
{
    [Header("Conversations")]
    [SerializeField] private DialogueData firstConversation;
    [SerializeField] private DialogueData repeatConversation;

    [Header("References")]
    [SerializeField] private DialogueManager dialogueManager;

    [Header("Session State")]
    [SerializeField] private bool firstConversationCompleted;

    private DialogueData conversationOverride;

    public bool HasCompletedFirstConversation => firstConversationCompleted;
    public void RestoreFirstConversationCompleted(bool completed)
    {
        firstConversationCompleted = completed;
        conversationOverride = null;
    }
    public event Action<DialogueTrigger> ConversationCompleted;

    public DialogueData CurrentConversation => conversationOverride != null
        ? conversationOverride
        : firstConversationCompleted && repeatConversation != null
            ? repeatConversation
            : firstConversation;

    private void Awake()
    {
        if (dialogueManager == null)
            dialogueManager = FindFirstObjectByType<DialogueManager>();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.GetComponentInParent<PlayerController>() != null)
            dialogueManager?.EnterRange(this);
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.GetComponentInParent<PlayerController>() != null)
            dialogueManager?.ExitRange(this);
    }

    public void MarkConversationCompleted()
    {
        firstConversationCompleted = true;
        ConversationCompleted?.Invoke(this);
    }

    public void SetConversationOverride(DialogueData dialogue)
    {
        conversationOverride = dialogue;
    }

    public void ClearConversationOverride()
    {
        conversationOverride = null;
    }

    private void OnDisable()
    {
        dialogueManager?.ExitRange(this);
    }

    private void OnDrawGizmosSelected()
    {
        Collider2D interactionArea = GetComponent<Collider2D>();
        if (interactionArea == null) return;
        Gizmos.color = new Color(0.3f, 0.9f, 0.9f, 0.6f);
        Gizmos.DrawWireCube(interactionArea.bounds.center, interactionArea.bounds.size);
    }
}

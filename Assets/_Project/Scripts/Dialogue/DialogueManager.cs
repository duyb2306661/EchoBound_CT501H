using UnityEngine;

public sealed class DialogueManager : MonoBehaviour
{
    [Header("Scene References")]
    [SerializeField] private DialogueUI dialogueUI;
    [SerializeField] private PlayerController playerController;
    [SerializeField] private PlayerCombat playerCombat;
    [SerializeField] private Rigidbody2D playerBody;

    [Header("Runtime State")]
    [SerializeField] private bool dialogueOpen;
    [SerializeField] private int currentLineIndex;

    private PlayerControls controls;
    private DialogueTrigger nearbyTrigger;
    private DialogueTrigger speakingTrigger;
    private DialogueData activeConversation;
    private bool controllerWasEnabled;
    private bool combatWasEnabled;
    private int openedAtFrame;

    public bool IsDialogueOpen => dialogueOpen;

    private void Awake()
    {
        controls = new PlayerControls();
        if (dialogueUI == null)
            dialogueUI = FindFirstObjectByType<DialogueUI>();
        if (playerController == null)
            playerController = FindFirstObjectByType<PlayerController>();
        if (playerController != null)
        {
            if (playerCombat == null)
                playerCombat = playerController.GetComponent<PlayerCombat>();
            if (playerBody == null)
                playerBody = playerController.GetComponent<Rigidbody2D>();
        }
    }

    private void OnEnable()
    {
        controls?.Gameplay.Enable();
    }

    private void OnDisable()
    {
        controls?.Gameplay.Disable();
        if (dialogueOpen)
            CloseDialogue(false);
    }

    private void OnDestroy()
    {
        controls?.Dispose();
        controls = null;
    }

    private void Update()
    {
        if (controls == null) return;

        bool interactPressed = controls.Gameplay.Interact.WasPressedThisFrame();
        bool jumpPressed = controls.Gameplay.Jump.WasPressedThisFrame();
        bool cancelPressed = controls.Gameplay.Pause.WasPressedThisFrame();

        if (dialogueOpen)
        {
            if (cancelPressed)
            {
                CloseDialogue(false);
                return;
            }
            if (Time.frameCount > openedAtFrame && (interactPressed || jumpPressed))
                AdvanceDialogue();
            return;
        }

        if (nearbyTrigger != null && interactPressed)
            StartDialogue(nearbyTrigger);
    }

    public void EnterRange(DialogueTrigger trigger)
    {
        if (trigger == null) return;
        nearbyTrigger = trigger;
        if (!dialogueOpen)
            dialogueUI?.SetInteractionPromptVisible(true);
    }

    public void ExitRange(DialogueTrigger trigger)
    {
        if (nearbyTrigger != trigger) return;
        nearbyTrigger = null;
        if (!dialogueOpen)
            dialogueUI?.SetInteractionPromptVisible(false);
    }

    public void StartDialogue(DialogueTrigger trigger)
    {
        if (dialogueOpen || trigger == null || dialogueUI == null)
            return;

        DialogueData conversation = trigger.CurrentConversation;
        if (conversation == null || !conversation.HasContent())
        {
            Debug.LogWarning("Dialogue conversation needs valid localized keys.", trigger);
            return;
        }

        speakingTrigger = trigger;
        activeConversation = conversation;
        currentLineIndex = 0;
        openedAtFrame = Time.frameCount;
        dialogueOpen = true;

        controllerWasEnabled = playerController != null && playerController.enabled;
        combatWasEnabled = playerCombat != null && playerCombat.enabled;

        if (playerController != null) playerController.enabled = false;
        if (playerCombat != null) playerCombat.enabled = false;
        if (playerBody != null) playerBody.linearVelocityX = 0f;

        dialogueUI.SetInteractionPromptVisible(false);
        dialogueUI.SetDialogueVisible(true);
        DisplayCurrentLine();
    }

    private void DisplayCurrentLine()
    {
        DialogueLine line = activeConversation.GetLine(currentLineIndex);
        if (line == null)
        {
            CloseDialogue(true);
            return;
        }
        bool last = currentLineIndex == activeConversation.LineCount - 1;
        dialogueUI.ShowLine(line, last);
    }

    public void AdvanceDialogue()
    {
        if (!dialogueOpen) return;
        currentLineIndex++;
        if (currentLineIndex >= activeConversation.LineCount)
        {
            CloseDialogue(true);
            return;
        }
        DisplayCurrentLine();
    }

    public void CloseDialogue(bool completed)
    {
        if (!dialogueOpen) return;

        if (completed && speakingTrigger != null)
            speakingTrigger.MarkConversationCompleted();

        dialogueOpen = false;
        currentLineIndex = 0;
        speakingTrigger = null;
        activeConversation = null;
        dialogueUI?.SetDialogueVisible(false);

        if (playerController != null) playerController.enabled = controllerWasEnabled;
        if (playerCombat != null) playerCombat.enabled = combatWasEnabled;
        if (nearbyTrigger != null)
            dialogueUI?.SetInteractionPromptVisible(true);
    }
}

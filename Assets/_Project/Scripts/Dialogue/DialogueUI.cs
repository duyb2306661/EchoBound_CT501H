using TMPro;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.UI;

public sealed class DialogueUI : MonoBehaviour
{
    [Header("Panels")]
    [SerializeField] private GameObject dialoguePanel;
    [SerializeField] private GameObject interactionPrompt;

    [Header("Dialogue Widgets")]
    [SerializeField] private TMP_Text speakerNameText;
    [SerializeField] private TMP_Text dialogueBodyText;
    [SerializeField] private TMP_Text continueHintText;
    [SerializeField] private Image portraitImage;

    [Header("Interaction Widget")]
    [SerializeField] private TMP_Text interactionPromptText;

    private LocalizedString speakerString;
    private LocalizedString bodyString;
    private LocalizedString interactString;
    private LocalizedString nextString;
    private LocalizedString closeString;
    private string nextLabel;
    private string closeLabel;
    private bool currentLineIsLast;

    private void Awake()
    {
        if (dialoguePanel != null) dialoguePanel.SetActive(false);
        if (interactionPrompt != null) interactionPrompt.SetActive(false);
    }

    private void OnEnable()
    {
        interactString = new LocalizedString("UI", "ui.dialogue.interact");
        nextString = new LocalizedString("UI", "ui.dialogue.next");
        closeString = new LocalizedString("UI", "ui.dialogue.close");

        interactString.StringChanged += SetInteractionPrompt;
        nextString.StringChanged += SetNextLabel;
        closeString.StringChanged += SetCloseLabel;
    }

    private void OnDisable()
    {
        if (interactString != null) interactString.StringChanged -= SetInteractionPrompt;
        if (nextString != null) nextString.StringChanged -= SetNextLabel;
        if (closeString != null) closeString.StringChanged -= SetCloseLabel;
        ReleaseLineReferences();
    }

    private void SetInteractionPrompt(string value)
    {
        if (interactionPromptText != null)
            interactionPromptText.text = value;
    }

    private void SetNextLabel(string value)
    {
        nextLabel = value;
        RefreshHint();
    }

    private void SetCloseLabel(string value)
    {
        closeLabel = value;
        RefreshHint();
    }

    public void SetInteractionPromptVisible(bool visible)
    {
        if (interactionPrompt != null)
            interactionPrompt.SetActive(visible);
    }

    public void SetDialogueVisible(bool visible)
    {
        if (dialoguePanel != null)
            dialoguePanel.SetActive(visible);
        if (!visible)
            ReleaseLineReferences();
    }

    public void ShowLine(DialogueLine line, bool isLastLine)
    {
        ReleaseLineReferences();
        currentLineIsLast = isLastLine;
        if (line == null) return;

        if (portraitImage != null)
        {
            portraitImage.sprite = line.Portrait;
            portraitImage.enabled = line.Portrait != null;
        }

        speakerString = new LocalizedString("Dialogue", line.SpeakerKey);
        bodyString = new LocalizedString("Dialogue", line.TextKey);
        speakerString.StringChanged += ApplySpeaker;
        bodyString.StringChanged += ApplyBody;
        RefreshHint();
    }

    private void ApplySpeaker(string localizedName)
    {
        if (speakerNameText != null)
            speakerNameText.text = localizedName;
    }

    private void ApplyBody(string localizedDialogue)
    {
        if (dialogueBodyText != null)
            dialogueBodyText.text = localizedDialogue;
    }

    private void RefreshHint()
    {
        if (continueHintText != null)
            continueHintText.text = currentLineIsLast ? closeLabel : nextLabel;
    }

    private void ReleaseLineReferences()
    {
        if (speakerString != null)
            speakerString.StringChanged -= ApplySpeaker;
        if (bodyString != null)
            bodyString.StringChanged -= ApplyBody;
        speakerString = null;
        bodyString = null;
    }
}

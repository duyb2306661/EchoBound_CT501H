using TMPro;
using UnityEngine;
using UnityEngine.Localization;

/// <summary>
/// Uses the existing "UI" localization collection, switching the current
/// localized objective as canonical WorldProgression milestones are reached.
/// </summary>
public sealed class RouteObjectivePresenter : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private WorldProgression worldProgression;
    [SerializeField] private TMP_Text objectiveText;

    [Header("Localized Objectives - six entries, in sequence")]
    [SerializeField] private LocalizedString[] objectives = new LocalizedString[6];

    private LocalizedString currentObjective;
    [SerializeField, Min(1f)] private float displaySeconds = 3.5f;
    private float visibleUntil;
    private int displayedIndex = -1;
    private DialogueManager dialogue;
    private EchoMemoryISequence memoryI;
    private BellKeeperEchoMemoryIII memoryIII;
    private BellChamberSequence chamber;
    private PauseMenuController pause;
    private bool pendingPresentation;

    private void Awake()
    {
        if (worldProgression == null)
            worldProgression = FindFirstObjectByType<WorldProgression>();
        if (objectiveText == null)
            objectiveText = GetComponent<TMP_Text>();
        dialogue = FindFirstObjectByType<DialogueManager>();
        memoryI = FindFirstObjectByType<EchoMemoryISequence>();
        memoryIII = FindFirstObjectByType<BellKeeperEchoMemoryIII>();
        chamber = FindFirstObjectByType<BellChamberSequence>();
        pause = FindFirstObjectByType<PauseMenuController>();
        if (objectiveText != null) objectiveText.enabled = false;
    }

    private void OnEnable()
    {
        if (worldProgression != null)
            worldProgression.StateChanged += RefreshObjective;
        RefreshObjective();
    }

    private void OnDisable()
    {
        if (worldProgression != null)
            worldProgression.StateChanged -= RefreshObjective;
        if (currentObjective != null)
            currentObjective.StringChanged -= ApplyObjectiveText;
        currentObjective = null;
        displayedIndex = -1;
        pendingPresentation = false;
        if (objectiveText != null) objectiveText.enabled = false;
    }

    private void RefreshObjective()
    {
        if (worldProgression == null || objectiveText == null ||
            objectives == null || objectives.Length < 6)
            return;

        int index;
        if (worldProgression.GreatGapCrossed)
            index = 5;
        else if (worldProgression.ShortcutReturned)
            index = 4;
        else if (worldProgression.ShortcutEntered)
            index = 3;
        else if (worldProgression.EchoDashAwakened)
            index = 2;
        else if (worldProgression.GreatGapObserved)
            index = 1;
        else
            index = 0;

        LocalizedString nextObjective = objectives[index];
        if (nextObjective == null || ReferenceEquals(nextObjective, currentObjective))
            return;

        if (currentObjective != null)
            currentObjective.StringChanged -= ApplyObjectiveText;

        currentObjective = nextObjective;
        displayedIndex = index;
        pendingPresentation = true;
        currentObjective.StringChanged += ApplyObjectiveText;
    }

    private void ApplyObjectiveText(string translatedText)
    {
        if (objectiveText != null) objectiveText.text = translatedText;
    }

    private void Update()
    {
        if (objectiveText == null) return;
        bool modal = (dialogue != null && dialogue.IsDialogueOpen) ||
            (memoryI != null && memoryI.Playing) || (memoryIII != null && memoryIII.Playing) ||
            (chamber != null && !chamber.CanDisplayMap) || (pause != null && pause.IsPaused) || Time.timeScale == 0f;
        if (!modal && pendingPresentation && displayedIndex >= 0)
        {
            pendingPresentation = false;
            visibleUntil = Time.unscaledTime + displaySeconds;
        }
        objectiveText.enabled = !modal && Time.unscaledTime < visibleUntil && !string.IsNullOrEmpty(objectiveText.text);
    }
}

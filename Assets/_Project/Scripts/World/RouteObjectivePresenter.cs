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

    private void Awake()
    {
        if (worldProgression == null)
            worldProgression = FindFirstObjectByType<WorldProgression>();
        if (objectiveText == null)
            objectiveText = GetComponent<TMP_Text>();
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
        currentObjective.StringChanged += ApplyObjectiveText;
    }

    private void ApplyObjectiveText(string translatedText)
    {
        if (objectiveText != null)
            objectiveText.text = translatedText;
    }
}

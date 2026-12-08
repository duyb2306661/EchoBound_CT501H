using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Localization;

public sealed class NameFragmentQuestUI : MonoBehaviour
{
    [SerializeField] private NameFragmentQuest quest;
    [SerializeField] private TMP_Text questProgressText;
    [SerializeField] private TMP_Text fragmentDiscoveryText;
    [SerializeField, Min(0.5f)] private float discoveryDuration = 3f;

    private LocalizedString titleString;
    private LocalizedString completeString;
    private LocalizedString fragmentString;
    private string localizedTitle = "";
    private string localizedComplete = "";
    private Coroutine discoveryRoutine;

    private void Awake()
    {
        if (quest == null) quest = FindFirstObjectByType<NameFragmentQuest>();
        if (fragmentDiscoveryText != null) fragmentDiscoveryText.gameObject.SetActive(false);
    }

    private void OnEnable()
    {
        if (quest != null)
        {
            quest.StateChanged += Refresh;
            quest.FragmentCollected += ShowDiscovery;
        }
        titleString = new LocalizedString("UI", "ui.quest.names.title");
        completeString = new LocalizedString("UI", "ui.quest.names.reward");
        titleString.StringChanged += OnTitleTranslated;
        completeString.StringChanged += OnCompleteTranslated;
        Refresh();
    }

    private void OnDisable()
    {
        if (quest != null)
        {
            quest.StateChanged -= Refresh;
            quest.FragmentCollected -= ShowDiscovery;
        }
        if (titleString != null) titleString.StringChanged -= OnTitleTranslated;
        if (completeString != null) completeString.StringChanged -= OnCompleteTranslated;
        ReleaseDiscovery();
    }

    private void OnTitleTranslated(string s) { localizedTitle = s; Refresh(); }
    private void OnCompleteTranslated(string s) { localizedComplete = s; Refresh(); }

    private void Refresh()
    {
        if (questProgressText == null || quest == null) return;
        bool active = quest.QuestStarted && !quest.RewardClaimed && quest.DeliveredCount < quest.TotalFragments;
        questProgressText.gameObject.SetActive(active);
        if (!active) { questProgressText.text = string.Empty; return; }
        questProgressText.text = $"{localizedTitle} — {quest.DeliveredCount}/{quest.TotalFragments}";
    }

    private void ShowDiscovery(NameFragmentId id)
    {
        if (fragmentDiscoveryText == null) return;
        if (discoveryRoutine != null) StopCoroutine(discoveryRoutine);
        ReleaseDiscovery();
        string key = id switch
        {
            NameFragmentId.Mara => "fragment.mara.found",
            NameFragmentId.Soldier => "fragment.soldier.found",
            _ => "fragment.family.found"
        };
        fragmentString = new LocalizedString("Dialogue", key);
        fragmentString.StringChanged += ApplyDiscovery;
        fragmentDiscoveryText.gameObject.SetActive(true);
        discoveryRoutine = StartCoroutine(HideDiscoveryAfterDelay());
    }

    private void ApplyDiscovery(string s)
    {
        if (fragmentDiscoveryText != null) fragmentDiscoveryText.text = s;
    }

    private IEnumerator HideDiscoveryAfterDelay()
    {
        yield return new WaitForSecondsRealtime(discoveryDuration);
        if (fragmentDiscoveryText != null) fragmentDiscoveryText.gameObject.SetActive(false);
        ReleaseDiscovery();
        discoveryRoutine = null;
    }

    private void ReleaseDiscovery()
    {
        if (fragmentString != null) fragmentString.StringChanged -= ApplyDiscovery;
        fragmentString = null;
    }
}

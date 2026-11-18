using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Localization;
using UnityEngine.UI;
[DisallowMultipleComponent]
public sealed class SettingsPanelUI : MonoBehaviour
{
    [Header("Settings and panel roots")]
    [SerializeField] private AudioSettingsService audioSettings;
    [SerializeField] private GameObject settingsPanel;
    [SerializeField] private GameObject mainMenuRoot;
    [SerializeField] private GameObject pauseMenuPanel;
    [Header("Audio sliders")]
    [SerializeField] private Slider masterSlider;
    [SerializeField] private Slider musicSlider;
    [SerializeField] private Slider sfxSlider;
    [SerializeField] private TMP_Text masterValueText;
    [SerializeField] private TMP_Text musicValueText;
    [SerializeField] private TMP_Text sfxValueText;
    [Header("Localized labels")]
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text mainMenuSettingsButtonText;
    [SerializeField] private TMP_Text audioHeaderText;
    [SerializeField] private TMP_Text masterLabelText;
    [SerializeField] private TMP_Text musicLabelText;
    [SerializeField] private TMP_Text sfxLabelText;
    [SerializeField] private TMP_Text hintText;
    [SerializeField] private TMP_Text backLabelText;
    [SerializeField] private Button backButton;
    private GameObject returnPanel;
    private GameObject selectedBeforeSettings;
    private LocalizedString titleLocalization;
    private LocalizedString audioLocalization;
    private LocalizedString masterLocalization;
    private LocalizedString musicLocalization;
    private LocalizedString sfxLocalization;
    private LocalizedString hintLocalization;
    private LocalizedString backLocalization;
    public bool IsVisible => settingsPanel != null && settingsPanel.activeSelf;
    private void Awake()
    {
        if (audioSettings == null)
        audioSettings = FindFirstObjectByType<AudioSettingsService>();
        if (settingsPanel != null) settingsPanel.SetActive(false);
    }
    private void OnEnable()
    {
        if (masterSlider != null) masterSlider.onValueChanged.AddListener(SetMaster);
        if (musicSlider != null) musicSlider.onValueChanged.AddListener(SetMusic);
        if (sfxSlider != null) sfxSlider.onValueChanged.AddListener(SetSfx);
        if (backButton != null) backButton.onClick.AddListener(Close);
        titleLocalization = new LocalizedString("UI", "ui.settings");
        audioLocalization = new LocalizedString("UI", "ui.settings.audio");
        masterLocalization = new LocalizedString("UI", "ui.settings.master");
        musicLocalization = new LocalizedString("UI", "ui.settings.music");
        sfxLocalization = new LocalizedString("UI", "ui.settings.sfx");
        hintLocalization = new LocalizedString("UI", "ui.settings.hint");
        backLocalization = new LocalizedString("UI", "ui.back");
        titleLocalization.StringChanged += SetTitle;
        audioLocalization.StringChanged += SetAudioTitle;
        masterLocalization.StringChanged += SetMasterLabel;
        musicLocalization.StringChanged += SetMusicLabel;
        sfxLocalization.StringChanged += SetSfxLabel;
        hintLocalization.StringChanged += SetHint;
        backLocalization.StringChanged += SetBackLabel;
    }
    private void OnDisable()
    {
        if (masterSlider != null) masterSlider.onValueChanged.RemoveListener(SetMaster);
        if (musicSlider != null) musicSlider.onValueChanged.RemoveListener(SetMusic);
        if (sfxSlider != null) sfxSlider.onValueChanged.RemoveListener(SetSfx);
        if (backButton != null) backButton.onClick.RemoveListener(Close);
        if (titleLocalization != null) titleLocalization.StringChanged -= SetTitle;
        if (audioLocalization != null) audioLocalization.StringChanged -= SetAudioTitle;
        if (masterLocalization != null) masterLocalization.StringChanged -= SetMasterLabel;
        if (musicLocalization != null) musicLocalization.StringChanged -= SetMusicLabel;
        if (sfxLocalization != null) sfxLocalization.StringChanged -= SetSfxLabel;
        if (hintLocalization != null) hintLocalization.StringChanged -= SetHint;
        if (backLocalization != null) backLocalization.StringChanged -= SetBackLabel;
    }
    public void OpenFromMainMenu()
    {
        Open(mainMenuRoot);
    }
    public void OpenFromPause()
    {
        Open(pauseMenuPanel);
    }
    private void Open(GameObject previousPanel)
    {
        if (settingsPanel == null || audioSettings == null) return;
        selectedBeforeSettings = EventSystem.current != null
            ? EventSystem.current.currentSelectedGameObject : null;
        returnPanel = previousPanel;
        RefreshSliders();
        if (returnPanel != null) returnPanel.SetActive(false);
        settingsPanel.SetActive(true);
        if (EventSystem.current != null)
        {
            GameObject first = masterSlider != null && masterSlider.isActiveAndEnabled &&
                masterSlider.interactable ? masterSlider.gameObject :
                backButton != null && backButton.isActiveAndEnabled &&
                backButton.interactable ? backButton.gameObject : null;
            EventSystem.current.SetSelectedGameObject(first);
        }
    }
    public void Close()
    {
        if (settingsPanel != null) settingsPanel.SetActive(false);
        GameObject panel = returnPanel;
        returnPanel = null;
        if (panel != null) panel.SetActive(true);
        if (EventSystem.current != null)
        {
            GameObject previous = selectedBeforeSettings != null &&
                selectedBeforeSettings.activeInHierarchy ? selectedBeforeSettings : null;
            if (previous == null && panel != null)
            {
                Button fallback = panel.GetComponentInChildren<Button>();
                if (fallback != null && fallback.isActiveAndEnabled && fallback.interactable)
                    previous = fallback.gameObject;
            }
            EventSystem.current.SetSelectedGameObject(previous);
        }
        selectedBeforeSettings = null;
    }
    private void RefreshSliders()
    {
        if (masterSlider != null) masterSlider.SetValueWithoutNotify(audioSettings.MasterLevel);
        if (musicSlider != null) musicSlider.SetValueWithoutNotify(audioSettings.MusicLevel);
        if (sfxSlider != null) sfxSlider.SetValueWithoutNotify(audioSettings.SfxLevel);
        UpdatePercentages();
    }
    private void SetMaster(float value)
    {
        audioSettings.SetMasterLevel(value);
        UpdatePercentages();
    }
    private void SetMusic(float value)
    {
        audioSettings.SetMusicLevel(value);
        UpdatePercentages();
    }
    private void SetSfx(float value)
    {
        audioSettings.SetSfxLevel(value);
        UpdatePercentages();
    }
    private void UpdatePercentages()
    {
        if (masterValueText != null)
        masterValueText.text = Mathf.RoundToInt(audioSettings.MasterLevel * 100f) + "%";
        if (musicValueText != null)
        musicValueText.text = Mathf.RoundToInt(audioSettings.MusicLevel * 100f) + "%";
        if (sfxValueText != null)
        sfxValueText.text = Mathf.RoundToInt(audioSettings.SfxLevel * 100f) + "%";
    }
    private void SetTitle(string value)
    {
        if (titleText != null) titleText.text = value;
        if (mainMenuSettingsButtonText != null)
        mainMenuSettingsButtonText.text = value;
    }
    private void SetAudioTitle(string value) { if (audioHeaderText != null) audioHeaderText.text = value; }
    private void SetMasterLabel(string value) { if (masterLabelText != null) masterLabelText.text = value; }
    private void SetMusicLabel(string value) { if (musicLabelText != null) musicLabelText.text = value; }
    private void SetSfxLabel(string value) { if (sfxLabelText != null) sfxLabelText.text = value; }
    private void SetHint(string value) { if (hintText != null) hintText.text = value; }
    private void SetBackLabel(string value) { if (backLabelText != null) backLabelText.text = value; }
}

using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class MainMenuController : MonoBehaviour
{
    [Header("Actions")]
    [SerializeField] private Button newGameButton;
    [SerializeField] private Button continueButton;
    [SerializeField] private Button quitButton;
    [SerializeField] private Button previousLanguageButton;
    [SerializeField] private Button nextLanguageButton;

    [Header("Labels")]
    [SerializeField] private TMP_Text newGameLabel;
    [SerializeField] private TMP_Text continueLabel;
    [SerializeField] private TMP_Text quitLabel;
    [SerializeField] private TMP_Text languageLabel;
    [SerializeField] private TMP_Text languageValue;
    [SerializeField] private TMP_Text subtitleLabel;
    [SerializeField] private TMP_Text saveStatusLabel;

    private static readonly string[] LocaleCodes = { "vi", "en", "ko", "ja", "zh-Hans", "zh-Hant" };
    private static readonly string[] LocaleNames =
        { "Tiếng Việt", "English", "한국어", "日本語", "简体中文", "繁體中文" };

    private readonly LocalizedString newGameText = new LocalizedString("UI", "ui.new_game");
    private readonly LocalizedString continueText = new LocalizedString("UI", "ui.continue");
    private readonly LocalizedString quitText = new LocalizedString("UI", "ui.exit");
    private readonly LocalizedString languageText = new LocalizedString("UI", "ui.language");
    private readonly LocalizedString subtitleText = new LocalizedString("UI", "ui.menu.tagline");
    private readonly LocalizedString saveExistsText = new LocalizedString("UI", "ui.menu.save_exists");
    private readonly LocalizedString noSaveText = new LocalizedString("UI", "ui.menu.no_save");

    private int currentLanguageIndex;
    private string saveExistsLocalized = "";
    private string noSaveLocalized = "";

    private void OnEnable()
    {
        if (newGameButton != null) newGameButton.onClick.AddListener(StartNewGame);
        if (continueButton != null) continueButton.onClick.AddListener(ContinueGame);
        if (quitButton != null) quitButton.onClick.AddListener(QuitGame);
        if (previousLanguageButton != null) previousLanguageButton.onClick.AddListener(PreviousLanguage);
        if (nextLanguageButton != null) nextLanguageButton.onClick.AddListener(NextLanguage);

        newGameText.StringChanged += SetNewGameLabel;
        continueText.StringChanged += SetContinueLabel;
        quitText.StringChanged += SetQuitLabel;
        languageText.StringChanged += SetLanguageLabel;
        subtitleText.StringChanged += SetSubtitleLabel;
        saveExistsText.StringChanged += SetSaveExistsText;
        noSaveText.StringChanged += SetNoSaveText;
    }

    private IEnumerator Start()
    {
        yield return LocalizationSettings.InitializationOperation;
        string preference = PlayerPrefs.GetString("echobound_locale", "vi");
        for (int i = 0; i < LocaleCodes.Length; i++)
            if (LocaleCodes[i] == preference) currentLanguageIndex = i;
        ApplyLanguage();
        RefreshSaveStatus();
    }

    private void OnDisable()
    {
        if (newGameButton != null) newGameButton.onClick.RemoveListener(StartNewGame);
        if (continueButton != null) continueButton.onClick.RemoveListener(ContinueGame);
        if (quitButton != null) quitButton.onClick.RemoveListener(QuitGame);
        if (previousLanguageButton != null) previousLanguageButton.onClick.RemoveListener(PreviousLanguage);
        if (nextLanguageButton != null) nextLanguageButton.onClick.RemoveListener(NextLanguage);

        newGameText.StringChanged -= SetNewGameLabel;
        continueText.StringChanged -= SetContinueLabel;
        quitText.StringChanged -= SetQuitLabel;
        languageText.StringChanged -= SetLanguageLabel;
        subtitleText.StringChanged -= SetSubtitleLabel;
        saveExistsText.StringChanged -= SetSaveExistsText;
        noSaveText.StringChanged -= SetNoSaveText;
    }

    private void SetNewGameLabel(string value) { if (newGameLabel != null) newGameLabel.text = value; }
    private void SetContinueLabel(string value) { if (continueLabel != null) continueLabel.text = value; }
    private void SetQuitLabel(string value) { if (quitLabel != null) quitLabel.text = value; }
    private void SetLanguageLabel(string value) { if (languageLabel != null) languageLabel.text = value; }
    private void SetSubtitleLabel(string value) { if (subtitleLabel != null) subtitleLabel.text = value; }
    private void SetSaveExistsText(string value) { saveExistsLocalized = value; RefreshSaveStatus(); }
    private void SetNoSaveText(string value) { noSaveLocalized = value; RefreshSaveStatus(); }

    private void RefreshSaveStatus()
    {
        bool available = SaveManager.TryReadSave(out SaveData data);
        if (continueButton != null) continueButton.interactable = available;
        if (saveStatusLabel == null) return;
        saveStatusLabel.text = available
            ? saveExistsLocalized + "  ·  " + data.currentRoomId + "  ·  HP " +
              data.currentHealth + "/" + data.maxHealth
            : noSaveLocalized;
    }

    public void StartNewGame()
    {
        SaveManager.DeleteSave();
        GameSession.BeginNewGame();
        SceneManager.LoadScene("World");
    }

    public void ContinueGame()
    {
        if (!SaveManager.HasValidSave())
        {
            RefreshSaveStatus();
            return;
        }
        GameSession.BeginContinue();
        SceneManager.LoadScene("World");
    }

    public void QuitGame()
    {
        Application.Quit();
    }

    public void PreviousLanguage()
    {
        currentLanguageIndex = (currentLanguageIndex + LocaleCodes.Length - 1) % LocaleCodes.Length;
        ApplyLanguage();
    }

    public void NextLanguage()
    {
        currentLanguageIndex = (currentLanguageIndex + 1) % LocaleCodes.Length;
        ApplyLanguage();
    }

    private void ApplyLanguage()
    {
        if (languageValue != null) languageValue.text = LocaleNames[currentLanguageIndex];
        Locale locale = LocalizationSettings.AvailableLocales.GetLocale(new LocaleIdentifier(LocaleCodes[currentLanguageIndex]));
        if (locale != null) LocalizationSettings.SelectedLocale = locale;
        PlayerPrefs.SetString("echobound_locale", LocaleCodes[currentLanguageIndex]);
        PlayerPrefs.Save();
    }
}

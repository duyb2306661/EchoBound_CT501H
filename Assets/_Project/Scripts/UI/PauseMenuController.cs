using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Localization;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
[DisallowMultipleComponent]
public sealed class PauseMenuController : MonoBehaviour
{
    [Header("Pause UI")]
    [SerializeField] private GameObject pausePanel;
    [SerializeField] private Button resumeButton;
    [SerializeField] private Button settingsButton;
    [SerializeField] private Button returnToTitleButton;
    [SerializeField] private TMP_Text pauseTitleText;
    [SerializeField] private TMP_Text resumeLabelText;
    [SerializeField] private TMP_Text settingsLabelText;
    [SerializeField] private TMP_Text returnToTitleLabelText;
    [SerializeField] private SettingsPanelUI settingsPanelUI;
    [Header("World references")]
    [SerializeField] private PlayerController player;
    [SerializeField] private PlayerCombat playerCombat;
    [SerializeField] private Health playerHealth;
    [SerializeField] private PlayerRespawn playerRespawn;
    [SerializeField] private MapManager worldMap;
    [SerializeField] private DialogueManager dialogueManager;
    [SerializeField] private EchoMemoryISequence echoMemoryI;
    [SerializeField] private BellKeeperEchoMemoryIII echoMemoryIII;
    [SerializeField] private BellChamberSequence bellChamber;
    [SerializeField] private SaveManager saveManager;
    private PlayerControls controls;
    private bool paused;
    private bool playerWasEnabled;
    private bool combatWasEnabled;
    private float timeScaleBeforePause = 1f;
    private GameObject selectedBeforePause;
    private LocalizedString pauseLocalization;
    private LocalizedString resumeLocalization;
    private LocalizedString settingsLocalization;
    private LocalizedString returnLocalization;
    public bool IsPaused => paused;
    private void Awake()
    {
        if (player == null) player = FindFirstObjectByType<PlayerController>();
        if (player != null)
        {
            if (playerCombat == null) playerCombat = player.GetComponent<PlayerCombat>();
            if (playerHealth == null) playerHealth = player.GetComponent<Health>();
            if (playerRespawn == null) playerRespawn = player.GetComponent<PlayerRespawn>();
        }
        if (worldMap == null) worldMap = FindFirstObjectByType<MapManager>();
        if (dialogueManager == null) dialogueManager = FindFirstObjectByType<DialogueManager>();
        if (echoMemoryI == null) echoMemoryI = FindFirstObjectByType<EchoMemoryISequence>();
        if (echoMemoryIII == null) echoMemoryIII = FindFirstObjectByType<BellKeeperEchoMemoryIII>();
        if (bellChamber == null) bellChamber = FindFirstObjectByType<BellChamberSequence>();
        if (saveManager == null) saveManager = FindFirstObjectByType<SaveManager>();
        if (settingsPanelUI == null) settingsPanelUI = FindFirstObjectByType<SettingsPanelUI>();
        controls = new PlayerControls();
        if (pausePanel != null) pausePanel.SetActive(false);
    }
    private void OnEnable()
    {
        controls?.Gameplay.Pause.Enable();
        if (resumeButton != null) resumeButton.onClick.AddListener(Resume);
        if (settingsButton != null) settingsButton.onClick.AddListener(OpenSettings);
        if (returnToTitleButton != null) returnToTitleButton.onClick.AddListener(ReturnToTitle);
        pauseLocalization = new LocalizedString("UI", "ui.pause");
        resumeLocalization = new LocalizedString("UI", "ui.resume");
        settingsLocalization = new LocalizedString("UI", "ui.settings");
        returnLocalization = new LocalizedString("UI", "ui.pause.return_to_title");
        pauseLocalization.StringChanged += SetPauseTitle;
        resumeLocalization.StringChanged += SetResumeLabel;
        settingsLocalization.StringChanged += SetSettingsLabel;
        returnLocalization.StringChanged += SetReturnLabel;
    }
    private void OnDisable()
    {
        if (paused) Resume();
        if (resumeButton != null) resumeButton.onClick.RemoveListener(Resume);
        if (settingsButton != null) settingsButton.onClick.RemoveListener(OpenSettings);
        if (returnToTitleButton != null) returnToTitleButton.onClick.RemoveListener(ReturnToTitle);
        if (pauseLocalization != null) pauseLocalization.StringChanged -= SetPauseTitle;
        if (resumeLocalization != null) resumeLocalization.StringChanged -= SetResumeLabel;
        if (settingsLocalization != null) settingsLocalization.StringChanged -= SetSettingsLabel;
        if (returnLocalization != null) returnLocalization.StringChanged -= SetReturnLabel;
        controls?.Gameplay.Pause.Disable();
    }
    private void OnDestroy()
    {
        controls?.Dispose();
        controls = null;
    }
    private void Update()
    {
        if (controls == null || !controls.Gameplay.Pause.WasPressedThisFrame()) return;
        if (paused)
        {
            if (settingsPanelUI != null && settingsPanelUI.IsVisible)
            settingsPanelUI.Close();
            else
            Resume();
        }
        else
        {
            Pause();
        }
    }
    public void Pause()
    {
        if (paused || pausePanel == null || !CanPause()) return;
        playerWasEnabled = player != null && player.enabled;
        combatWasEnabled = playerCombat != null && playerCombat.enabled;
        timeScaleBeforePause = Time.timeScale;
        selectedBeforePause = EventSystem.current != null
            ? EventSystem.current.currentSelectedGameObject : null;
        paused = true;
        if (player != null) player.enabled = false;
        if (playerCombat != null) playerCombat.enabled = false;
        Time.timeScale = 0f;
        pausePanel.SetActive(true);
        if (EventSystem.current != null && resumeButton != null &&
            resumeButton.isActiveAndEnabled && resumeButton.interactable)
            EventSystem.current.SetSelectedGameObject(resumeButton.gameObject);
    }
    public void Resume()
    {
        if (!paused) return;
        if (settingsPanelUI != null && settingsPanelUI.IsVisible)
        settingsPanelUI.Close();
        if (pausePanel != null) pausePanel.SetActive(false);
        Time.timeScale = timeScaleBeforePause;
        if (player != null) player.enabled = playerWasEnabled;
        if (playerCombat != null) playerCombat.enabled = combatWasEnabled;
        if (EventSystem.current != null)
        {
            GameObject previous = selectedBeforePause != null && selectedBeforePause.activeInHierarchy
                ? selectedBeforePause : null;
            EventSystem.current.SetSelectedGameObject(previous);
        }
        selectedBeforePause = null;
        paused = false;
    }
    public void OpenSettings()
    {
        if (paused && settingsPanelUI != null)
        settingsPanelUI.OpenFromPause();
    }
    public void ReturnToTitle()
    {
        if (!paused) return;
        if (saveManager != null) saveManager.SaveNow();
        Resume();
        Time.timeScale = 1f;
        SceneManager.LoadScene("MainMenu");
    }
    private bool CanPause()
    {
        if (Time.timeScale <= 0f || player == null || !player.isActiveAndEnabled) return false;
        if (player.IsDashing) return false;
        if (playerHealth != null && playerHealth.IsDead) return false;
        if (playerRespawn != null && playerRespawn.IsRespawning) return false;
        if (worldMap != null && worldMap.IsOpen) return false;
        if (dialogueManager != null && dialogueManager.IsDialogueOpen) return false;
        if (echoMemoryI != null && echoMemoryI.Playing) return false;
        if (echoMemoryIII != null && echoMemoryIII.Playing) return false;
        if (bellChamber != null && !bellChamber.CanDisplayMap) return false;
        return true;
    }
    private void SetPauseTitle(string value) { if (pauseTitleText != null) pauseTitleText.text = value; }
    private void SetResumeLabel(string value) { if (resumeLabelText != null) resumeLabelText.text = value; }
    private void SetSettingsLabel(string value) { if (settingsLabelText != null) settingsLabelText.text = value; }
    private void SetReturnLabel(string value) { if (returnToTitleLabelText != null) returnToTitleLabelText.text = value; }
}

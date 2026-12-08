using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Localization;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class BellChamberSequence : MonoBehaviour
{
    [Header("Existing gameplay and story")]
    [SerializeField] private BellKeeperEchoMemoryIII echoMemoryIII;
    [SerializeField] private DialogueManager dialogueManager;
    [SerializeField] private PlayerController player;
    [SerializeField] private PlayerCombat playerCombat;
    [SerializeField] private Rigidbody2D playerBody;
    [SerializeField] private Collider2D playerCollider;

    [Header("UI / existing UI_Canvas")]
    [SerializeField] private CanvasGroup panelGroup;
    [SerializeField] private Image backdrop;
    [SerializeField] private TMP_Text headerText;
    [SerializeField] private TMP_Text bodyText;
    [SerializeField] private TMP_Text hintText;
    [SerializeField] private TMP_Text interactionPrompt;
    [SerializeField] private Button releaseButton;
    [SerializeField] private Button sealButton;
    [SerializeField] private TMP_Text releaseButtonLabel;
    [SerializeField] private TMP_Text sealButtonLabel;
    [SerializeField] private Button returnToTitleButton;
    [SerializeField] private Button restartWorldButton;

    [Header("Established chamber state")]
    [SerializeField] private bool enteredChamber;
    [SerializeField] private bool sourceTracesRead;
    [SerializeField] private bool anchorPatternRead;
    [SerializeField] private bool releasePreviewSeen;
    [SerializeField] private bool sealPreviewSeen;
    [SerializeField] private bool endingCommitted;

    public bool ReleasePreviewSeen => releasePreviewSeen;
    public bool SealPreviewSeen => sealPreviewSeen;
    public bool EndingCommitted => endingCommitted;
    public bool EnteredChamber => enteredChamber;
    public bool CanDisplayMap => mode == Mode.Exploring && !endingCommitted;

    public bool SourceTracesRead => sourceTracesRead;
    public bool AnchorPatternRead => anchorPatternRead;
    public event Action StateChanged;

    private enum Mode { Exploring, Slides, Selecting, EndCard }
    private Mode mode = Mode.Exploring;
    private PlayerControls controls;
    private BellChamberInteractable nearbyObject;
    private BellChamberInteractable[] chamberSites;
    private BellChamberSite nearbySite;
    private string[] slideKeys;
    private int slideIndex;
    private Action onSlidesFinished;
    private float nextInputTime;
    private int selectedEnding; // 0 = Release; 1 = Seal
    private int selectedEndAction; // 0 = title; 1 = restart
    private bool horizontalButtonHeld;
    private bool frozen;
    private bool controllerWasEnabled;
    private bool combatWasEnabled;
    private bool bodyWasSimulated;
    private bool colliderWasEnabled;
    private LocalizedString headerString;
    private LocalizedString bodyString;
    private LocalizedString hintString;
    private LocalizedString promptString;
    private LocalizedString releaseString;
    private LocalizedString sealString;

    private static readonly string[] ChamberMemory =
    {
        "r12.memory.01", "r12.memory.02", "r12.memory.03",
        "r12.memory.04", "r12.memory.05", "r12.memory.06"
    };
    private static readonly string[] SourceTraces =
    {
        "r12.source.01", "r12.source.02", "r12.source.03"
    };
    private static readonly string[] AnchorPattern =
    {
        "r12.anchor.01", "r12.anchor.02", "r12.anchor.03"
    };
    private static readonly string[] PreviewRelease =
    {
        "r12.preview.release.01", "r12.preview.release.02",
        "r12.preview.release.03", "r12.preview.release.04"
    };
    private static readonly string[] PreviewSeal =
    {
        "r12.preview.seal.01", "r12.preview.seal.02",
        "r12.preview.seal.03", "r12.preview.seal.04"
    };
    private static readonly string[] EndingRelease =
    {
        "r12.ending.release.01", "r12.ending.release.02", "r12.ending.release.03",
        "r12.ending.release.04", "r12.ending.release.05", "r12.ending.release.06",
        "r12.ending.release.07", "r12.ending.release.08", "r12.ending.release.09",
        "r12.ending.release.10", "r12.ending.release.11", "r12.ending.release.12",
        "r12.ending.release.13"
    };
    private static readonly string[] EndingSeal =
    {
        "r12.ending.seal.01", "r12.ending.seal.02", "r12.ending.seal.03",
        "r12.ending.seal.04", "r12.ending.seal.05", "r12.ending.seal.06",
        "r12.ending.seal.07", "r12.ending.seal.08", "r12.ending.seal.09",
        "r12.ending.seal.10", "r12.ending.seal.11", "r12.ending.seal.12",
        "r12.ending.seal.13", "r12.ending.seal.14", "r12.ending.seal.15",
        "r12.ending.seal.16"
    };

    private void Awake()
    {
        if (echoMemoryIII == null) echoMemoryIII = FindFirstObjectByType<BellKeeperEchoMemoryIII>();
        if (dialogueManager == null) dialogueManager = FindFirstObjectByType<DialogueManager>();
        if (player == null) player = FindFirstObjectByType<PlayerController>();
        if (player != null)
        {
            if (playerCombat == null) playerCombat = player.GetComponent<PlayerCombat>();
            if (playerBody == null) playerBody = player.GetComponent<Rigidbody2D>();
            if (playerCollider == null) playerCollider = player.GetComponent<Collider2D>();
        }
        controls = new PlayerControls();
        chamberSites = FindObjectsByType<BellChamberInteractable>(FindObjectsSortMode.None);
        SetPanel(false);
        SetChoiceButtons(false);
        SetEndButtons(false);
        if (interactionPrompt != null) interactionPrompt.gameObject.SetActive(false);
    }

    private void OnEnable()
    {
        controls?.Gameplay.Enable();
        if (releaseButton != null) releaseButton.onClick.AddListener(ChooseRelease);
        if (sealButton != null) sealButton.onClick.AddListener(ChooseSeal);
        if (returnToTitleButton != null) returnToTitleButton.onClick.AddListener(ReturnToTitle);
        if (restartWorldButton != null) restartWorldButton.onClick.AddListener(RestartWorld);
    }

    private void OnDisable()
    {
        if (releaseButton != null) releaseButton.onClick.RemoveListener(ChooseRelease);
        if (sealButton != null) sealButton.onClick.RemoveListener(ChooseSeal);
        if (returnToTitleButton != null) returnToTitleButton.onClick.RemoveListener(ReturnToTitle);
        if (restartWorldButton != null) restartWorldButton.onClick.RemoveListener(RestartWorld);
        controls?.Gameplay.Disable();
        ClearAllLocalization();
        RestoreActor();
    }

    private void OnDestroy()
    {
        controls?.Dispose();
        controls = null;
    }

    public void EnterChamber(PlayerController actor)
    {
        if (actor == null || actor != player || enteredChamber || endingCommitted) return;
        if (echoMemoryIII == null || !echoMemoryIII.Completed) return;
        enteredChamber = true;
        ShowSlides("ui.bell_chamber.header.memory", ChamberMemory, () => RefreshPrompt());
        StateChanged?.Invoke();
    }

    private void Update()
    {
        if (controls == null || !enteredChamber || endingCommitted && mode == Mode.Exploring)
            return;
        if (mode == Mode.Exploring) RefreshNearbySite();

        bool interact = controls.Gameplay.Interact.WasPressedThisFrame();
        bool jump = controls.Gameplay.Jump.WasPressedThisFrame();

        if (mode == Mode.Slides)
        {
            if ((interact || jump) && Time.unscaledTime >= nextInputTime)
                NextSlide();
            return;
        }
        if (mode == Mode.Selecting)
        {
            float axis = controls.Gameplay.Move.ReadValue<Vector2>().x;
            if (Mathf.Abs(axis) < 0.40f) horizontalButtonHeld = false;
            else if (!horizontalButtonHeld)
            {
                horizontalButtonHeld = true;
                selectedEnding = axis > 0f ? 1 : 0;
                UpdateSelectionAppearance();
            }
            if ((interact || jump) && Time.unscaledTime >= nextInputTime)
            {
                if (selectedEnding == 0) ChooseRelease();
                else ChooseSeal();
            }
            return;
        }
        if (mode == Mode.EndCard)
        {
            float axis = controls.Gameplay.Move.ReadValue<Vector2>().x;
            if (Mathf.Abs(axis) < 0.40f) horizontalButtonHeld = false;
            else if (!horizontalButtonHeld)
            {
                horizontalButtonHeld = true;
                selectedEndAction = axis > 0f ? 1 : 0;
                UpdateEndSelection();
            }
            if ((interact || jump) && Time.unscaledTime >= nextInputTime)
            {
                if (selectedEndAction == 0 && returnToTitleButton != null &&
                    returnToTitleButton.gameObject.activeInHierarchy && returnToTitleButton.interactable)
                    ReturnToTitle();
                else if (selectedEndAction == 1 && restartWorldButton != null &&
                    restartWorldButton.gameObject.activeInHierarchy && restartWorldButton.interactable)
                    RestartWorld();
            }
            return;
        }
        if (!interact || nearbyObject == null || echoMemoryIII == null || !echoMemoryIII.Completed)
            return;
        if (dialogueManager != null && dialogueManager.IsDialogueOpen) return;

        switch (nearbySite)
        {
            case BellChamberSite.SourceTraces:
                ShowSlides("ui.bell_chamber.header.source", SourceTraces, () =>
                {
                    sourceTracesRead = true;
                    RefreshPrompt();
                });
                break;
            case BellChamberSite.AnchorPattern:
                if (!sourceTracesRead) break;
                ShowSlides("ui.bell_chamber.header.anchor", AnchorPattern, () =>
                {
                    anchorPatternRead = true;
                    RefreshPrompt();
                });
                break;
            case BellChamberSite.PreviewRelease:
                if (!anchorPatternRead) break;
                ShowSlides("ui.bell_chamber.header.preview_release", PreviewRelease, () =>
                {
                    releasePreviewSeen = true;
                    RefreshPrompt();
                });
                break;
            case BellChamberSite.PreviewSeal:
                if (!anchorPatternRead) break;
                ShowSlides("ui.bell_chamber.header.preview_seal", PreviewSeal, () =>
                {
                    sealPreviewSeen = true;
                    RefreshPrompt();
                });
                break;
            case BellChamberSite.FinalDecision:
                if (releasePreviewSeen && sealPreviewSeen) OpenChoice();
                break;
        }
    }

    private void ShowSlides(string titleKey, string[] keys, Action finished)
    {
        if (keys == null || keys.Length == 0 || mode == Mode.EndCard) return;
        FreezeActor();
        mode = Mode.Slides;
        slideKeys = keys;
        slideIndex = 0;
        onSlidesFinished = finished;
        nextInputTime = Time.unscaledTime + 0.25f;
        if (backdrop != null) backdrop.color = new Color32(12, 24, 38, 243);
        SetPanel(true);
        SetChoiceButtons(false);
        SetEndButtons(false);
        if (interactionPrompt != null) interactionPrompt.gameObject.SetActive(false);
        SetHeader(titleKey);
        SetBody(slideKeys[0]);
        SetHint("ui.bell_chamber.advance");
    }

    private void NextSlide()
    {
        nextInputTime = Time.unscaledTime + 0.18f;
        slideIndex++;
        if (slideIndex < slideKeys.Length)
        {
            SetBody(slideKeys[slideIndex]);
            return;
        }
        Action finished = onSlidesFinished;
        onSlidesFinished = null;
        if (endingCommitted)
        {
            mode = Mode.EndCard;
            SetHint("ui.bell_chamber.end.navigation");
            SetEndButtons(true);
            selectedEndAction = returnToTitleButton != null && returnToTitleButton.gameObject.activeInHierarchy ? 0 : 1;
            horizontalButtonHeld = true;
            nextInputTime = Time.unscaledTime + 0.25f;
            UpdateEndSelection();
            return;
        }
        mode = Mode.Exploring;
        SetPanel(false);
        RestoreActor();
        finished?.Invoke();
        StateChanged?.Invoke();
        RefreshPrompt();
    }

    private void OpenChoice()
    {
        FreezeActor();
        mode = Mode.Selecting;
        selectedEnding = 0;
        horizontalButtonHeld = false;
        nextInputTime = Time.unscaledTime + 0.27f;
        SetPanel(true);
        SetChoiceButtons(true);
        SetEndButtons(false);
        if (interactionPrompt != null) interactionPrompt.gameObject.SetActive(false);
        SetHeader("ui.bell_chamber.header.choice");
        SetLocalized(ref bodyString, "UI", "ui.bell_chamber.choice.costs", OnBody);
        SetHint("ui.bell_chamber.choice.hint");
        SetLocalized(ref releaseString, "UI", "ui.bell_chamber.choice.release", OnReleaseLabel);
        SetLocalized(ref sealString, "UI", "ui.bell_chamber.choice.seal", OnSealLabel);
        UpdateSelectionAppearance();
    }

    private void UpdateSelectionAppearance()
    {
        Image a = releaseButton != null ? releaseButton.GetComponent<Image>() : null;
        Image b = sealButton != null ? sealButton.GetComponent<Image>() : null;
        if (a != null) a.color = selectedEnding == 0
            ? new Color32(61, 119, 145, 255) : new Color32(32, 51, 69, 255);
        if (b != null) b.color = selectedEnding == 1
            ? new Color32(66, 137, 112, 255) : new Color32(32, 51, 69, 255);
        Button target = selectedEnding == 0 ? releaseButton : sealButton;
        if (EventSystem.current != null && target != null)
            EventSystem.current.SetSelectedGameObject(target.gameObject);
    }

    public void ChooseRelease()
    {
        if (mode != Mode.Selecting || endingCommitted || !releasePreviewSeen || !sealPreviewSeen)
            return;
        BeginEnding(true);
    }

    public void ChooseSeal()
    {
        if (mode != Mode.Selecting || endingCommitted || !releasePreviewSeen || !sealPreviewSeen)
            return;
        BeginEnding(false);
    }

    private void BeginEnding(bool release)
    {
        endingCommitted = true;
        mode = Mode.Exploring;
        ShowSlides(release ? "ui.bell_chamber.header.ending_release" :
            "ui.bell_chamber.header.ending_seal", release ? EndingRelease : EndingSeal, null);
        if (backdrop != null) backdrop.color = release
            ? new Color32(17, 39, 51, 255) : new Color32(13, 48, 43, 255);
    }

    private void RefreshNearbySite()
    {
        BellChamberInteractable nearest = null;
        float nearestDistance = float.PositiveInfinity;

        if (player != null && playerCollider != null && playerCollider.enabled)
        {
            Bounds playerBounds = playerCollider.bounds;
            foreach (BellChamberInteractable candidate in chamberSites)
            {
                if (candidate == null || !candidate.isActiveAndEnabled) continue;

                Collider2D interactionArea = candidate.InteractionCollider;
                if (interactionArea == null || !interactionArea.enabled ||
                    !interactionArea.bounds.Intersects(playerBounds)) continue;

                float distance = (candidate.transform.position - player.transform.position).sqrMagnitude;
                if (distance >= nearestDistance) continue;

                nearest = candidate;
                nearestDistance = distance;
            }
        }

        if (nearest == nearbyObject) return;
        nearbyObject = nearest;
        if (nearest != null) nearbySite = nearest.Site;
        RefreshPrompt();
    }

    private void RefreshPrompt()
    {
        if (interactionPrompt == null) return;
        bool show = mode == Mode.Exploring && enteredChamber && nearbyObject != null &&
            echoMemoryIII != null && echoMemoryIII.Completed && !endingCommitted;
        interactionPrompt.gameObject.SetActive(show);
        if (!show)
        {
            ClearLocalized(ref promptString, OnPrompt);
            return;
        }
        string key = nearbySite switch
        {
            BellChamberSite.SourceTraces => "ui.bell_chamber.prompt.source",
            BellChamberSite.AnchorPattern => sourceTracesRead
                ? "ui.bell_chamber.prompt.anchor" : "ui.bell_chamber.prompt.first_source",
            BellChamberSite.PreviewRelease => anchorPatternRead
                ? "ui.bell_chamber.prompt.release" : "ui.bell_chamber.prompt.first_anchor",
            BellChamberSite.PreviewSeal => anchorPatternRead
                ? "ui.bell_chamber.prompt.seal" : "ui.bell_chamber.prompt.first_anchor",
            _ => releasePreviewSeen && sealPreviewSeen
                ? "ui.bell_chamber.prompt.choose" : "ui.bell_chamber.prompt.both_previews"
        };
        SetLocalized(ref promptString, "UI", key, OnPrompt);
    }

    private void SetPanel(bool visible)
    {
        if (panelGroup == null) return;
        panelGroup.alpha = visible ? 1f : 0f;
        panelGroup.interactable = visible;
        panelGroup.blocksRaycasts = visible;
    }

    private void SetChoiceButtons(bool enabled)
    {
        if (releaseButton != null) releaseButton.gameObject.SetActive(enabled);
        if (sealButton != null) sealButton.gameObject.SetActive(enabled);
    }

    private void SetEndButtons(bool enabled)
    {
        if (returnToTitleButton != null)
            returnToTitleButton.gameObject.SetActive(enabled && Application.CanStreamedLevelBeLoaded("MainMenu"));
        if (restartWorldButton != null) restartWorldButton.gameObject.SetActive(enabled);
    }

    private void UpdateEndSelection()
    {
        bool titleAvailable = returnToTitleButton != null && returnToTitleButton.gameObject.activeInHierarchy;
        bool restartAvailable = restartWorldButton != null && restartWorldButton.gameObject.activeInHierarchy;
        if (!titleAvailable && restartAvailable) selectedEndAction = 1;
        if (!restartAvailable && titleAvailable) selectedEndAction = 0;
        ApplyEndButtonColor(returnToTitleButton, selectedEndAction == 0);
        ApplyEndButtonColor(restartWorldButton, selectedEndAction == 1);
        Button target = selectedEndAction == 0 ? returnToTitleButton : restartWorldButton;
        if (EventSystem.current != null && target != null && target.gameObject.activeInHierarchy)
            EventSystem.current.SetSelectedGameObject(target.gameObject);
    }

    private static void ApplyEndButtonColor(Button button, bool selected)
    {
        if (button == null) return;
        // Identical focus treatment for both choices; it also remains visible
        // when the EventSystem's color transition is not configured.
        if (button.targetGraphic != null)
            button.targetGraphic.color = selected ? new Color32(70, 123, 130, 255) : new Color32(16, 27, 40, 255);
    }

    private void FreezeActor()
    {
        if (frozen || player == null) return;
        controllerWasEnabled = player.enabled;
        combatWasEnabled = playerCombat != null && playerCombat.enabled;
        bodyWasSimulated = playerBody != null && playerBody.simulated;
        colliderWasEnabled = playerCollider != null && playerCollider.enabled;
        player.enabled = false;
        if (playerCombat != null) playerCombat.enabled = false;
        if (playerBody != null)
        {
            playerBody.linearVelocity = Vector2.zero;
            playerBody.simulated = false;
        }
        if (playerCollider != null) playerCollider.enabled = false;
        frozen = true;
    }

    private void RestoreActor()
    {
        if (!frozen) return;
        if (playerBody != null)
        {
            playerBody.simulated = bodyWasSimulated;
            playerBody.linearVelocity = Vector2.zero;
        }
        if (playerCollider != null) playerCollider.enabled = colliderWasEnabled;
        if (player != null) player.enabled = controllerWasEnabled;
        if (playerCombat != null) playerCombat.enabled = combatWasEnabled;
        frozen = false;
    }

    private void SetLocalized(ref LocalizedString handle, string table, string key, LocalizedString.ChangeHandler callback)
    {
        ClearLocalized(ref handle, callback);
        handle = new LocalizedString(table, key);
        handle.StringChanged += callback;
    }

    private void ClearLocalized(ref LocalizedString handle, LocalizedString.ChangeHandler callback)
    {
        if (handle != null) handle.StringChanged -= callback;
        handle = null;
    }

    private void SetHeader(string key) => SetLocalized(ref headerString, "UI", key, OnHeader);
    private void SetBody(string key) => SetLocalized(ref bodyString, "Dialogue", key, OnBody);
    private void SetHint(string key) => SetLocalized(ref hintString, "UI", key, OnHint);
    private void OnHeader(string s) { if (headerText != null) headerText.text = s; }
    private void OnBody(string s) { if (bodyText != null) bodyText.text = s; }
    private void OnHint(string s) { if (hintText != null) hintText.text = s; }
    private void OnPrompt(string s) { if (interactionPrompt != null) interactionPrompt.text = s; }
    private void OnReleaseLabel(string s) { if (releaseButtonLabel != null) releaseButtonLabel.text = s; }
    private void OnSealLabel(string s) { if (sealButtonLabel != null) sealButtonLabel.text = s; }

    private void ClearAllLocalization()
    {
        ClearLocalized(ref headerString, OnHeader);
        ClearLocalized(ref bodyString, OnBody);
        ClearLocalized(ref hintString, OnHint);
        ClearLocalized(ref promptString, OnPrompt);
        ClearLocalized(ref releaseString, OnReleaseLabel);
        ClearLocalized(ref sealString, OnSealLabel);
    }

    public void RestoreProgress(bool chamberEntered, bool sourceRead,
        bool anchorRead, bool releaseSeen, bool sealSeen)
    {
        enteredChamber = chamberEntered;
        sourceTracesRead = sourceRead;
        anchorPatternRead = anchorRead;
        releasePreviewSeen = releaseSeen;
        sealPreviewSeen = sealSeen;
        endingCommitted = false;
        mode = Mode.Exploring;
        SetPanel(false);
        SetChoiceButtons(false);
        SetEndButtons(false);
        RestoreActor();
        RefreshPrompt();
    }

    public void ReturnToTitle()
    {
        if (mode != Mode.EndCard) return;
        if (Application.CanStreamedLevelBeLoaded("MainMenu"))
            SceneManager.LoadScene("MainMenu");
    }

    public void RestartWorld()
    {
        if (mode != Mode.EndCard) return;
        SaveManager.DeleteSave();
        GameSession.BeginNewGame();
        SceneManager.LoadScene("World");
    }
}

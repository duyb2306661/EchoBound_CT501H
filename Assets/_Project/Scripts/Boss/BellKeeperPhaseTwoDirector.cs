using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Localization;

[DisallowMultipleComponent]
public sealed class BellKeeperPhaseTwoDirector : MonoBehaviour
{
    [Header("Boss and Canonical Dialogue")]
    [SerializeField] private BossController boss;
    [SerializeField] private DialogueManager dialogueManager;
    [SerializeField] private DialogueTrigger phaseDialogueTrigger;
    [SerializeField] private DialogueData phaseConversation;

    [Header("Player and View")]
    [SerializeField] private PlayerController playerController;
    [SerializeField] private PlayerCombat playerCombat;
    [SerializeField] private BellKeeperCameraShake cameraShake;

    [Header("Audio Sources")]
    [SerializeField] private AudioSource musicSource;
    [SerializeField] private AudioClip musicClip;
    [SerializeField] private AudioSource bellSource;
    [SerializeField] private AudioClip bellPulseClip;

    [Header("Memory Fragments UI")]
    [SerializeField] private CanvasGroup memoryFragmentGroup;
    [SerializeField] private TMP_Text memoryFragmentText;

    [Header("Phase 2 Presentation")]
    [SerializeField, Min(0.1f)] private float staggerSeconds = 1.15f;
    [SerializeField, Min(0.1f)] private float memoryFragmentDuration = 2.5f;
    [SerializeField, Range(0f, 1f)] private float musicVolume = 0.33f;

    private Coroutine transitionRoutine;
    private Coroutine fragmentRoutine;
    private LocalizedString fragmentLocalization;
    private bool transitionDialogueCompleted;
    private bool phaseTwoActive;
    private bool storedPlayerControls;
    private bool playerControllerWasEnabled;
    private bool playerCombatWasEnabled;
    private int fragmentIndex;

    private void Awake()
    {
        if (boss == null) boss = FindFirstObjectByType<BossController>();
        if (dialogueManager == null) dialogueManager = FindFirstObjectByType<DialogueManager>();
        if (playerController == null) playerController = FindFirstObjectByType<PlayerController>();
        if (playerCombat == null && playerController != null)
            playerCombat = playerController.GetComponent<PlayerCombat>();
        if (memoryFragmentGroup != null) memoryFragmentGroup.alpha = 0f;
    }

    private void OnEnable()
    {
        if (boss != null)
        {
            boss.PhaseChanged += OnPhaseChanged;
            boss.GuardReturned += OnGuardReturned;
            boss.AttackExecuted += OnAttackExecuted;
            boss.Defeated += OnBossDefeated;
        }
        if (phaseDialogueTrigger != null)
            phaseDialogueTrigger.ConversationCompleted += OnPhaseDialogueCompleted;
    }

    private void OnDisable()
    {
        if (boss != null)
        {
            boss.PhaseChanged -= OnPhaseChanged;
            boss.GuardReturned -= OnGuardReturned;
            boss.AttackExecuted -= OnAttackExecuted;
            boss.Defeated -= OnBossDefeated;
        }
        if (phaseDialogueTrigger != null)
            phaseDialogueTrigger.ConversationCompleted -= OnPhaseDialogueCompleted;
        CleanupPresentation();
    }

    private void OnPhaseChanged(int nextPhase)
    {
        if (nextPhase == 1)
        {
            CleanupPresentation();
            return;
        }
        if (nextPhase == 2 && !phaseTwoActive)
        {
            phaseTwoActive = true;
            fragmentIndex = 0;
            transitionDialogueCompleted = false;
            transitionRoutine = StartCoroutine(PhaseTwoTransitionRoutine());
        }
    }

    private IEnumerator PhaseTwoTransitionRoutine()
    {
        LockPlayerControls();
        if (cameraShake != null) cameraShake.Shake(0.65f, 0.23f);
        if (bellSource != null && bellPulseClip != null)
            bellSource.PlayOneShot(bellPulseClip, 0.85f);

        if (musicSource != null && musicClip != null)
        {
            musicSource.clip = musicClip;
            musicSource.loop = true;
            musicSource.playOnAwake = false;
            musicSource.volume = musicVolume;
            musicSource.Play();
        }

        yield return EchoMemoryPresentation.WaitForBeat(staggerSeconds);
        if (phaseDialogueTrigger == null || phaseConversation == null ||
            dialogueManager == null || !phaseConversation.HasContent())
        {
            Debug.LogError("Bell Keeper Phase 2 conversation references require assignment.", this);
            CleanupPresentation();
            yield break;
        }

        phaseDialogueTrigger.SetConversationOverride(phaseConversation);
        while (phaseTwoActive && !transitionDialogueCompleted)
        {
            if (!dialogueManager.IsDialogueOpen)
                dialogueManager.StartDialogue(phaseDialogueTrigger);
            yield return new WaitForSeconds(0.30f);
        }
        if (!phaseTwoActive) yield break;
        phaseDialogueTrigger.ClearConversationOverride();
        RestorePlayerControls();
        if (boss != null) boss.CompletePhaseTwoTransition();
        transitionRoutine = null;
    }

    private void OnPhaseDialogueCompleted(DialogueTrigger source)
    {
        if (source == phaseDialogueTrigger && phaseTwoActive)
            transitionDialogueCompleted = true;
    }

    private void OnGuardReturned(int count)
    {
        if (!phaseTwoActive || count <= 0 || fragmentIndex >= 3) return;
        fragmentIndex++;
        string key = "ui.boss.phase2.fragment.0" + fragmentIndex;
        if (fragmentRoutine != null) StopCoroutine(fragmentRoutine);
        fragmentRoutine = StartCoroutine(ShowMemoryFragment(key));
    }

    private IEnumerator ShowMemoryFragment(string localizationKey)
    {
        if (memoryFragmentGroup == null || memoryFragmentText == null) yield break;
        ClearFragmentLocalization();
        fragmentLocalization = new LocalizedString("UI", localizationKey);
        fragmentLocalization.StringChanged += OnFragmentLocalizationChanged;
        memoryFragmentGroup.alpha = 1f;
        yield return new WaitForSeconds(memoryFragmentDuration);
        memoryFragmentGroup.alpha = 0f;
        ClearFragmentLocalization();
        fragmentRoutine = null;
    }

    private void OnFragmentLocalizationChanged(string localizedValue)
    {
        if (memoryFragmentText != null) memoryFragmentText.text = localizedValue;
    }

    private void ClearFragmentLocalization()
    {
        if (fragmentLocalization == null) return;
        fragmentLocalization.StringChanged -= OnFragmentLocalizationChanged;
        fragmentLocalization = null;
    }

    private void OnAttackExecuted(BellKeeperAttackKind kind)
    {
        if (!phaseTwoActive || cameraShake == null) return;
        switch (kind)
        {
            case BellKeeperAttackKind.Rush:
                cameraShake.Shake(0.18f, 0.075f);
                break;
            case BellKeeperAttackKind.Slash:
                cameraShake.Shake(0.15f, 0.055f);
                break;
            case BellKeeperAttackKind.FallingEcho:
                cameraShake.Shake(0.28f, 0.14f);
                break;
        }
    }

    private void LockPlayerControls()
    {
        if (storedPlayerControls) return;
        playerControllerWasEnabled = playerController != null && playerController.enabled;
        playerCombatWasEnabled = playerCombat != null && playerCombat.enabled;
        storedPlayerControls = true;
        if (playerController != null) playerController.enabled = false;
        if (playerCombat != null) playerCombat.enabled = false;
        if (playerController != null)
        {
            Rigidbody2D rb = playerController.GetComponent<Rigidbody2D>();
            if (rb != null) rb.linearVelocityX = 0f;
        }
    }

    private void RestorePlayerControls()
    {
        if (!storedPlayerControls) return;
        storedPlayerControls = false;
        Health health = playerController != null ? playerController.GetComponent<Health>() : null;
        if (health != null && health.IsDead) return;
        if (playerController != null) playerController.enabled = playerControllerWasEnabled;
        if (playerCombat != null) playerCombat.enabled = playerCombatWasEnabled;
    }

    private void OnBossDefeated()
    {
        CleanupPresentation();
    }

    private void CleanupPresentation()
    {
        phaseTwoActive = false;
        transitionDialogueCompleted = false;
        if (transitionRoutine != null) StopCoroutine(transitionRoutine);
        if (fragmentRoutine != null) StopCoroutine(fragmentRoutine);
        transitionRoutine = null;
        fragmentRoutine = null;
        if (phaseDialogueTrigger != null) phaseDialogueTrigger.ClearConversationOverride();
        ClearFragmentLocalization();
        if (memoryFragmentGroup != null) memoryFragmentGroup.alpha = 0f;
        if (musicSource != null) musicSource.Stop();
        if (bellSource != null) bellSource.Stop();
        RestorePlayerControls();
    }
}

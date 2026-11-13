using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(BoxCollider2D))]
public sealed class BossArenaTrigger : MonoBehaviour
{
    [Header("Encounter")]
    [SerializeField] private BossController boss;
    [SerializeField] private BossHUD bossHUD;
    [SerializeField] private GameObject westSeal;
    [SerializeField] private GameObject eastSeal;

    [Header("Canonical Intro")]
    [SerializeField] private DialogueManager dialogueManager;
    [SerializeField] private DialogueTrigger introDialogueTrigger;
    [SerializeField] private DialogueData introConversation;
    [SerializeField] private Health playerHealth;

    [Header("Runtime State")]
    [SerializeField] private bool arenaLocked;
    [SerializeField] private bool introCompleted;
    [SerializeField] private bool encounterCleared;
    [SerializeField] private bool echoMemoryIIICompleted;

    public bool ArenaLocked => arenaLocked;
    public bool EncounterCleared => encounterCleared;
    public bool EchoMemoryIIICompleted => echoMemoryIIICompleted;

    private float nextIntroAttemptTime;

    private void Awake()
    {
        if (dialogueManager == null)
            dialogueManager = FindFirstObjectByType<DialogueManager>();
        if (playerHealth == null)
        {
            PlayerController actor = FindFirstObjectByType<PlayerController>();
            if (actor != null) playerHealth = actor.GetComponent<Health>();
        }
        ApplySeals(false, true);
        if (bossHUD != null) bossHUD.Hide();
    }

    private void OnEnable()
    {
        if (boss != null) boss.Defeated += HandleBossDefeated;
        if (playerHealth != null) playerHealth.Died += HandlePlayerDeath;
        if (introDialogueTrigger != null)
            introDialogueTrigger.ConversationCompleted += HandleIntroCompleted;
    }

    private void OnDisable()
    {
        if (boss != null) boss.Defeated -= HandleBossDefeated;
        if (playerHealth != null) playerHealth.Died -= HandlePlayerDeath;
        if (introDialogueTrigger != null)
            introDialogueTrigger.ConversationCompleted -= HandleIntroCompleted;
    }

    private void Reset()
    {
        GetComponent<BoxCollider2D>().isTrigger = true;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (arenaLocked || encounterCleared) return;
        PlayerController actor = other.GetComponentInParent<PlayerController>();
        if (actor == null) return;

        if (boss == null || bossHUD == null || dialogueManager == null ||
            introDialogueTrigger == null || introConversation == null ||
            !introConversation.HasContent())
        {
            Debug.LogError("Bell Keeper encounter references require assignment.", this);
            return;
        }

        arenaLocked = true;
        introCompleted = false;
        ApplySeals(true, true);
        nextIntroAttemptTime = 0f;
        TryBeginIntro();
    }

    private void Update()
    {
        if (arenaLocked && !introCompleted && dialogueManager != null &&
            !dialogueManager.IsDialogueOpen && Time.unscaledTime >= nextIntroAttemptTime)
            TryBeginIntro();
    }

    private void TryBeginIntro()
    {
        if (dialogueManager == null || dialogueManager.IsDialogueOpen ||
            introDialogueTrigger == null || introConversation == null)
            return;
        nextIntroAttemptTime = Time.unscaledTime + 0.35f;
        introDialogueTrigger.SetConversationOverride(introConversation);
        dialogueManager.StartDialogue(introDialogueTrigger);
    }

    private void HandleIntroCompleted(DialogueTrigger source)
    {
        if (source != introDialogueTrigger || !arenaLocked || introCompleted) return;
        introCompleted = true;
        introDialogueTrigger.ClearConversationOverride();
        introDialogueTrigger.enabled = false;
        bossHUD.Show();
        boss.ActivateEncounter();
    }

    private void HandlePlayerDeath()
    {
        if (!arenaLocked || encounterCleared) return;
        arenaLocked = false;
        introCompleted = false;
        if (introDialogueTrigger != null)
        {
            introDialogueTrigger.ClearConversationOverride();
            introDialogueTrigger.enabled = true;
        }
        ApplySeals(false, true);
        if (bossHUD != null) bossHUD.Hide();
        if (boss != null) boss.ResetEncounter();
    }

    private void HandleBossDefeated()
    {
        encounterCleared = true;
        arenaLocked = false;
        ApplySeals(false, true);
        if (bossHUD != null) bossHUD.Hide();
    }

    public void ReleaseBellChamberAfterEchoMemoryIII()
    {
        if (!encounterCleared) return;
        echoMemoryIIICompleted = true;
        ApplySeals(false, false);
    }

    public void RestoreClearedForSave(bool memoryIIICompleted)
    {
        encounterCleared = true;
        arenaLocked = false;
        introCompleted = true;
        echoMemoryIIICompleted = memoryIIICompleted;
        if (introDialogueTrigger != null)
        {
            introDialogueTrigger.ClearConversationOverride();
            introDialogueTrigger.enabled = false;
        }
        if (bossHUD != null) bossHUD.Hide();
        ApplySeals(false, !memoryIIICompleted);
    }

    private void ApplySeals(bool westClosed, bool eastClosed)
    {
        if (westSeal != null) westSeal.SetActive(westClosed);
        if (eastSeal != null) eastSeal.SetActive(eastClosed);
    }
}

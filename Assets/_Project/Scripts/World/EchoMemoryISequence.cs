using System;
using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public sealed class EchoMemoryISequence : MonoBehaviour
{
    [Header("Scene References")]
    [SerializeField] private EchoMemoryPresentation presentation;
    [SerializeField] private DialogueManager dialogueManager;
    [SerializeField] private PlayerController player;
    [SerializeField] private PlayerCombat playerCombat;
    [SerializeField] private Rigidbody2D playerBody;
    [SerializeField] private Collider2D playerCollider;

    [Header("Timing")]
    [SerializeField, Min(0.05f)] private float fadeSeconds = 0.28f;
    [SerializeField, Min(0.05f)] private float warningSeconds = 0.80f;
    [SerializeField, Min(0.05f)] private float crossingSeconds = 1.45f;
    [SerializeField, Min(0.05f)] private float coreSeconds = 0.75f;
    [SerializeField, Min(0.05f)] private float voiceSeconds = 1.20f;
    [SerializeField, Min(0.05f)] private float silenceSeconds = 0.55f;

    [Header("Story State")]
    [SerializeField] private bool completed;
    [SerializeField] private bool playing;

    private bool controlPreviouslyEnabled;
    private bool combatPreviouslyEnabled;
    private bool physicsPreviouslyEnabled;
    private bool colliderPreviouslyEnabled;
    private bool frozen;

    public bool Completed => completed;
    public bool Playing => playing;
    public event Action MemoryCompleted;

    private EchoDashShrine shrine;
    private Coroutine scheduledSequence;

    private void Awake()
    {
        if (dialogueManager == null)
            dialogueManager = FindFirstObjectByType<DialogueManager>();
        if (player == null)
            player = FindFirstObjectByType<PlayerController>();
    }

    private void OnEnable()
    {
        shrine = FindFirstObjectByType<EchoDashShrine>();
        if (shrine == null) return;

        shrine.DashAwakened += HandleDashAwakened;
        if (shrine.Activated && player != null && player.DashUnlocked)
            ScheduleSequence(player);
    }

    private void HandleDashAwakened(PlayerController actor)
    {
        ScheduleSequence(actor);
    }

    private void ScheduleSequence(PlayerController actor)
    {
        if (completed || playing || scheduledSequence != null || actor == null)
            return;

        player = actor;
        playerCombat = actor.GetComponent<PlayerCombat>();
        playerBody = actor.GetComponent<Rigidbody2D>();
        playerCollider = actor.GetComponent<Collider2D>();
        scheduledSequence = StartCoroutine(BeginAfterDashAwakening());
    }

    private IEnumerator BeginAfterDashAwakening()
    {
        yield return null;
        while (dialogueManager != null && dialogueManager.IsDialogueOpen)
            yield return null;

        scheduledSequence = null;
        if (completed || playing || player == null || presentation == null)
            yield break;

        yield return PlayMemory();
    }

    private IEnumerator PlayMemory()
    {
        playing = true;
        FreezeActor();
        presentation.SetOpacity(0f);
        presentation.ClearCaption();
        presentation.ShowVisualPhase(EchoMemoryVisualPhase.Warning);
        yield return Fade(0f, 1f);
        yield return EchoMemoryPresentation.WaitForBeat(warningSeconds);

        presentation.ShowVisualPhase(EchoMemoryVisualPhase.CrossingPaths);
        yield return EchoMemoryPresentation.WaitForBeat(crossingSeconds);

        presentation.ShowVisualPhase(EchoMemoryVisualPhase.CoreRemoval);
        yield return EchoMemoryPresentation.WaitForBeat(coreSeconds);

        presentation.ShowCaption("echo.memory.i.voice.01");
        yield return EchoMemoryPresentation.WaitForBeat(voiceSeconds);
        presentation.ShowCaption("echo.memory.i.voice.02");
        yield return EchoMemoryPresentation.WaitForBeat(voiceSeconds + 0.20f);
        presentation.ShowCaption("echo.memory.i.voice.03");
        yield return EchoMemoryPresentation.WaitForBeat(voiceSeconds);

        presentation.ShowVisualPhase(EchoMemoryVisualPhase.Silence);
        presentation.ClearCaption();
        yield return EchoMemoryPresentation.WaitForBeat(silenceSeconds);
        yield return Fade(1f, 0f);
        RestoreActor();
        completed = true;
        playing = false;
        MemoryCompleted?.Invoke();
        Debug.Log("Echo Memory I completed at the Echo Shrine.", this);
    }

    private IEnumerator Fade(float from, float to)
    {
        float elapsed = 0f;
        while (elapsed < fadeSeconds)
        {
            elapsed += Time.unscaledDeltaTime;
            presentation.SetOpacity(Mathf.Lerp(from, to,
                Mathf.Clamp01(elapsed / fadeSeconds)));
            yield return null;
        }
        presentation.SetOpacity(to);
    }

    private void FreezeActor()
    {
        if (player == null) return;
        controlPreviouslyEnabled = player.enabled;
        combatPreviouslyEnabled = playerCombat != null && playerCombat.enabled;
        physicsPreviouslyEnabled = playerBody != null && playerBody.simulated;
        colliderPreviouslyEnabled = playerCollider != null && playerCollider.enabled;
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
            playerBody.simulated = physicsPreviouslyEnabled;
            playerBody.linearVelocity = Vector2.zero;
        }
        if (playerCollider != null) playerCollider.enabled = colliderPreviouslyEnabled;
        if (player != null) player.enabled = controlPreviouslyEnabled;
        if (playerCombat != null) playerCombat.enabled = combatPreviouslyEnabled;
        frozen = false;
    }

    private void OnDisable()
    {
        if (shrine != null) shrine.DashAwakened -= HandleDashAwakened;
        StopAllCoroutines();
        scheduledSequence = null;
        RestoreActor();
        if (presentation != null)
        {
            presentation.ClearCaption();
            presentation.SetOpacity(0f);
        }
        playing = false;
    }

    public void RestoreCompleted(bool wasCompleted)
    {
        StopAllCoroutines();
        scheduledSequence = null;
        playing = false;
        completed = wasCompleted;
        RestoreActor();
        if (presentation != null)
        {
            presentation.ClearCaption();
            presentation.SetOpacity(0f);
        }
    }
}

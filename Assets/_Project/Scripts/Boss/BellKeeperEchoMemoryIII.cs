using System;
using System.Collections;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class BellKeeperEchoMemoryIII : MonoBehaviour
{
    [Header("Existing scene references")]
    [SerializeField] private BossController boss;
    [SerializeField] private BossArenaTrigger arena;
    [SerializeField] private EchoMemoryPresentation presentation;
    [SerializeField] private DialogueManager dialogueManager;
    [SerializeField] private PlayerController player;
    [SerializeField] private PlayerCombat playerCombat;
    [SerializeField] private Rigidbody2D playerBody;
    [SerializeField] private Collider2D playerCollider;

    [Header("Sequence timing")]
    [SerializeField, Min(0.1f)] private float leadInSeconds = 0.6f;
    [SerializeField, Min(0.2f)] private float lineSeconds = 1.85f;
    [SerializeField, Min(0.1f)] private float revealSeconds = 2.25f;
    [SerializeField, Min(0.1f)] private float fadeSeconds = 0.35f;

    [Header("Progress")]
    [SerializeField] private bool completed;
    [SerializeField] private bool playing;

    public bool Completed => completed;
    public bool Playing => playing;
    public event Action MemoryCompleted;

    private bool frozen;
    private bool controllerWasEnabled;
    private bool combatWasEnabled;
    private bool bodyWasSimulated;
    private bool colliderWasEnabled;
    private Coroutine routine;

    private static readonly string[] PromiseKeys =
    {
        "echo.memory.iii.01", "echo.memory.iii.02", "echo.memory.iii.03",
        "echo.memory.iii.04", "echo.memory.iii.05", "echo.memory.iii.06"
    };

    private static readonly string[] AfterKeys =
    {
        "echo.memory.iii.08", "echo.memory.iii.09", "echo.memory.iii.10",
        "echo.memory.iii.11", "echo.memory.iii.12", "echo.memory.iii.13",
        "echo.memory.iii.14", "echo.memory.iii.15"
    };

    private void Awake()
    {
        if (boss == null) boss = FindFirstObjectByType<BossController>();
        if (arena == null) arena = FindFirstObjectByType<BossArenaTrigger>();
        if (dialogueManager == null) dialogueManager = FindFirstObjectByType<DialogueManager>();
        if (player == null) player = FindFirstObjectByType<PlayerController>();
        if (player != null)
        {
            if (playerCombat == null) playerCombat = player.GetComponent<PlayerCombat>();
            if (playerBody == null) playerBody = player.GetComponent<Rigidbody2D>();
            if (playerCollider == null) playerCollider = player.GetComponent<Collider2D>();
        }
    }

    private void OnEnable()
    {
        if (boss != null) boss.Defeated += HandleDefeat;
    }

    private void OnDisable()
    {
        if (boss != null) boss.Defeated -= HandleDefeat;
        if (routine != null) StopCoroutine(routine);
        routine = null;
        RestoreActor();
        if (presentation != null)
        {
            presentation.ClearCaption();
            presentation.ShowVisualPhase(EchoMemoryVisualPhase.Silence);
            presentation.SetOpacity(0f);
        }
        playing = false;
    }

    private void HandleDefeat()
    {
        if (completed || playing || routine != null) return;
        routine = StartCoroutine(PlayMemory());
    }

    private IEnumerator PlayMemory()
    {
        playing = true;
        yield return EchoMemoryPresentation.WaitForBeat(leadInSeconds);
        while (dialogueManager != null && dialogueManager.IsDialogueOpen)
            yield return null;
        if (presentation == null || player == null || arena == null)
        {
            Debug.LogError("Echo Memory III: assign Presentation, Player and Arena.", this);
            playing = false;
            routine = null;
            yield break;
        }

        FreezeActor();
        presentation.ShowVisualPhase(EchoMemoryVisualPhase.CrossingPaths);
        presentation.SetOpacity(0f);
        yield return Fade(0f, 1f);
        foreach (string key in PromiseKeys)
        {
            presentation.ShowCaption(key);
            yield return EchoMemoryPresentation.WaitForBeat(lineSeconds);
        }

        presentation.ShowVisualPhase(EchoMemoryVisualPhase.CoreRemoval);
        presentation.ShowCaption("echo.memory.iii.07");
        yield return EchoMemoryPresentation.WaitForBeat(revealSeconds);
        presentation.ShowVisualPhase(EchoMemoryVisualPhase.Warning);
        foreach (string key in AfterKeys)
        {
            presentation.ShowCaption(key);
            yield return EchoMemoryPresentation.WaitForBeat(lineSeconds);
        }
        presentation.ShowVisualPhase(EchoMemoryVisualPhase.Silence);
        presentation.ClearCaption();
        yield return Fade(1f, 0f);
        RestoreActor();

        completed = true;
        playing = false;
        routine = null;
        arena.ReleaseBellChamberAfterEchoMemoryIII();
        MemoryCompleted?.Invoke();
    }

    private IEnumerator Fade(float from, float to)
    {
        float elapsed = 0f;
        while (elapsed < fadeSeconds)
        {
            elapsed += Time.unscaledDeltaTime;
            presentation.SetOpacity(Mathf.Lerp(from, to, elapsed / fadeSeconds));
            yield return null;
        }
        presentation.SetOpacity(to);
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

    public void RestoreCompleted(bool wasCompleted)
    {
        if (routine != null) StopCoroutine(routine);
        routine = null;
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

using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class SaveManager : MonoBehaviour
{
    [Header("Gameplay references")]
    [SerializeField] private PlayerController player;
    [SerializeField] private PlayerRespawn playerRespawn;
    [SerializeField] private Health playerHealth;
    [SerializeField] private NameFragmentQuest nameQuest;
    [SerializeField] private WorldProgression progression;
    [SerializeField] private EchoDashShrine echoShrine;
    [SerializeField] private EchoMemoryISequence echoMemoryI;
    [SerializeField] private BossController bellKeeper;
    [SerializeField] private BossArenaTrigger arena;
    [SerializeField] private BellKeeperEchoMemoryIII echoMemoryIII;
    [SerializeField] private BellChamberSequence bellChamber;
    [SerializeField] private DialogueManager dialogueManager;

    [Header("First Silent Husk")]
    [SerializeField] private NameFragmentDrop maraFragmentDrop;
    private Health maraFatherHealth;
    private SilentHuskIncapacitation maraFatherIncapacitation;

    [Header("Save behavior")]
    [SerializeField, Min(0.1f)] private float writeDelaySeconds = 0.6f;

    private readonly HashSet<string> visitedRooms = new HashSet<string>();

    public bool HasVisitedRoom(string roomId)
    {
        return !string.IsNullOrEmpty(roomId) &&
            (visitedRooms.Contains(roomId) || RoomVolume.CurrentRoomId == roomId);
    }


    private bool initializing = true;
    private bool savePending;
    private float nextWriteTime;

    private const int SaveVersion = 1;
    private const string FileName = "echobound_save_v1.json";
    private static string SavePath => Path.Combine(Application.persistentDataPath, FileName);
    private static string BackupPath => SavePath + ".bak";

    private void Awake()
    {
        if (player == null) player = FindFirstObjectByType<PlayerController>();
        if (player != null)
        {
            if (playerRespawn == null) playerRespawn = player.GetComponent<PlayerRespawn>();
            if (playerHealth == null) playerHealth = player.GetComponent<Health>();
        }
        if (nameQuest == null) nameQuest = FindFirstObjectByType<NameFragmentQuest>();
        if (progression == null) progression = FindFirstObjectByType<WorldProgression>();
        if (echoShrine == null) echoShrine = FindFirstObjectByType<EchoDashShrine>();
        if (echoMemoryI == null) echoMemoryI = FindFirstObjectByType<EchoMemoryISequence>();
        if (bellKeeper == null) bellKeeper = FindFirstObjectByType<BossController>();
        if (arena == null) arena = FindFirstObjectByType<BossArenaTrigger>();
        if (echoMemoryIII == null) echoMemoryIII = FindFirstObjectByType<BellKeeperEchoMemoryIII>();
        if (bellChamber == null) bellChamber = FindFirstObjectByType<BellChamberSequence>();
        if (dialogueManager == null) dialogueManager = FindFirstObjectByType<DialogueManager>();
        if (maraFragmentDrop == null) maraFragmentDrop = FindFirstObjectByType<NameFragmentDrop>();
        if (maraFragmentDrop != null)
        {
            maraFatherHealth = maraFragmentDrop.GetComponent<Health>();
            maraFatherIncapacitation = maraFragmentDrop.GetComponent<SilentHuskIncapacitation>();
        }
        Debug.Log("ECHOBOUND save directory: " + Application.persistentDataPath, this);
    }

    private void OnEnable()
    {
        RoomVolume.RoomEntered += OnRoomEntered;
        Checkpoint.CheckpointReached += RequestSave;
        if (nameQuest != null) nameQuest.StateChanged += RequestSave;
        if (progression != null) progression.StateChanged += RequestSave;
        if (playerHealth != null) playerHealth.HealthChanged += OnHealthChanged;
        if (echoMemoryI != null) echoMemoryI.MemoryCompleted += RequestSave;
        if (echoMemoryIII != null) echoMemoryIII.MemoryCompleted += RequestSave;
        if (bellKeeper != null) bellKeeper.Defeated += RequestSave;
        if (bellChamber != null) bellChamber.StateChanged += RequestSave;
        if (maraFatherHealth != null) maraFatherHealth.Died += RequestSave;
    }

    private void OnDisable()
    {
        RoomVolume.RoomEntered -= OnRoomEntered;
        Checkpoint.CheckpointReached -= RequestSave;
        if (nameQuest != null) nameQuest.StateChanged -= RequestSave;
        if (progression != null) progression.StateChanged -= RequestSave;
        if (playerHealth != null) playerHealth.HealthChanged -= OnHealthChanged;
        if (echoMemoryI != null) echoMemoryI.MemoryCompleted -= RequestSave;
        if (echoMemoryIII != null) echoMemoryIII.MemoryCompleted -= RequestSave;
        if (bellKeeper != null) bellKeeper.Defeated -= RequestSave;
        if (bellChamber != null) bellChamber.StateChanged -= RequestSave;
        if (maraFatherHealth != null) maraFatherHealth.Died -= RequestSave;
    }

    private IEnumerator Start()
    {
        yield return null;
        bool load = GameSession.ConsumeContinueRequest() || HasValidSave();
        if (load)
        {
            if (TryReadSave(out SaveData data)) Restore(data);
            else Debug.LogWarning("ECHOBOUND: continue save unavailable; starting World.", this);
        }
        else if (string.IsNullOrEmpty(RoomVolume.CurrentRoomId))
        {
            RoomVolume.RestoreCurrentRoomId("R01");
        }
        initializing = false;
        RequestSave();
    }

    private void OnApplicationPause(bool paused)
    {
        if (paused && CanSaveNow()) SaveNow();
    }

    private void OnApplicationQuit()
    {
        if (CanSaveNow()) SaveNow();
    }

    private void Update()
    {
        if (!savePending || initializing || Time.unscaledTime < nextWriteTime) return;
        if (!CanSaveNow()) return;
        SaveNow();
    }

    private void OnRoomEntered(string id)
    {
        if (string.IsNullOrWhiteSpace(id)) return;
        visitedRooms.Add(id);
        RequestSave();
    }

    private void OnHealthChanged(int current, int maximum)
    {
        if (current > 0) RequestSave();
    }

    public void RequestSave()
    {
        if (initializing) return;
        savePending = true;
        nextWriteTime = Time.unscaledTime + writeDelaySeconds;
    }

    public bool SaveNow()
    {
        if (!CanSaveNow())
        {
            RequestSave();
            return false;
        }

        try
        {
            SaveData data = Capture();
            Directory.CreateDirectory(Application.persistentDataPath);
            string tempPath = SavePath + ".tmp";
            File.WriteAllText(tempPath, JsonUtility.ToJson(data, true));
            if (TryReadFile(SavePath, out _)) File.Copy(SavePath, BackupPath, true);
            File.Copy(tempPath, SavePath, true);
            File.Delete(tempPath);
            savePending = false;
            return true;
        }
        catch (Exception error)
        {
            Debug.LogError("ECHOBOUND save failed: " + error, this);
            RequestSave();
            return false;
        }
    }

    private bool CanSaveNow()
    {
        if (initializing || player == null || playerRespawn == null || playerHealth == null) return false;
        if (playerHealth.IsDead || playerRespawn.IsRespawning) return false;
        if (dialogueManager != null && dialogueManager.IsDialogueOpen) return false;
        if (arena != null && arena.ArenaLocked) return false;
        if (echoMemoryI != null && echoMemoryI.Playing) return false;
        if (echoMemoryIII != null && echoMemoryIII.Playing) return false;
        if (arena != null && arena.EncounterCleared && echoMemoryIII != null && !echoMemoryIII.Completed) return false;
        if (bellChamber != null && bellChamber.EndingCommitted) return false;
        return true;
    }

    private SaveData Capture()
    {
        SaveData data = new SaveData();
        data.lastSavedUtc = DateTime.UtcNow.ToString("u");
        data.playerPosition = player.transform.position;
        data.checkpointPosition = playerRespawn.CurrentRespawnPosition;
        data.currentHealth = playerHealth.CurrentHealth;
        data.maxHealth = playerHealth.MaxHealth;
        data.echoDashUnlocked = player.DashUnlocked;
        if (nameQuest != null)
        {
            for (int i = 0; i < 3; i++)
            {
                data.collectedNames[i] = nameQuest.HasCollected((NameFragmentId)i);
                data.deliveredNames[i] = nameQuest.HasDelivered((NameFragmentId)i);
            }
            data.archiveLedgerEstablished = nameQuest.ArchiveLedgerEstablished;
            data.maxHealthRewardClaimed = nameQuest.RewardClaimed;
        }
        data.maraFatherIncapacitated = maraFatherHealth != null && maraFatherHealth.IsDead;
        if (progression != null)
        {
            data.greatGapObserved = progression.GreatGapObserved;
            data.echoDashAwakened = progression.EchoDashAwakened;
            data.shortcutEntered = progression.ShortcutEntered;
            data.shortcutReturned = progression.ShortcutReturned;
            data.greatGapCrossed = progression.GreatGapCrossed;
        }
        data.currentRoomId = RoomVolume.CurrentRoomId;
        if (!string.IsNullOrEmpty(data.currentRoomId)) visitedRooms.Add(data.currentRoomId);
        data.visitedRoomIds = new string[visitedRooms.Count];
        visitedRooms.CopyTo(data.visitedRoomIds);
        Array.Sort(data.visitedRoomIds, StringComparer.Ordinal);
        List<string> completedDialogues = new List<string>();
        foreach (DialogueTrigger trigger in FindObjectsByType<DialogueTrigger>(
            FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (trigger.HasCompletedFirstConversation)
                completedDialogues.Add(trigger.gameObject.name);
        data.completedDialogueNames = completedDialogues.ToArray();
        Array.Sort(data.completedDialogueNames, StringComparer.Ordinal);
        data.echoMemoryICompleted = echoMemoryI != null && echoMemoryI.Completed;
        data.bellKeeperDefeated = arena != null && arena.EncounterCleared;
        data.echoMemoryIIICompleted = echoMemoryIII != null && echoMemoryIII.Completed;
        if (bellChamber != null)
        {
            data.enteredBellChamber = bellChamber.EnteredChamber;
            data.sourceTracesRead = bellChamber.SourceTracesRead;
            data.anchorPatternRead = bellChamber.AnchorPatternRead;
            data.releasePreviewSeen = bellChamber.ReleasePreviewSeen;
            data.sealPreviewSeen = bellChamber.SealPreviewSeen;
        }
        return data;
    }

    private void Restore(SaveData data)
    {
        if (nameQuest != null)
            nameQuest.RestoreProgress(data.collectedNames, data.deliveredNames,
                data.archiveLedgerEstablished, data.maxHealthRewardClaimed);
        bool maraCollected = nameQuest != null && nameQuest.HasCollected(NameFragmentId.Mara);
        if (maraFatherIncapacitation != null && (data.maraFatherIncapacitated || maraCollected))
        {
            maraFatherIncapacitation.RestoreIncapacitated();
            maraFragmentDrop.RestoreDroppedFragment(maraCollected);
        }
        playerHealth.RestoreSnapshot(data.maxHealth, data.currentHealth);
        if (echoShrine != null) echoShrine.RestoreAwakened(data.echoDashUnlocked);
        if (echoMemoryI != null) echoMemoryI.RestoreCompleted(data.echoMemoryICompleted);
        if (data.echoDashUnlocked) player.UnlockDash();
        if (progression != null)
            progression.RestoreProgress(data.greatGapObserved, data.echoDashAwakened,
                data.shortcutEntered, data.shortcutReturned, data.greatGapCrossed);
        if (data.completedDialogueNames != null)
        {
            HashSet<string> completed = new HashSet<string>(data.completedDialogueNames);
            foreach (DialogueTrigger trigger in FindObjectsByType<DialogueTrigger>(
                FindObjectsInactive.Include, FindObjectsSortMode.None))
                trigger.RestoreFirstConversationCompleted(completed.Contains(trigger.gameObject.name));
        }
        if (echoMemoryIII != null) echoMemoryIII.RestoreCompleted(data.echoMemoryIIICompleted);
        if (data.bellKeeperDefeated && bellKeeper != null)
            bellKeeper.RestoreIncapacitatedForSave();
        if (arena != null && data.bellKeeperDefeated)
            arena.RestoreClearedForSave(data.echoMemoryIIICompleted);
        if (bellChamber != null)
            bellChamber.RestoreProgress(data.enteredBellChamber, data.sourceTracesRead,
                data.anchorPatternRead, data.releasePreviewSeen, data.sealPreviewSeen);

        visitedRooms.Clear();
        if (data.visitedRoomIds != null)
            foreach (string id in data.visitedRoomIds)
                if (!string.IsNullOrEmpty(id)) visitedRooms.Add(id);
        RoomVolume.RestoreCurrentRoomId(data.currentRoomId);
        playerRespawn.SetCheckpoint(data.checkpointPosition);
        Rigidbody2D body = player.GetComponent<Rigidbody2D>();
        Collider2D physical = player.GetComponent<Collider2D>();
        bool colliderEnabled = physical != null && physical.enabled;
        if (physical != null) physical.enabled = false;
        if (body != null)
        {
            body.linearVelocity = Vector2.zero;
            body.position = data.playerPosition;
        }
        player.transform.position = data.playerPosition;
        Physics2D.SyncTransforms();
        if (physical != null) physical.enabled = colliderEnabled;
    }

    public static bool HasValidSave() => TryReadSave(out _);

    public static bool TryReadSave(out SaveData data)
    {
        if (TryReadFile(SavePath, out data)) return true;
        return TryReadFile(BackupPath, out data);
    }

    private static bool TryReadFile(string path, out SaveData data)
    {
        data = null;
        try
        {
            if (!File.Exists(path)) return false;
            SaveData candidate = JsonUtility.FromJson<SaveData>(File.ReadAllText(path));
            if (candidate == null || candidate.version != SaveVersion || candidate.sceneName != "World") return false;
            if (candidate.maxHealth < 1 || candidate.currentHealth < 1 || candidate.currentHealth > candidate.maxHealth) return false;
            if (candidate.collectedNames == null || candidate.collectedNames.Length != 3 ||
                candidate.deliveredNames == null || candidate.deliveredNames.Length != 3) return false;
            if (!IsFinite(candidate.playerPosition) || !IsFinite(candidate.checkpointPosition)) return false;
            data = candidate;
            return true;
        }
        catch (Exception) { return false; }
    }

    private static bool IsFinite(Vector3 value) =>
        !float.IsNaN(value.x) && !float.IsInfinity(value.x) &&
        !float.IsNaN(value.y) && !float.IsInfinity(value.y) &&
        !float.IsNaN(value.z) && !float.IsInfinity(value.z);

    public static void DeleteSave()
    {
        foreach (string path in new[] { SavePath, BackupPath, SavePath + ".tmp" })
            if (File.Exists(path)) File.Delete(path);
    }
}

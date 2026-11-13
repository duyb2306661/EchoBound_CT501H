using UnityEngine;

[DisallowMultipleComponent]
public sealed class MapManager : MonoBehaviour
{
    [Header("Map and progression")]
    [SerializeField] private MapUI mapUI;
    [SerializeField] private SaveManager saveManager;

    [Header("Player")]
    [SerializeField] private PlayerController player;
    [SerializeField] private PlayerCombat playerCombat;
    [SerializeField] private Health playerHealth;
    [SerializeField] private PlayerRespawn playerRespawn;

    [Header("Story flow")]
    [SerializeField] private DialogueManager dialogueManager;
    [SerializeField] private EchoMemoryISequence echoMemoryI;
    [SerializeField] private BellKeeperEchoMemoryIII echoMemoryIII;
    [SerializeField] private BossArenaTrigger bossArena;
    [SerializeField] private BellChamberSequence bellChamber;

    private PlayerControls controls;
    private bool isOpen;
    private bool playerPreviouslyEnabled;
    private bool combatPreviouslyEnabled;
    private float timeScaleBeforeMap = 1f;

    public bool IsOpen => isOpen;

    private void Awake()
    {
        if (mapUI == null) mapUI = FindFirstObjectByType<MapUI>();
        if (saveManager == null) saveManager = FindFirstObjectByType<SaveManager>();
        if (player == null) player = FindFirstObjectByType<PlayerController>();
        if (player != null)
        {
            if (playerCombat == null) playerCombat = player.GetComponent<PlayerCombat>();
            if (playerHealth == null) playerHealth = player.GetComponent<Health>();
            if (playerRespawn == null) playerRespawn = player.GetComponent<PlayerRespawn>();
        }
        if (dialogueManager == null) dialogueManager = FindFirstObjectByType<DialogueManager>();
        if (echoMemoryI == null) echoMemoryI = FindFirstObjectByType<EchoMemoryISequence>();
        if (echoMemoryIII == null) echoMemoryIII = FindFirstObjectByType<BellKeeperEchoMemoryIII>();
        if (bossArena == null) bossArena = FindFirstObjectByType<BossArenaTrigger>();
        if (bellChamber == null) bellChamber = FindFirstObjectByType<BellChamberSequence>();
        controls = new PlayerControls();
    }

    private void OnEnable()
    {
        controls?.Gameplay.Map.Enable();
        RoomVolume.RoomEntered += RoomEntered;
    }

    private void OnDisable()
    {
        RoomVolume.RoomEntered -= RoomEntered;
        CloseMap();
        controls?.Gameplay.Map.Disable();
    }

    private void OnDestroy()
    {
        controls?.Dispose();
        controls = null;
    }

    private void Update()
    {
        if (controls == null || !controls.Gameplay.Map.WasPressedThisFrame()) return;
        if (isOpen) CloseMap();
        else OpenMap();
    }

    public void OpenMap()
    {
        if (isOpen || mapUI == null || !CanOpenMap()) return;
        isOpen = true;
        timeScaleBeforeMap = Time.timeScale;
        playerPreviouslyEnabled = player != null && player.enabled;
        combatPreviouslyEnabled = playerCombat != null && playerCombat.enabled;
        if (player != null) player.enabled = false;
        if (playerCombat != null) playerCombat.enabled = false;
        Time.timeScale = 0f;
        mapUI.SetVisible(true);
        mapUI.Refresh(saveManager, RoomVolume.CurrentRoomId);
    }

    public void CloseMap()
    {
        if (!isOpen) return;
        mapUI?.SetVisible(false);
        Time.timeScale = timeScaleBeforeMap;
        if (player != null) player.enabled = playerPreviouslyEnabled;
        if (playerCombat != null) playerCombat.enabled = combatPreviouslyEnabled;
        isOpen = false;
    }

    private bool CanOpenMap()
    {
        if (Time.timeScale <= 0f || player == null || saveManager == null) return false;
        if (!player.isActiveAndEnabled || player.IsDashing) return false;
        if (playerHealth != null && playerHealth.IsDead) return false;
        if (playerRespawn != null && playerRespawn.IsRespawning) return false;
        if (dialogueManager != null && dialogueManager.IsDialogueOpen) return false;
        if (echoMemoryI != null && echoMemoryI.Playing) return false;
        if (echoMemoryIII != null && echoMemoryIII.Playing) return false;
        if (bossArena != null && bossArena.ArenaLocked) return false;
        if (bellChamber != null && !bellChamber.CanDisplayMap) return false;
        return true;
    }

    private void RoomEntered(string roomId)
    {
        if (isOpen && mapUI != null)
            mapUI.Refresh(saveManager, roomId);
    }
}

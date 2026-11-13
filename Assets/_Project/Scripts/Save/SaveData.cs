using System;
using UnityEngine;

[Serializable]
public sealed class SaveData
{
    public int version = 1;
    public string sceneName = "World";
    public string lastSavedUtc = "";

    public Vector3 playerPosition;
    public Vector3 checkpointPosition;
    public int currentHealth = 3;
    public int maxHealth = 3;
    public bool echoDashUnlocked;

    public bool[] collectedNames = new bool[3];
    public bool[] deliveredNames = new bool[3];
    public bool archiveLedgerEstablished;
    public bool maxHealthRewardClaimed;
    public bool maraFatherIncapacitated;

    public bool greatGapObserved;
    public bool echoDashAwakened;
    public bool shortcutEntered;
    public bool shortcutReturned;
    public bool greatGapCrossed;

    public string currentRoomId = "R01";
    public string[] visitedRoomIds = new string[0];
    public string[] completedDialogueNames = new string[0];

    public bool echoMemoryICompleted;
    public bool bellKeeperDefeated;
    public bool echoMemoryIIICompleted;

    public bool enteredBellChamber;
    public bool sourceTracesRead;
    public bool anchorPatternRead;
    public bool releasePreviewSeen;
    public bool sealPreviewSeen;
}

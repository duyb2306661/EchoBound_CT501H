using System;
using UnityEngine;

public enum NameFragmentId
{
    Mara = 0,
    Soldier = 1,
    Family = 2
}

/// <summary>
/// Tracks the optional Recover the Names quest for the current play session.
/// The future SaveManager can serialize its six flags and reward state.
/// </summary>
public sealed class NameFragmentQuest : MonoBehaviour
{
    [Header("Player")]
    [SerializeField] private Health playerHealth;

    [Header("Collected Fragments")]
    [SerializeField] private bool[] collected = new bool[3];
    [Header("Delivered Fragments")]
    [SerializeField] private bool[] delivered = new bool[3];
    [Header("Story Record")]
    [SerializeField] private bool archiveLedgerEstablished;
    [Header("Reward")]
    [SerializeField] private bool rewardClaimed;

    public event Action StateChanged;
    public event Action<NameFragmentId> FragmentCollected;

    public bool QuestStarted => DeliveredCount > 0;
    public bool ArchiveLedgerEstablished => archiveLedgerEstablished;
    public bool RewardClaimed => rewardClaimed;
    public bool ReadyForReward => DeliveredCount == 3 && !rewardClaimed;
    public bool HasUndeliveredFragments => CollectedCount > DeliveredCount;
    public int TotalFragments => 3;

    public int CollectedCount
    {
        get
        {
            int total = 0;
            for (int i = 0; i < 3; i++)
                if (collected[i]) total++;
            return total;
        }
    }

    public int DeliveredCount
    {
        get
        {
            int total = 0;
            for (int i = 0; i < 3; i++)
                if (delivered[i]) total++;
            return total;
        }
    }

    private void Awake()
    {
        if (collected == null || collected.Length != 3)
            collected = new bool[3];
        if (delivered == null || delivered.Length != 3)
            delivered = new bool[3];
        if (playerHealth == null)
        {
            PlayerController player = FindFirstObjectByType<PlayerController>();
            if (player != null) playerHealth = player.GetComponent<Health>();
        }
    }

    public bool HasCollected(NameFragmentId fragment) => collected[(int)fragment];
    public bool HasDelivered(NameFragmentId fragment) => delivered[(int)fragment];

    public bool Collect(NameFragmentId fragment)
    {
        int index = (int)fragment;
        if (index < 0 || index >= 3 || collected[index]) return false;

        collected[index] = true;
        FragmentCollected?.Invoke(fragment);
        StateChanged?.Invoke();
        return true;
    }

    public int DeliverCollectedFragments()
    {
        int newlyDelivered = 0;
        for (int i = 0; i < 3; i++)
        {
            if (!collected[i] || delivered[i]) continue;
            delivered[i] = true;
            newlyDelivered++;
        }

        if (newlyDelivered > 0)
        {
            archiveLedgerEstablished = true;
            StateChanged?.Invoke();
        }
        return newlyDelivered;
    }

    public bool ClaimMaxHealthReward()
    {
        if (!ReadyForReward || playerHealth == null) return false;
        playerHealth.IncreaseMaxHealth(1, true);
        rewardClaimed = true;
        StateChanged?.Invoke();
        return true;
    }

    public void RestoreProgress(bool[] savedCollected, bool[] savedDelivered,
        bool ledgerEstablished, bool rewardAlreadyClaimed)
    {
        for (int i = 0; i < 3; i++)
        {
            collected[i] = savedCollected != null && savedCollected.Length > i && savedCollected[i];
            delivered[i] = collected[i] && savedDelivered != null &&
                savedDelivered.Length > i && savedDelivered[i];
        }
        archiveLedgerEstablished = ledgerEstablished;
        rewardClaimed = rewardAlreadyClaimed;
        StateChanged?.Invoke();
    }
}

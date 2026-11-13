using System;
using UnityEngine;

public enum RouteMilestone
{
    GreatGapObserved,
    EchoDashAwakened,
    ShortcutEntered,
    ShortcutReturned,
    GreatGapCrossed
}

/// <summary>
/// Canonical World progression milestones for the continuous R01-R12 world.
/// Current-session state; future save integration can consume the public values.
/// </summary>
public sealed class WorldProgression : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PlayerController player;

    [Header("Progression State")]
    [SerializeField] private bool greatGapObserved;
    [SerializeField] private bool echoDashAwakened;
    [SerializeField] private bool shortcutEntered;
    [SerializeField] private bool shortcutReturned;
    [SerializeField] private bool greatGapCrossed;

    public bool GreatGapObserved => greatGapObserved;
    public bool EchoDashAwakened => echoDashAwakened;
    public bool ShortcutEntered => shortcutEntered;
    public bool ShortcutReturned => shortcutReturned;
    public bool GreatGapCrossed => greatGapCrossed;

    public event Action StateChanged;

    private void Awake()
    {
        if (player == null)
            player = FindFirstObjectByType<PlayerController>();
    }

    private void Update()
    {
        if (player != null && player.DashUnlocked && !echoDashAwakened)
            Reach(RouteMilestone.EchoDashAwakened, player);
    }

    public bool Reach(RouteMilestone milestone, PlayerController actor)
    {
        if (actor == null || actor != player)
            return false;

        bool changed = false;

        switch (milestone)
        {
            case RouteMilestone.GreatGapObserved:
                if (actor.DashUnlocked || greatGapObserved) return false;
                greatGapObserved = true;
                changed = true;
                break;

            case RouteMilestone.EchoDashAwakened:
                if (!actor.DashUnlocked || echoDashAwakened) return false;
                echoDashAwakened = true;
                changed = true;
                break;

            case RouteMilestone.ShortcutEntered:
                if (!actor.DashUnlocked || shortcutEntered) return false;
                echoDashAwakened = true;
                shortcutEntered = true;
                changed = true;
                break;

            case RouteMilestone.ShortcutReturned:
                if (!shortcutEntered || shortcutReturned) return false;
                shortcutReturned = true;
                changed = true;
                break;

            case RouteMilestone.GreatGapCrossed:
                if (!actor.DashUnlocked || greatGapCrossed) return false;
                echoDashAwakened = true;
                greatGapCrossed = true;
                changed = true;
                break;
        }

        if (changed)
        {
            Debug.Log($"World route: {milestone}", this);
            StateChanged?.Invoke();
        }

        return changed;
    }

    public void RestoreProgress(bool observed, bool dashAwakened,
        bool enteredShortcut, bool returnedShortcut, bool crossedGap)
    {
        greatGapObserved = observed;
        echoDashAwakened = dashAwakened || (player != null && player.DashUnlocked);
        shortcutEntered = enteredShortcut;
        shortcutReturned = returnedShortcut;
        greatGapCrossed = crossedGap;
        StateChanged?.Invoke();
    }
}

using TMPro;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class BossHUD : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private BossHealth bossHealth;
    [SerializeField] private BossController bossController;
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private Image healthFill;
    [SerializeField] private TMP_Text bossNameText;
    [SerializeField] private TMP_Text healthValueText;
    [SerializeField] private TMP_Text stateText;

    private LocalizedString bossNameString;
    private LocalizedString stateString;

    private void Awake()
    {
        if (canvasGroup == null) canvasGroup = GetComponent<CanvasGroup>();
        Hide();
    }

    private void OnEnable()
    {
        if (bossHealth != null) bossHealth.HealthChanged += UpdateHealth;
        if (bossController != null) bossController.StateChanged += UpdateState;
        bossNameString = new LocalizedString("UI", "ui.boss.bell_keeper");
        bossNameString.StringChanged += SetBossName;
        if (bossHealth != null) UpdateHealth(bossHealth.CurrentHealth, bossHealth.MaxHealth);
        if (bossController != null) UpdateState(bossController.CurrentState);
    }

    private void OnDisable()
    {
        if (bossHealth != null) bossHealth.HealthChanged -= UpdateHealth;
        if (bossController != null) bossController.StateChanged -= UpdateState;
        if (bossNameString != null) bossNameString.StringChanged -= SetBossName;
        if (stateString != null) stateString.StringChanged -= SetStateLabel;
        bossNameString = null;
        stateString = null;
    }

    public void Show()
    {
        if (canvasGroup != null) canvasGroup.alpha = 1f;
        if (bossHealth != null) UpdateHealth(bossHealth.CurrentHealth, bossHealth.MaxHealth);
    }

    public void Hide()
    {
        if (canvasGroup != null)
        {
            canvasGroup.alpha = 0f;
            canvasGroup.interactable = false;
            canvasGroup.blocksRaycasts = false;
        }
    }

    private void SetBossName(string name)
    {
        if (bossNameText != null) bossNameText.text = name;
    }

    private void UpdateHealth(int current, int maximum)
    {
        if (healthFill != null)
            healthFill.fillAmount = maximum > 0
                ? Mathf.Clamp01((float)current / maximum) : 0f;
        if (healthValueText != null) healthValueText.text = $"{current} / {maximum}";
    }

    private void UpdateState(BossState state)
    {
        if (stateString != null) stateString.StringChanged -= SetStateLabel;
        string key = state switch
        {
            BossState.Intro => "ui.boss.state.intro",
            BossState.Idle => "ui.boss.state.idle",
            BossState.Attack => GetLocalizedAttackKey(),
            BossState.Hurt => "ui.boss.state.hurt",
            BossState.Incapacitated => "ui.boss.state.incapacitated",
            BossState.PhaseTransition => "ui.boss.state.phase_transition",
            BossState.GuardReturn => "ui.boss.state.guard_return",
            BossState.ComboPause => "ui.boss.state.combo_pause",
            _ => "ui.boss.state.idle"
        };
        stateString = new LocalizedString("UI", key);
        stateString.StringChanged += SetStateLabel;
    }

    private string GetLocalizedAttackKey()
    {
        if (bossController == null) return "ui.boss.state.attack";
        return bossController.CurrentAttack switch
        {
            BellKeeperAttackKind.Slash => "ui.boss.attack.slash",
            BellKeeperAttackKind.Rush => "ui.boss.attack.rush",
            BellKeeperAttackKind.ResonanceWave => "ui.boss.attack.resonance_wave",
            BellKeeperAttackKind.FallingEcho => "ui.boss.attack.falling_echo",
            _ => "ui.boss.state.attack"
        };
    }

    private void SetStateLabel(string text)
    {
        if (stateText != null) stateText.text = text;
    }
}

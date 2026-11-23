using UnityEngine;
using System.Collections.Generic;

[DisallowMultipleComponent]
[RequireComponent(typeof(Animator))]
public sealed class EchoBoundMotionAnimator : MonoBehaviour
{
    [SerializeField] private Rigidbody2D body;
    [SerializeField] private Animator characterAnimator;
    [SerializeField] private PlayerController player;
    [SerializeField] private BossController boss;
    [SerializeField] private SilentHuskIncapacitation husk;
    [SerializeField] private Health health;
    [SerializeField, Min(0f)] private float moveThreshold = 0.12f;
    [SerializeField, Min(0f)] private float airborneThreshold = 0.35f;

    private static readonly int SpeedId = Animator.StringToHash("Speed");
    private static readonly int AirborneId = Animator.StringToHash("Airborne");
    private static readonly int StrikingId = Animator.StringToHash("Striking");
    private static readonly int FallenId = Animator.StringToHash("Fallen");
    private static readonly int HurtId = Animator.StringToHash("Hurt");
    private int previousHP;
    private RuntimeAnimatorController parameterController;
    private readonly Dictionary<int, AnimatorControllerParameterType> parameterTypes =
        new Dictionary<int, AnimatorControllerParameterType>();

    private void Awake()
    {
        if (body == null) body = GetComponent<Rigidbody2D>();
        if (characterAnimator == null) characterAnimator = GetComponent<Animator>();
        if (player == null) player = GetComponent<PlayerController>();
        if (boss == null) boss = GetComponent<BossController>();
        if (husk == null) husk = GetComponent<SilentHuskIncapacitation>();
        if (health == null) health = GetComponent<Health>();
        if (health != null) previousHP = health.CurrentHealth;
    }

    private void OnEnable()
    {
        if (player != null && health != null) health.HealthChanged += OnPlayerHealthChanged;
    }

    private void OnDisable()
    {
        if (player != null && health != null) health.HealthChanged -= OnPlayerHealthChanged;
    }

    private void OnPlayerHealthChanged(int current, int maximum)
    {
        if (current < previousHP && SupportsParameter(HurtId, AnimatorControllerParameterType.Trigger))
            characterAnimator.SetTrigger(HurtId);
        previousHP = current;
    }

    private void Update()
    {
        if (characterAnimator == null || body == null) return;
        Vector2 velocity = body.linearVelocity;
        float speed = Mathf.Abs(velocity.x);
        if (speed < moveThreshold) speed = 0f;
        if (player != null && player.IsDashing) speed = Mathf.Max(speed, 2f);
        if (SupportsParameter(SpeedId, AnimatorControllerParameterType.Float))
            characterAnimator.SetFloat(SpeedId, speed);
        if (SupportsParameter(AirborneId, AnimatorControllerParameterType.Bool))
            characterAnimator.SetBool(AirborneId, player != null && Mathf.Abs(velocity.y) > airborneThreshold);
        if (SupportsParameter(StrikingId, AnimatorControllerParameterType.Bool))
            characterAnimator.SetBool(StrikingId, boss != null && boss.CurrentState == BossState.Attack);
        if (SupportsParameter(FallenId, AnimatorControllerParameterType.Bool))
            characterAnimator.SetBool(FallenId, husk != null && husk.IsIncapacitated);
    }

    private bool SupportsParameter(int id, AnimatorControllerParameterType expectedType)
    {
        if (characterAnimator == null) return false;
        RuntimeAnimatorController current = characterAnimator.runtimeAnimatorController;
        if (parameterController != current)
        {
            parameterController = current;
            parameterTypes.Clear();
            if (current != null)
                foreach (AnimatorControllerParameter p in characterAnimator.parameters)
                    parameterTypes[p.nameHash] = p.type;
        }
        AnimatorControllerParameterType actual;
        return current != null && parameterTypes.TryGetValue(id, out actual) && actual == expectedType;
    }
}

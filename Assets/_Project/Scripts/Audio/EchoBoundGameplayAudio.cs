using UnityEngine;
using UnityEngine.Audio;

[DisallowMultipleComponent]
[RequireComponent(typeof(AudioSource))]
public sealed class EchoBoundGameplayAudio : MonoBehaviour
{
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private Rigidbody2D playerBody;
    [SerializeField] private PlayerController player;
    [SerializeField] private Health playerHealth;
    [SerializeField] private AudioClip jump;
    [SerializeField] private AudioClip land;
    [SerializeField] private AudioClip footstep;
    [SerializeField] private AudioClip dash;
    [SerializeField] private AudioClip melee;
    [SerializeField] private AudioClip hurt;
    [SerializeField, Range(0.05f, 1f)] private float stepInterval = 0.28f;

    private PlayerControls controls;
    private Vector2 lastVelocity;
    private bool wasDashing;
    private float stepClock;
    private int previousHP;

    private void Awake()
    {
        if (audioSource == null) audioSource = GetComponent<AudioSource>();
        if (playerBody == null) playerBody = GetComponent<Rigidbody2D>();
        if (player == null) player = GetComponent<PlayerController>();
        if (playerHealth == null) playerHealth = GetComponent<Health>();
        if (playerHealth != null) previousHP = playerHealth.CurrentHealth;
        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 0f;
        audioSource.volume = 0.75f;
        controls = new PlayerControls();
    }

    private void OnEnable()
    {
        if (controls != null) controls.Gameplay.Enable();
        if (playerHealth != null) playerHealth.HealthChanged += HandleHealthChanged;
    }

    private void OnDisable()
    {
        if (controls != null) controls.Gameplay.Disable();
        if (playerHealth != null) playerHealth.HealthChanged -= HandleHealthChanged;
    }

    private void OnDestroy()
    {
        if (controls != null) controls.Dispose();
    }

    private void HandleHealthChanged(int current, int max)
    {
        if (current < previousHP) Play(hurt, 0.9f);
        previousHP = current;
    }

    private void Update()
    {
        if (Time.timeScale <= 0.001f || player == null || playerBody == null) return;
        Vector2 v = playerBody.linearVelocity;
        bool dashing = player.IsDashing;
        if (dashing && !wasDashing) Play(dash, 0.85f);
        if (!dashing && !wasDashing && v.y > 3f && lastVelocity.y < 0.6f) Play(jump, 0.16f);
        if (!dashing && lastVelocity.y < -2f && Mathf.Abs(v.y) < 0.28f) Play(land, 0.65f);
        if (!dashing && controls != null && controls.Gameplay.Attack.WasPressedThisFrame()) Play(melee, 0.48f);
        if (!dashing && Mathf.Abs(v.x) > 1.2f && Mathf.Abs(v.y) < 0.35f)
        {
            stepClock -= Time.deltaTime;
            if (stepClock <= 0f)
            {
                Play(footstep, 0.20f);
                stepClock = stepInterval;
            }
        }
        else stepClock = 0f;
        lastVelocity = v;
        wasDashing = dashing;
    }

    private void Play(AudioClip clip, float volume)
    {
        if (clip != null && audioSource != null) audioSource.PlayOneShot(clip, volume);
    }
}

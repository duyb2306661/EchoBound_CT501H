using UnityEngine;
using UnityEngine.Audio;

[DisallowMultipleComponent]
[RequireComponent(typeof(AudioSource))]
public sealed class EchoBoundWorldAmbience : MonoBehaviour
{
    [SerializeField] private AudioSource musicSource;
    [SerializeField] private AudioClip rootTemple;
    [SerializeField] private AudioClip ashChapel;
    [SerializeField] private AudioClip echoShrine;
    [SerializeField] private AudioClip archive;
    [SerializeField] private AudioClip bellVault;
    [SerializeField] private BossController bellKeeper;
    [SerializeField, Range(0f, 1f)] private float targetVolume = 0.22f;
    [SerializeField, Min(0.1f)] private float fadeSpeed = 0.65f;

    private AudioClip requestedClip;
    private string currentRoom;

    private void Awake()
    {
        if (musicSource == null) musicSource = GetComponent<AudioSource>();
        musicSource.playOnAwake = false;
        musicSource.loop = true;
        musicSource.spatialBlend = 0f;
    }

    private void OnEnable()
    {
        RoomVolume.RoomEntered += HandleRoomEntered;
    }

    private void Start()
    {
        HandleRoomEntered(string.IsNullOrEmpty(RoomVolume.CurrentRoomId) ? "R01" : RoomVolume.CurrentRoomId);
    }

    private void OnDisable()
    {
        RoomVolume.RoomEntered -= HandleRoomEntered;
        if (musicSource != null) musicSource.Stop();
    }

    private void HandleRoomEntered(string roomId)
    {
        currentRoom = roomId ?? "R01";
        requestedClip = ChooseTrack(currentRoom);
    }

    private AudioClip ChooseTrack(string id)
    {
        switch (id)
        {
            case "R04": case "R05": return ashChapel;
            case "R06": case "R07": return echoShrine;
            case "R08": case "R09": return archive != null ? archive : echoShrine;
            case "R10": case "R11": case "R12": return bellVault;
            default: return rootTemple;
        }
    }

    private void Update()
    {
        if (musicSource == null) return;
        bool bossPlaying = bellKeeper != null && bellKeeper.EncounterActive;
        bool storyEnding = currentRoom == "R12";
        float volume = (bossPlaying || storyEnding) ? 0f : targetVolume;
        if (Time.timeScale <= 0.001f) volume *= 0.38f;
        if (musicSource.clip != requestedClip)
        {
            if (musicSource.volume > 0.015f)
            {
                musicSource.volume = Mathf.MoveTowards(musicSource.volume, 0f, fadeSpeed * Time.unscaledDeltaTime);
                return;
            }
            musicSource.Stop();
            musicSource.clip = requestedClip;
            musicSource.volume = 0f;
            if (requestedClip != null) musicSource.Play();
        }
        if (musicSource.clip != null && !musicSource.isPlaying && !bossPlaying && !storyEnding)
            musicSource.Play();
        musicSource.volume = Mathf.MoveTowards(musicSource.volume, volume, fadeSpeed * Time.unscaledDeltaTime);
    }
}

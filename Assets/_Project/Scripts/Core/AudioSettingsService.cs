using UnityEngine;
using UnityEngine.Audio;
[DisallowMultipleComponent]
public sealed class AudioSettingsService : MonoBehaviour
{
    [Header("Audio Mixer")]
    [SerializeField] private AudioMixer audioMixer;
    private const string MasterPreference = "echobound_audio_master";
    private const string MusicPreference = "echobound_audio_music";
    private const string SfxPreference = "echobound_audio_sfx";
    private const string MasterParameter = "MasterVolume";
    private const string MusicParameter = "MusicVolume";
    private const string SfxParameter = "SFXVolume";
    public float MasterLevel => PlayerPrefs.GetFloat(MasterPreference, 1f);
    public float MusicLevel => PlayerPrefs.GetFloat(MusicPreference, 0.8f);
    public float SfxLevel => PlayerPrefs.GetFloat(SfxPreference, 0.9f);
    private void Start()
    {
        ApplySavedSettings();
    }
    public void SetMasterLevel(float value)
    {
        SaveAndApply(MasterPreference, MasterParameter, value);
    }
    public void SetMusicLevel(float value)
    {
        SaveAndApply(MusicPreference, MusicParameter, value);
    }
    public void SetSfxLevel(float value)
    {
        SaveAndApply(SfxPreference, SfxParameter, value);
    }
    public void ApplySavedSettings()
    {
        ApplyToMixer(MasterParameter, MasterLevel);
        ApplyToMixer(MusicParameter, MusicLevel);
        ApplyToMixer(SfxParameter, SfxLevel);
    }
    private void SaveAndApply(string preference, string parameter, float value)
    {
        float normalized = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat(preference, normalized);
        PlayerPrefs.Save();
        ApplyToMixer(parameter, normalized);
    }
    private void ApplyToMixer(string parameter, float normalized)
    {
        if (audioMixer == null)
        {
            Debug.LogError("ECHOBOUND audio mixer reference is missing.", this);
            return;
        }
        float decibels = normalized <= 0.0001f
        ? -80f
        : Mathf.Log10(normalized) * 20f;
        if (!audioMixer.SetFloat(parameter, decibels))
        Debug.LogError("ECHOBOUND audio mixer exposed parameter: " + parameter, this);
    }
}

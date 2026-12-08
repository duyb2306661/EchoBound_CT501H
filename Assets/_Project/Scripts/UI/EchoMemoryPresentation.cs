using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public enum EchoMemoryVisualPhase
{
    Warning,
    CrossingPaths,
    CoreRemoval,
    Silence
}

public sealed class EchoMemoryPresentation : MonoBehaviour
{
    [SerializeField] private CanvasGroup memoryCanvas;
    [SerializeField] private TMP_Text memoryCaption;
    [SerializeField] private Image[] resonancePaths = new Image[3];
    [SerializeField] private Image displacedFragment;

    private LocalizedString currentCaption;
    private EchoMemoryVisualPhase phase;
    private float phaseTime;

    /// <summary>
    /// Preserve the original automatic timing, but allow a new Space press
    /// to advance exactly one cinematic beat. The opening frame is excluded
    /// so the press that ended the previous beat cannot skip this one too.
    /// </summary>
    public static IEnumerator WaitForBeat(float seconds)
    {
        float deadline = Time.unscaledTime + Mathf.Max(0f, seconds);
        yield return null;
        while (Time.unscaledTime < deadline)
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.spaceKey.wasPressedThisFrame)
                yield break;
            yield return null;
        }
    }

    private void Awake()
    {
        SetOpacity(0f);
        ClearCaption();
        ShowVisualPhase(EchoMemoryVisualPhase.Silence);
    }

    private void OnDisable()
    {
        ReleaseCaption();
        SetOpacity(0f);
    }

    public void SetOpacity(float alpha)
    {
        if (memoryCanvas == null) return;
        memoryCanvas.alpha = Mathf.Clamp01(alpha);
        memoryCanvas.blocksRaycasts = alpha > 0.01f;
        memoryCanvas.interactable = false;
    }

    public void ShowVisualPhase(EchoMemoryVisualPhase nextPhase)
    {
        phase = nextPhase;
        phaseTime = 0f;
        // The V5 illustrations already contain the narrative resonance paths.
        // Disable the legacy prototype rectangles and fragment overlay.
        bool visualsVisible = false;
        if (resonancePaths != null)
        {
            foreach (Image path in resonancePaths)
                if (path != null) path.enabled = visualsVisible;
        }
        if (displacedFragment != null)
            displacedFragment.enabled = false;
    }

    public void ShowCaption(string textKey)
    {
        ReleaseCaption();
        if (memoryCaption == null) return;
        memoryCaption.text = string.Empty;
        if (string.IsNullOrWhiteSpace(textKey)) return;
        currentCaption = new LocalizedString("Dialogue", textKey);
        currentCaption.StringChanged += ApplyCaption;
    }

    private void ApplyCaption(string text)
    {
        if (memoryCaption != null) memoryCaption.text = text;
    }

    public void ClearCaption()
    {
        ReleaseCaption();
        if (memoryCaption != null) memoryCaption.text = string.Empty;
    }

    private void ReleaseCaption()
    {
        if (currentCaption != null) currentCaption.StringChanged -= ApplyCaption;
        currentCaption = null;
    }

    private void Update()
    {
        phaseTime += Time.unscaledDeltaTime;
        if (resonancePaths == null) return;
        for (int i = 0; i < resonancePaths.Length; i++)
        {
            Image line = resonancePaths[i];
            if (line == null) continue;
            RectTransform r = line.rectTransform;
            float x = Mathf.Sin(phaseTime * 2f + i) * 38f;
            float y = (i - 1) * 45f;
            if (phase == EchoMemoryVisualPhase.CrossingPaths)
            {
                y = Mathf.Sin(phaseTime * 3f + i * 1.7f) * 55f;
                r.localRotation = Quaternion.Euler(0f, 0f, (i - 1) * 24f);
            }
            else if (phase == EchoMemoryVisualPhase.CoreRemoval)
            {
                x = Mathf.Lerp(0f, (i - 1) * 100f, Mathf.Clamp01(phaseTime));
                r.localRotation = Quaternion.Euler(0f, 0f, (i - 1) * 8f);
            }
            else
            {
                r.localRotation = Quaternion.identity;
            }
            r.anchoredPosition = new Vector2(x, y);
        }
        if (displacedFragment != null && phase == EchoMemoryVisualPhase.CrossingPaths)
        {
            float t = Mathf.Clamp01(phaseTime / 1.2f);
            displacedFragment.rectTransform.anchoredPosition = new Vector2(
                Mathf.Lerp(-135f, 165f, t),
                Mathf.Lerp(50f, -85f, t));
        }
    }
}

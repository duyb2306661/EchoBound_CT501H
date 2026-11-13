using UnityEngine;

[DefaultExecutionOrder(10000)]
[DisallowMultipleComponent]
public sealed class BellKeeperCameraShake : MonoBehaviour
{
    [Header("Camera Reference")]
    [SerializeField] private Camera targetCamera;

    [Header("Shake Feel")]
    [SerializeField, Min(1f)] private float noiseFrequency = 31f;
    [SerializeField, Range(0f, 1f)] private float maximumAmplitude = 0.28f;

    private float remainingSeconds;
    private float fullDuration;
    private float activeAmplitude;
    private Vector3 lastAppliedOffset;
    private Vector3 lastComposedPosition;
    private bool hasAppliedOffset;

    private void Awake()
    {
        if (targetCamera == null) targetCamera = GetComponent<Camera>();
    }

    public void Shake(float seconds, float amplitude)
    {
        remainingSeconds = Mathf.Max(remainingSeconds, Mathf.Max(0.01f, seconds));
        fullDuration = remainingSeconds;
        activeAmplitude = Mathf.Clamp(amplitude, 0f, maximumAmplitude);
    }

    private void LateUpdate()
    {
        if (targetCamera == null) return;
        Vector3 worldPosition = targetCamera.transform.position;
        Vector3 baseline = worldPosition;
        if (hasAppliedOffset &&
            (worldPosition - lastComposedPosition).sqrMagnitude < 0.000001f)
            baseline -= lastAppliedOffset;

        if (remainingSeconds > 0f)
        {
            remainingSeconds = Mathf.Max(0f, remainingSeconds - Time.deltaTime);
            float fade = fullDuration > 0f ? remainingSeconds / fullDuration : 0f;
            float t = Time.unscaledTime * noiseFrequency;
            float dx = Mathf.Sin(t * 1.37f) * fade * activeAmplitude;
            float dy = Mathf.Cos(t * 1.91f) * fade * activeAmplitude * 0.55f;
            lastAppliedOffset = new Vector3(dx, dy, 0f);
            targetCamera.transform.position = baseline + lastAppliedOffset;
            lastComposedPosition = targetCamera.transform.position;
            hasAppliedOffset = true;
        }
        else
        {
            targetCamera.transform.position = baseline;
            lastAppliedOffset = Vector3.zero;
            lastComposedPosition = baseline;
            hasAppliedOffset = false;
        }
    }

    private void OnDisable()
    {
        if (targetCamera != null && hasAppliedOffset &&
            (targetCamera.transform.position - lastComposedPosition).sqrMagnitude < 0.000001f)
            targetCamera.transform.position -= lastAppliedOffset;
        hasAppliedOffset = false;
        lastAppliedOffset = Vector3.zero;
        remainingSeconds = 0f;
    }
}

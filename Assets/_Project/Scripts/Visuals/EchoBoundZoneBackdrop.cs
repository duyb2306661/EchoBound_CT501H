using UnityEngine;

[DisallowMultipleComponent]
public sealed class EchoBoundZoneBackdrop : MonoBehaviour
{
    [SerializeField] private Camera viewCamera;
    [SerializeField] private SpriteRenderer[] zoneImages = new SpriteRenderer[5];
    [SerializeField, Min(0.05f)] private float transitionSeconds = 1.8f;
    private int activeZone = -1;

    private void Awake()
    {
        if (viewCamera == null) viewCamera = Camera.main;
        ApplyZone(ResolveZone(RoomVolume.CurrentRoomId), true);
    }

    private void OnEnable()
    {
        RoomVolume.RoomEntered += OnRoomEntered;
    }

    private void OnDisable()
    {
        RoomVolume.RoomEntered -= OnRoomEntered;
    }

    private void OnRoomEntered(string roomId)
    {
        ApplyZone(ResolveZone(roomId), false);
    }

    private static int ResolveZone(string id)
    {
        switch (id)
        {
            case "R04": case "R05": return 1;
            case "R06": case "R07": return 2;
            case "R08": case "R09": return 3;
            case "R10": case "R11": case "R12": return 4;
            default: return 0;
        }
    }

    private void ApplyZone(int index, bool instant)
    {
        activeZone = Mathf.Clamp(index, 0, 4);
        if (!instant) return;
        for (int i = 0; i < zoneImages.Length; i++)
        {
            SpriteRenderer image = zoneImages[i];
            if (image == null) continue;
            Color c = image.color;
            c.a = i == activeZone ? 1f : 0f;
            image.color = c;
        }
    }

    private void LateUpdate()
    {
        if (viewCamera == null || zoneImages == null) return;
        if (!viewCamera.orthographic) return;
        float h = viewCamera.orthographicSize * 2f * 1.08f;
        float w = h * viewCamera.aspect;
        for (int i = 0; i < zoneImages.Length; i++)
        {
            SpriteRenderer image = zoneImages[i];
            if (image == null || image.sprite == null) continue;
            Vector2 spriteSize = image.sprite.bounds.size;
            float fit = Mathf.Max(w / Mathf.Max(0.01f, spriteSize.x), h / Mathf.Max(0.01f, spriteSize.y));
            image.transform.localPosition = new Vector3(0f, 0f, 10f);
            image.transform.localScale = Vector3.one * fit;
            Color c = image.color;
            c.a = Mathf.MoveTowards(c.a, i == activeZone ? 1f : 0f,
                (1f / Mathf.Max(0.05f, transitionSeconds)) * Time.unscaledDeltaTime);
            image.color = c;
        }
    }
}

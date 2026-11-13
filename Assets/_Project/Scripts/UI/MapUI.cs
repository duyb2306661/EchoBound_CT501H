using TMPro;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class MapUI : MonoBehaviour
{
    [Header("World map references")]
    [SerializeField] private MapManager mapManager;
    [SerializeField] private GameObject mapPanel;
    [SerializeField] private Button closeButton;
    [SerializeField] private TMP_Text mapTitleText;
    [SerializeField] private TMP_Text mapLegendText;
    [SerializeField] private TMP_Text mapHintText;
    [SerializeField] private TMP_Text closeButtonText;

    [Header("Twelve room markers R01–R12")]
    [SerializeField] private MapRoomMarker[] roomMarkers = new MapRoomMarker[12];

    private LocalizedString titleString;
    private LocalizedString legendString;
    private LocalizedString hintString;
    private LocalizedString closeString;

    private void Awake()
    {
        if (mapManager == null) mapManager = FindFirstObjectByType<MapManager>();
        SetVisible(false);
    }

    private void OnEnable()
    {
        if (closeButton != null) closeButton.onClick.AddListener(CloseMap);
        titleString = new LocalizedString("UI", "ui.map.title");
        legendString = new LocalizedString("UI", "ui.map.legend");
        hintString = new LocalizedString("UI", "ui.map.hint");
        closeString = new LocalizedString("UI", "ui.map.close");
        titleString.StringChanged += SetTitle;
        legendString.StringChanged += SetLegend;
        hintString.StringChanged += SetHint;
        closeString.StringChanged += SetCloseLabel;
    }

    private void OnDisable()
    {
        if (closeButton != null) closeButton.onClick.RemoveListener(CloseMap);
        if (titleString != null) titleString.StringChanged -= SetTitle;
        if (legendString != null) legendString.StringChanged -= SetLegend;
        if (hintString != null) hintString.StringChanged -= SetHint;
        if (closeString != null) closeString.StringChanged -= SetCloseLabel;
    }

    public void SetVisible(bool visible)
    {
        if (mapPanel != null) mapPanel.SetActive(visible);
    }

    public void Refresh(SaveManager saveManager, string currentRoomId)
    {
        if (roomMarkers == null) return;
        foreach (MapRoomMarker marker in roomMarkers)
        {
            if (marker == null) continue;
            bool isCurrent = marker.RoomId == currentRoomId;
            bool visited = saveManager != null && saveManager.HasVisitedRoom(marker.RoomId);
            marker.SetRoomState(visited, isCurrent);
        }
    }

    private void CloseMap()
    {
        if (mapManager != null) mapManager.CloseMap();
    }

    private void SetTitle(string text)
    {
        if (mapTitleText != null) mapTitleText.text = text;
    }

    private void SetLegend(string text)
    {
        if (mapLegendText != null) mapLegendText.text = text;
    }

    private void SetHint(string text)
    {
        if (mapHintText != null) mapHintText.text = text;
    }

    private void SetCloseLabel(string text)
    {
        if (closeButtonText != null) closeButtonText.text = text;
    }
}

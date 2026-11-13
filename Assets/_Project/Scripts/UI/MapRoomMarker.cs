using TMPro;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class MapRoomMarker : MonoBehaviour
{
    [Header("Room identity")]
    [SerializeField] private string roomId = "R01";

    [Header("Display references")]
    [SerializeField] private Image roomIcon;
    [SerializeField] private TMP_Text roomCodeText;
    [SerializeField] private TMP_Text roomNameText;
    [SerializeField] private GameObject currentRoomIndicator;

    [Header("Room colors")]
    [SerializeField] private Color hiddenRoomColor = new Color32(22, 37, 49, 255);
    [SerializeField] private Color visitedRoomColor = new Color32(44, 111, 123, 255);
    [SerializeField] private Color currentRoomColor = new Color32(100, 218, 204, 255);
    [SerializeField] private Color lightTextColor = new Color32(232, 249, 255, 255);
    [SerializeField] private Color currentTextColor = new Color32(16, 44, 59, 255);
    [SerializeField] private Color hiddenTextColor = new Color32(148, 168, 181, 255);

    private LocalizedString roomNameString;
    private string localizedName = "";
    private bool wasVisited;
    private bool isCurrent;

    public string RoomId => roomId;

    private void Awake()
    {
        if (roomIcon == null) roomIcon = GetComponent<Image>();
        if (roomCodeText != null) roomCodeText.text = roomId;
        ApplyAppearance();
    }

    private void OnEnable()
    {
        roomNameString = new LocalizedString("UI", "ui.map.room." + roomId.ToLowerInvariant());
        roomNameString.StringChanged += SetRoomName;
        ApplyAppearance();
    }

    private void OnDisable()
    {
        if (roomNameString != null)
        {
            roomNameString.StringChanged -= SetRoomName;
            roomNameString = null;
        }
    }

    public void SetRoomState(bool visited, bool current)
    {
        wasVisited = visited || current;
        isCurrent = current;
        ApplyAppearance();
    }

    private void SetRoomName(string value)
    {
        localizedName = value;
        ApplyAppearance();
    }

    private void ApplyAppearance()
    {
        if (roomIcon != null)
            roomIcon.color = isCurrent ? currentRoomColor :
                wasVisited ? visitedRoomColor : hiddenRoomColor;

        if (roomCodeText != null)
        {
            roomCodeText.text = roomId;
            roomCodeText.color = isCurrent ? currentTextColor :
                wasVisited ? lightTextColor : hiddenTextColor;
        }

        if (roomNameText != null)
        {
            roomNameText.text = wasVisited ? localizedName : "???";
            roomNameText.color = isCurrent ? currentTextColor :
                wasVisited ? lightTextColor : hiddenTextColor;
        }

        if (currentRoomIndicator != null)
            currentRoomIndicator.SetActive(isCurrent);
    }
}

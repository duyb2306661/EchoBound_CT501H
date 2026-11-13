using System;
using UnityEngine;

[RequireComponent(typeof(BoxCollider2D))]
public class RoomVolume : MonoBehaviour
{
    [SerializeField] private string roomId = "R01";
    [SerializeField] private string roomName = "RootShrine";

    public static string CurrentRoomId { get; private set; } = "";
    public string RoomId => roomId;
    public string RoomName => roomName;
    public static event Action<string> RoomEntered;

    public static void RestoreCurrentRoomId(string roomId)
    {
        CurrentRoomId = roomId ?? "";
    }

    public void Configure(string id, string name)
    {
        roomId = id;
        roomName = name;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.GetComponentInParent<PlayerController>() == null)
            return;

        CurrentRoomId = roomId;
        RoomEntered?.Invoke(roomId);
        Debug.Log($"Entered {roomId}: {roomName}", this);
    }

    private void OnDrawGizmosSelected()
    {
        BoxCollider2D zone = GetComponent<BoxCollider2D>();
        if (zone == null) return;

        Gizmos.color = new Color(0.2f, 0.9f, 1f, 0.7f);
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.DrawWireCube(zone.offset, zone.size);
    }
}

using System;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class VeyraWorldArt : MonoBehaviour
{
    [Serializable]
    public struct ParallaxLayer
    {
        public Transform root;
        [Range(0f, 0.2f)] public float horizontalDrift;
        [Range(0f, 0.1f)] public float verticalDrift;
        [Min(0f)] public float maximumOffset;
    }

    [SerializeField] private Camera viewCamera;
    [SerializeField] private ParallaxLayer[] layers = Array.Empty<ParallaxLayer>();

    private Vector3 cameraOrigin;
    private Vector3[] layerOrigins = Array.Empty<Vector3>();

    private void Awake()
    {
        if (viewCamera == null) viewCamera = Camera.main;
        cameraOrigin = viewCamera != null ? viewCamera.transform.position : Vector3.zero;
        layerOrigins = new Vector3[layers.Length];
        for (int i = 0; i < layers.Length; i++)
            if (layers[i].root != null) layerOrigins[i] = layers[i].root.position;
    }

    private void LateUpdate()
    {
        if (viewCamera == null || layerOrigins.Length != layers.Length) return;
        Vector3 cameraDelta = viewCamera.transform.position - cameraOrigin;
        for (int i = 0; i < layers.Length; i++)
        {
            ParallaxLayer layer = layers[i];
            if (layer.root == null) continue;
            Vector2 offset = new Vector2(
                cameraDelta.x * layer.horizontalDrift,
                cameraDelta.y * layer.verticalDrift);
            if (layer.maximumOffset > 0f)
                offset = Vector2.ClampMagnitude(offset, layer.maximumOffset);
            layer.root.position = layerOrigins[i] + (Vector3)offset;
        }
    }
}

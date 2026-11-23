using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

public static class VeyraAudit
{
    private const string WorldScene = "Assets/_Project/Scenes/World.unity";

    public static void Entry()
    {
        string output = Environment.GetEnvironmentVariable("ECHOBOUND_QA_ROOT");
        if (string.IsNullOrWhiteSpace(output))
            output = Path.GetFullPath(Path.Combine(Application.dataPath, "../../evidence/baseline"));
        Directory.CreateDirectory(output);
        Directory.CreateDirectory(Path.Combine(output, "rooms"));

        Scene scene = EditorSceneManager.OpenScene(WorldScene, OpenSceneMode.Single);
        var report = new StringBuilder(128 * 1024);
        report.AppendLine("ECHOBOUND V3 SCENE AUDIT");
        report.AppendLine($"Unity={Application.unityVersion}");
        report.AppendLine($"Scene={scene.path}");
        report.AppendLine($"CapturedUtc={DateTime.UtcNow:O}");
        report.AppendLine();

        AppendSortingLayers(report);
        AppendHierarchy(scene, report);
        AppendComponents(scene, report);
        AppendAssetAudit(report);

        File.WriteAllText(Path.Combine(output, "scene-audit.txt"), report.ToString(), new UTF8Encoding(false));
        CaptureRooms(output);
        AssetDatabase.SaveAssets();
        Debug.Log($"VEYRA_AUDIT_COMPLETE output={output}");
    }

    private static void AppendSortingLayers(StringBuilder report)
    {
        report.AppendLine("[SORTING_LAYERS]");
        foreach (string layer in SortingLayer.layers.Select(x => x.name))
            report.AppendLine(layer);
        report.AppendLine();
    }

    private static void AppendHierarchy(Scene scene, StringBuilder report)
    {
        report.AppendLine("[SCENE_HIERARCHY]");
        foreach (GameObject root in scene.GetRootGameObjects().OrderBy(x => x.name, StringComparer.Ordinal))
            AppendNode(root.transform, report, string.Empty);
        report.AppendLine();
    }

    private static void AppendNode(Transform node, StringBuilder report, string parent)
    {
        string path = string.IsNullOrEmpty(parent) ? node.name : parent + "/" + node.name;
        Vector3 p = node.position;
        Vector3 s = node.lossyScale;
        string components = string.Join(",", node.GetComponents<Component>().Where(x => x != null).Select(x => x.GetType().Name));
        int missing = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(node.gameObject);
        report.AppendLine($"{path}\tactive={node.gameObject.activeSelf}\tpos={F(p.x)},{F(p.y)},{F(p.z)}\tscale={F(s.x)},{F(s.y)},{F(s.z)}\tcomponents={components}\tmissingScripts={missing}");
        for (int i = 0; i < node.childCount; i++)
            AppendNode(node.GetChild(i), report, path);
    }

    private static void AppendComponents(Scene scene, StringBuilder report)
    {
        GameObject[] all = scene.GetRootGameObjects().SelectMany(x => x.GetComponentsInChildren<Transform>(true)).Select(x => x.gameObject).ToArray();

        report.AppendLine("[ROOMS]");
        foreach (RoomVolume room in all.SelectMany(x => x.GetComponents<RoomVolume>()).OrderBy(x => GetRoomId(x), StringComparer.Ordinal))
        {
            Collider2D c = room.GetComponent<Collider2D>();
            Bounds b = c != null ? c.bounds : new Bounds(room.transform.position, Vector3.zero);
            report.AppendLine($"{GetRoomId(room)}\tname={room.name}\tcenter={F(b.center.x)},{F(b.center.y)}\tsize={F(b.size.x)},{F(b.size.y)}");
        }
        report.AppendLine();

        report.AppendLine("[CAMERAS]");
        foreach (Camera camera in all.SelectMany(x => x.GetComponents<Camera>()))
            report.AppendLine($"{GetPath(camera.transform)}\torthographic={camera.orthographic}\tsize={F(camera.orthographicSize)}\tdepth={F(camera.depth)}\ttarget={camera.targetTexture}");
        report.AppendLine();

        report.AppendLine("[TILEMAPS]");
        foreach (Tilemap map in all.SelectMany(x => x.GetComponents<Tilemap>()))
        {
            TilemapRenderer renderer = map.GetComponent<TilemapRenderer>();
            TilemapCollider2D collider = map.GetComponent<TilemapCollider2D>();
            report.AppendLine($"{GetPath(map.transform)}\tcellBounds={map.cellBounds}\ttiles={map.GetUsedTilesCount()}\tcolor={map.color}\tsorting={(renderer != null ? renderer.sortingLayerName + ":" + renderer.sortingOrder : "none")}\tcollider={collider != null}");
        }
        report.AppendLine();

        report.AppendLine("[SPRITE_RENDERERS]");
        foreach (SpriteRenderer renderer in all.SelectMany(x => x.GetComponents<SpriteRenderer>()).OrderBy(x => GetPath(x.transform), StringComparer.Ordinal))
        {
            string asset = renderer.sprite != null ? AssetDatabase.GetAssetPath(renderer.sprite) : "MISSING";
            report.AppendLine($"{GetPath(renderer.transform)}\tasset={asset}\tlayer={renderer.sortingLayerName}\torder={renderer.sortingOrder}\tflipX={renderer.flipX}\tcolor={renderer.color}");
        }
        report.AppendLine();

        report.AppendLine("[ANIMATORS]");
        foreach (Animator animator in all.SelectMany(x => x.GetComponents<Animator>()).OrderBy(x => GetPath(x.transform), StringComparer.Ordinal))
        {
            string controller = animator.runtimeAnimatorController != null ? AssetDatabase.GetAssetPath(animator.runtimeAnimatorController) : "MISSING";
            report.AppendLine($"{GetPath(animator.transform)}\tcontroller={controller}\tapplyRootMotion={animator.applyRootMotion}");
        }
        report.AppendLine();

        report.AppendLine("[AUDIO_SOURCES]");
        foreach (AudioSource source in all.SelectMany(x => x.GetComponents<AudioSource>()).OrderBy(x => GetPath(x.transform), StringComparer.Ordinal))
        {
            string clip = source.clip != null ? AssetDatabase.GetAssetPath(source.clip) : "none";
            report.AppendLine($"{GetPath(source.transform)}\tclip={clip}\tloop={source.loop}\tvolume={F(source.volume)}\tplayOnAwake={source.playOnAwake}");
        }
        report.AppendLine();
    }

    private static void AppendAssetAudit(StringBuilder report)
    {
        report.AppendLine("[TEXTURES]");
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/_Project/Art" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (AssetImporter.GetAtPath(path) is not TextureImporter importer) continue;
            Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            report.AppendLine($"{path}\t{texture?.width ?? 0}x{texture?.height ?? 0}\ttype={importer.textureType}\tfilter={importer.filterMode}\tmipmaps={importer.mipmapEnabled}\tppu={F(importer.spritePixelsPerUnit)}\tcompression={importer.textureCompression}");
        }
        report.AppendLine();

        report.AppendLine("[ANIMATION_CLIPS]");
        foreach (string guid in AssetDatabase.FindAssets("t:AnimationClip", new[] { "Assets/_Project/Animations" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            report.AppendLine($"{path}\tlength={F(clip != null ? clip.length : 0f)}\tframeRate={F(clip != null ? clip.frameRate : 0f)}\tbindings={(clip != null ? AnimationUtility.GetObjectReferenceCurveBindings(clip).Length + AnimationUtility.GetCurveBindings(clip).Length : 0)}");
        }
        report.AppendLine();

        report.AppendLine("[LOCALIZATION_ASSETS]");
        foreach (string path in AssetDatabase.GetAllAssetPaths().Where(x => x.StartsWith("Assets/_Project/Localization/", StringComparison.Ordinal) && x.EndsWith(".asset", StringComparison.OrdinalIgnoreCase)))
            report.AppendLine(path);
        report.AppendLine();
    }

    private static void CaptureRooms(string output)
    {
        Camera camera = UnityEngine.Object.FindFirstObjectByType<Camera>(FindObjectsInactive.Include);
        if (camera == null) throw new InvalidOperationException("No camera found in World scene.");

        RoomVolume[] rooms = UnityEngine.Object.FindObjectsByType<RoomVolume>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .OrderBy(GetRoomId, StringComparer.Ordinal).ToArray();
        Vector3 originalPosition = camera.transform.position;
        RenderTexture originalTarget = camera.targetTexture;
        bool originalEnabled = camera.enabled;
        int width = ReadDimension("ECHOBOUND_QA_WIDTH", 1280);
        int height = ReadDimension("ECHOBOUND_QA_HEIGHT", 720);
        var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32) { name = "VeyraAuditCapture" };
        var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
        try
        {
            camera.enabled = false;
            camera.targetTexture = rt;
            foreach (RoomVolume room in rooms)
            {
                Collider2D c = room.GetComponent<Collider2D>();
                Vector3 center = c != null ? c.bounds.center : room.transform.position;
                string id = GetRoomId(room);
                float horizontalSpan = c != null ? Mathf.Max(0f, c.bounds.extents.x - camera.orthographicSize * 16f / 9f) : 0f;
                float[] offsets = { -horizontalSpan, 0f, horizontalSpan };
                string[] labels = { "start", "center", "end" };
                for (int i = 0; i < offsets.Length; i++)
                {
                    camera.transform.position = new Vector3(center.x + offsets[i], center.y, originalPosition.z);
                    camera.Render();
                    RenderTexture.active = rt;
                    tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0, false);
                    tex.Apply(false, false);
                    File.WriteAllBytes(Path.Combine(output, "rooms", $"{id}_{labels[i]}_{width}x{height}.png"), tex.EncodeToPNG());
                }
            }
        }
        finally
        {
            RenderTexture.active = null;
            camera.targetTexture = originalTarget;
            camera.transform.position = originalPosition;
            camera.enabled = originalEnabled;
            UnityEngine.Object.DestroyImmediate(tex);
            rt.Release();
            UnityEngine.Object.DestroyImmediate(rt);
        }
    }

    private static int ReadDimension(string variable, int fallback)
    {
        return int.TryParse(Environment.GetEnvironmentVariable(variable), out int value) && value >= 320 ? value : fallback;
    }

    private static string GetRoomId(RoomVolume room)
    {
        SerializedObject so = new SerializedObject(room);
        SerializedProperty property = so.FindProperty("roomId");
        return property != null ? property.stringValue : room.name;
    }

    private static string GetPath(Transform transform)
    {
        var names = new Stack<string>();
        for (Transform current = transform; current != null; current = current.parent) names.Push(current.name);
        return string.Join("/", names);
    }

    private static string F(float value) => value.ToString("0.###", CultureInfo.InvariantCulture);
}


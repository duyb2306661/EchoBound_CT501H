using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using UnityEngine.UI;
using TMPro;

/// <summary>Targeted presentation and safety corrections for the restored World scene.
/// Does not regenerate, reposition or replace any original room, platform or route.</summary>
[DefaultExecutionOrder(1100)]
[DisallowMultipleComponent]
public sealed class OriginalWorldPresentation : MonoBehaviour
{
    private EchoBoundV5Rebuild director;
    private PlayerController player;
    private PlayerRespawn respawn;
    private Health health;
    private Rigidbody2D body;
    private DialogueManager dialogue;
    private EchoMemoryISequence memoryI;
    private BellKeeperEchoMemoryIII memoryIII;
    private BellChamberSequence chamber;
    private PauseMenuController pause;
    private CanvasGroup hud;
    private CanvasGroup questOverlay;
    private CanvasGroup discoveryOverlay;
    private RectTransform bar;
    private readonly List<Image> vitality = new List<Image>();
    private Bounds limits;
    private bool hasLimits;
    private Sprite[] fly, dive, down, wind, recover;
    private float flyerScale;
    private bool npcCalibrated;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Register()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name != "World") return;
        EchoBoundV5Rebuild d = FindFirstObjectByType<EchoBoundV5Rebuild>();
        if (d != null && d.gameObject.scene == scene && d.GetComponent<OriginalWorldPresentation>() == null)
            d.gameObject.AddComponent<OriginalWorldPresentation>();
    }

    private void Start()
    {
        director = GetComponent<EchoBoundV5Rebuild>();
        player = FindFirstObjectByType<PlayerController>();
        if (player == null || director == null) { enabled = false; return; }
        respawn = player.GetComponent<PlayerRespawn>();
        health = player.GetComponent<Health>();
        body = player.GetComponent<Rigidbody2D>();
        dialogue = FindFirstObjectByType<DialogueManager>();
        memoryI = FindFirstObjectByType<EchoMemoryISequence>();
        memoryIII = FindFirstObjectByType<BellKeeperEchoMemoryIII>();
        chamber = FindFirstObjectByType<BellChamberSequence>();
        pause = FindFirstObjectByType<PauseMenuController>();
        // This is the obsolete localized debug objective, not the route presenter.
        foreach (TMP_Text t in FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (t.gameObject.scene != gameObject.scene) continue;
            if (t.name == "TXT_LocalizationTest") t.gameObject.SetActive(false);
            else if (t.name == "TXT_NameFragmentQuest") questOverlay = Group(t.gameObject);
            else if (t.name == "TXT_NameFragmentDiscovery") discoveryOverlay = Group(t.gameObject);
        }
        fly = LoadFrames("flyer_fly");
        dive = LoadFrames("flyer_dive");
        down = LoadFrames("flyer_down");
        wind = LoadFrames("flyer_wind");
        recover = LoadFrames("flyer_recover");
        CalibrateActors();
        BuildBoundary();
        if (health != null)
        {
            CreateHUD();
            health.HealthChanged += RefreshHealth;
            RefreshHealth(health.CurrentHealth, health.MaxHealth);
        }
    }

    private static CanvasGroup Group(GameObject obj)
    {
        return obj.GetComponent<CanvasGroup>() ?? obj.AddComponent<CanvasGroup>();
    }

    private static Sprite[] LoadFrames(string name)
    {
        Sprite[] frames = Resources.LoadAll<Sprite>("EchoBoundOriginalFix/" + name);
        Array.Sort(frames, (a,b) => string.CompareOrdinal(a.name,b.name));
        return frames;
    }

    private void CalibrateActors()
    {
        if (director.actors == null) return;
        float playerHeight = 1.0f;
        foreach (var a in director.actors)
            if (a.kind == 0 && a.frames != null && a.frames.Length > 0 && a.frames[0] != null)
            {
                playerHeight = Mathf.Max(0.25f, a.frames[0].bounds.size.y * a.worldScale);
                break;
            }
        foreach (var a in director.actors)
        {
            if (a.visual == null || a.frames == null || a.frames.Length == 0 || a.frames[0] == null) continue;
            if (a.kind == 5 || a.kind == 6 || a.kind == 7)
            {
                // The source illustrations contain the furniture. Scale to
                // seated-human/child height, not the interaction trigger size.
                float ratio = a.kind == 7 ? 0.52f : a.kind == 5 ? 0.76f : 0.82f;
                float maxHeight = a.frames[0].bounds.size.y;
                for (int i = 1; i < Mathf.Min(3, a.frames.Length); i++)
                    if (a.frames[i] != null) maxHeight = Mathf.Max(maxHeight, a.frames[i].bounds.size.y);
                a.worldScale = playerHeight * ratio / Mathf.Max(0.01f, maxHeight);
                a.standingHeight = playerHeight * ratio;
            }
        }
        if (fly.Length > 0) flyerScale = playerHeight * 1.35f / Mathf.Max(0.01f, fly[0].bounds.size.y);
        npcCalibrated = true;
    }

    private void BuildBoundary()
    {
        // Use actual serialized room volumes, never inferred VeyraLayout rectangles.
        foreach (RoomVolume room in FindObjectsByType<RoomVolume>(FindObjectsSortMode.None))
        {
            if (room.gameObject.scene != gameObject.scene) continue;
            BoxCollider2D box = room.GetComponent<BoxCollider2D>();
            if (box == null || !box.enabled) continue;
            if (!hasLimits) { limits = box.bounds; hasLimits = true; }
            else limits.Encapsulate(box.bounds);
        }
        if (!hasLimits) return;
        // Only two external side walls. The Great Gap and the lower chapel stay open.
        Sprite stone = null;
        foreach (Tilemap tilemap in FindObjectsByType<Tilemap>(FindObjectsSortMode.None))
        {
            if (tilemap.gameObject.scene != gameObject.scene) continue;
            foreach (Vector3Int cell in tilemap.cellBounds.allPositionsWithin)
            {
                Tile tile = tilemap.GetTile<Tile>(cell);
                if (tile != null && tile.sprite != null) { stone = tile.sprite; break; }
            }
            if (stone != null) break;
        }
        float low = limits.min.y - 2f;
        float high = limits.max.y + 3f;
        AddWall("OriginalWorldWestBoundary", limits.min.x - 0.5f, low, high, stone);
        AddWall("OriginalWorldEastBoundary", limits.max.x + 0.5f, low, high, stone);
    }

    private void AddWall(string wallName, float x, float low, float high, Sprite stone)
    {
        // A baked scene already contains these walls; still calculate limits at runtime.
        if (transform.Find(wallName) != null) return;
        GameObject wall = new GameObject(wallName);
        wall.transform.SetParent(transform, false);
        wall.transform.position = new Vector3(x, (low + high) * 0.5f, 0f);
        wall.layer = 9; // Original World ground layer used by the art director.
        BoxCollider2D box = wall.AddComponent<BoxCollider2D>();
        box.size = new Vector2(1f, high - low);
        if (stone == null) return;
        // Same tile art as the original map, one world-unit segment per row.
        int count = Mathf.CeilToInt(high - low);
        for (int i = 0; i < count; i++)
        {
            GameObject visual = new GameObject("Stone");
            visual.transform.SetParent(wall.transform, false);
            visual.transform.position = new Vector3(x, low + i + 0.5f, 0f);
            SpriteRenderer sr = visual.AddComponent<SpriteRenderer>();
            sr.sprite = stone;
            if (director.spriteMaterial != null) sr.sharedMaterial = director.spriteMaterial;
            sr.sortingOrder = 1;
            visual.transform.localScale = new Vector3(1f / Mathf.Max(0.01f, stone.bounds.size.x),
                1f / Mathf.Max(0.01f, stone.bounds.size.y), 1f);
        }
    }

    private void FixedUpdate()
    {
        if (!hasLimits || respawn == null || respawn.IsRespawning || body == null || !body.simulated) return;
        Vector2 p = body.position;
        if (float.IsNaN(p.x) || float.IsNaN(p.y) || float.IsInfinity(p.x) || float.IsInfinity(p.y) ||
            p.x < limits.min.x - 1.5f || p.x > limits.max.x + 1.5f ||
            p.y < limits.min.y - 2.5f || p.y > limits.max.y + 5f)
        {
            body.linearVelocity = Vector2.zero;
            respawn.RecoverOutOfBounds();
        }
    }

    private void CreateHUD()
    {
        GameObject canvasObject = new GameObject("OriginalWorldVitality", typeof(RectTransform), typeof(Canvas),
            typeof(CanvasScaler), typeof(CanvasGroup));
        canvasObject.transform.SetParent(transform, false);
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 15;
        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        hud = canvasObject.GetComponent<CanvasGroup>();
        hud.interactable = false;
        hud.blocksRaycasts = false;
        GameObject barObject = new GameObject("VitalitySegments", typeof(RectTransform));
        bar = barObject.GetComponent<RectTransform>();
        bar.SetParent(canvasObject.transform, false);
        bar.anchorMin = bar.anchorMax = new Vector2(0f,1f);
        bar.pivot = new Vector2(0f,1f);
        bar.anchoredPosition = new Vector2(40f,-36f);
        bar.sizeDelta = new Vector2(280f,28f);
    }

    private static Image Panel(RectTransform parent, string name, Vector2 position, Vector2 size, Color color)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        RectTransform r = go.GetComponent<RectTransform>();
        r.SetParent(parent,false);
        r.anchorMin = r.anchorMax = new Vector2(0,1);
        r.pivot = new Vector2(0,1);
        r.anchoredPosition = position; r.sizeDelta = size;
        Image img = go.GetComponent<Image>();
        img.color = color; img.raycastTarget = false;
        return img;
    }

    private void RefreshHealth(int current, int maximum)
    {
        if (bar == null) return;
        int count = Mathf.Clamp(maximum, 1, 64);
        if (vitality.Count != count)
        {
            foreach (Transform child in bar) Destroy(child.gameObject);
            vitality.Clear();
            float width = Mathf.Min(42f, 380f / count - 4f);
            for (int i = 0; i < count; i++)
            {
                Image rim = Panel(bar, "Vitality_" + (i + 1), new Vector2(i * (width + 5f), 0),
                    new Vector2(width, 22f), new Color32(128, 107, 76, 255));
                Panel(rim.rectTransform, "Inset", new Vector2(2,-2), new Vector2(width-4,18), new Color32(15,28,36,255));
                Image fill = Panel(rim.rectTransform, "Fill", new Vector2(4,-4), new Vector2(width-8,14), Color.white);
                vitality.Add(fill);
            }
        }
        for (int i = 0; i < vitality.Count; i++)
            vitality[i].color = i < current ? new Color32(107, 195, 179, 255) : new Color32(36, 48, 55, 255);
    }

    private void LateUpdate()
    {
        if (director == null) return;
        if (!npcCalibrated) CalibrateActors();
        bool modal = (dialogue != null && dialogue.IsDialogueOpen) ||
            (memoryI != null && memoryI.Playing) || (memoryIII != null && memoryIII.Playing) ||
            (chamber != null && !chamber.CanDisplayMap) || (pause != null && pause.IsPaused) || Time.timeScale == 0f;
        if (hud != null) hud.alpha = modal ? 0f : 1f;
        if (questOverlay != null) questOverlay.alpha = modal ? 0f : 1f;
        if (discoveryOverlay != null) discoveryOverlay.alpha = modal ? 0f : 1f;
        if (director.actors == null) return;
        foreach (var a in director.actors)
        {
            if (a.owner == null || a.visual == null) continue;
            bool alive = a.health == null || !a.health.IsDead;
            if (a.kind >= 1 && a.kind <= 6 && alive && a.owner.gameObject.activeInHierarchy)
            {
                // The old signal is intentionally transparent. Never treat that
                // rendering flag as the visibility of a live actor.
                a.visual.enabled = true;
                a.visual.forceRenderingOff = false;
                Color c = a.visual.color; c.a = 1f; a.visual.color = c;
            }
            if (a.kind != 4 || fly == null || fly.Length == 0) continue;
            Sprite[] frames = fly;
            if (!alive && down.Length > 0) frames = down;
            else if (a.flyer != null)
            {
                if (a.flyer.State == SilentHuskFlyerAI.FlyerState.Dive && dive.Length > 0) frames = dive;
                else if (a.flyer.State == SilentHuskFlyerAI.FlyerState.Return && recover.Length > 0) frames = recover;
                else if (a.flyer.State == SilentHuskFlyerAI.FlyerState.Hurt && wind.Length > 0) frames = wind;
            }
            int frame = !alive ? frames.Length - 1 : (int)(Time.time * 10f) % frames.Length;
            a.visual.sprite = frames[frame];
            Vector3 parentScale = a.visual.transform.parent != null ? a.visual.transform.parent.lossyScale : Vector3.one;
            a.visual.transform.localScale = new Vector3(flyerScale / Mathf.Max(.001f, Mathf.Abs(parentScale.x)),
                flyerScale / Mathf.Max(.001f, Mathf.Abs(parentScale.y)), 1);
        }
    }

#if UNITY_EDITOR
    [UnityEditor.MenuItem("Tools/EchoBound/Save Current World Presentation")]
    public static void BakeWorldPresentation()
    {
        if (Application.isPlaying)
            throw new InvalidOperationException("Stop Play Mode before saving World presentation.");

        const string worldPath = "Assets/_Project/Scenes/World.unity";
        Scene scene = SceneManager.GetActiveScene();
        if (scene.path != worldPath)
        {
            if (scene.isDirty)
                throw new InvalidOperationException("Save the open scene before opening World.");
            scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(worldPath);
        }

        EchoBoundV5Rebuild d = FindFirstObjectByType<EchoBoundV5Rebuild>();
        if (d == null || d.gameObject.scene != scene || d.actors == null)
            throw new InvalidOperationException("Original World art director is missing.");

        int roomCount = 0;
        foreach (RoomVolume room in FindObjectsByType<RoomVolume>(FindObjectsSortMode.None))
            if (room.gameObject.scene == scene) roomCount++;
        if (roomCount != 12)
            throw new InvalidOperationException("Expected 12 original room volumes, found " + roomCount);

        Sprite[] frames = LoadFrames("flyer_fly");
        if (frames.Length == 0)
            throw new InvalidOperationException("The existing flying creature sprites are missing.");
        int flyers = 0, npcs = 0;
        foreach (var a in d.actors)
        {
            if (a.kind < 4 || a.kind > 7) continue;
            if (a.owner == null || a.visual == null || a.owner.gameObject.scene != scene ||
                a.frames == null || a.frames.Length == 0 || a.frames[0] == null)
                throw new InvalidOperationException("Missing actor binding in original World.");
            if (a.kind == 4) flyers++; else npcs++;
        }
        if (flyers != 2 || npcs != 3)
            throw new InvalidOperationException("Unexpected actor count: flyers " + flyers + ", NPCs " + npcs);

        // Persist only the already-established runtime appearance. No actor root,
        // trigger, room volume, tilemap, route, AI or gameplay state is moved.
        var presentation = d.GetComponent<OriginalWorldPresentation>();
        if (presentation == null)
            presentation = UnityEditor.Undo.AddComponent<OriginalWorldPresentation>(d.gameObject);
        presentation.director = d;
        presentation.fly = frames;
        UnityEditor.Undo.RecordObject(d, "Save original NPC scale");
        presentation.CalibrateActors();
        foreach (var a in d.actors)
        {
            if (a.kind < 4 || a.kind > 7) continue;
            UnityEditor.Undo.RecordObject(a.visual, "Save original actor sprite");
            UnityEditor.Undo.RecordObject(a.visual.transform, "Save original actor visual scale");
            a.visual.sprite = a.kind == 4 ? frames[0] : a.frames[0];
            a.visual.transform.position = a.owner.TransformPoint(a.footLocal);
            float worldScale = a.kind == 4 ? presentation.flyerScale : a.worldScale;
            Vector3 parentScale = a.visual.transform.parent != null
                ? a.visual.transform.parent.lossyScale : Vector3.one;
            a.visual.transform.localScale = new Vector3(
                worldScale / Mathf.Max(.001f, Mathf.Abs(parentScale.x)),
                worldScale / Mathf.Max(.001f, Mathf.Abs(parentScale.y)), 1f);
            a.visual.enabled = true;
            a.visual.forceRenderingOff = false;
            a.visual.color = a.kind == 7 ? new Color(.86f, .98f, 1f, .86f) : Color.white;
            UnityEditor.PrefabUtility.RecordPrefabInstancePropertyModifications(a.visual);
            UnityEditor.PrefabUtility.RecordPrefabInstancePropertyModifications(a.visual.transform);
            UnityEditor.EditorUtility.SetDirty(a.visual);
            UnityEditor.EditorUtility.SetDirty(a.visual.transform);
        }
        UnityEditor.PrefabUtility.RecordPrefabInstancePropertyModifications(d);
        UnityEditor.EditorUtility.SetDirty(d);

        // The runtime still computes fall-recovery bounds but won't duplicate
        // these serialized walls. Dynamic HUD and cinematic state remain runtime-only.
        Physics2D.SyncTransforms();
        presentation.hasLimits = false;
        presentation.BuildBoundary();
        if (!presentation.hasLimits ||
            d.transform.Find("OriginalWorldWestBoundary") == null ||
            d.transform.Find("OriginalWorldEastBoundary") == null)
            throw new InvalidOperationException("Could not create both exterior boundaries.");

        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
        if (!UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene))
            throw new InvalidOperationException("Could not save World.unity.");
        Debug.Log("ECHOBOUND_WORLD_BAKE_OK: 12 rooms, " + flyers + " flyers, " +
            npcs + " NPCs, 2 boundaries.");
    }
#endif

    private void OnDestroy()
    {
        if (health != null) health.HealthChanged -= RefreshHealth;
    }
}

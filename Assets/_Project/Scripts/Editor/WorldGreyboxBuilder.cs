#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;

// World layout builder for a new scene.
// Requires the existing World scene, Player, R01 Checkpoint and Echo Dash Shrine.
public sealed class WorldGreyboxBuilder : EditorWindow
{
    private const string SceneName = "World";
    private const string RootName = "WorldLayout";
    private const string TileAssetPath =
        "Assets/_Project/Tilemaps/Greybox/T_SolidGround.asset";

    private Sprite greyboxSprite;
    private GameObject existingPlayer;
    private GameObject existingShrine;
    private GameObject existingCheckpoint;

    [MenuItem("Tools/ECHOBOUND/World/Build Greybox...")]
    private static void ShowWindow()
    {
        GetWindow<WorldGreyboxBuilder>("World Greybox Builder");
    }

    private void OnGUI()
    {
        EditorGUILayout.HelpBox(
            "Build only in World.unity. This creates WorldLayout, " +
            "preserves existing scene systems, and repositions the " +
            "EXISTING Player, Checkpoint and Echo Dash Shrine.",
            MessageType.Info);

        greyboxSprite = (Sprite)EditorGUILayout.ObjectField(
            "SPR_Greybox sprite", greyboxSprite, typeof(Sprite), false);
        existingPlayer = (GameObject)EditorGUILayout.ObjectField(
            "Existing Player", existingPlayer, typeof(GameObject), true);
        existingShrine = (GameObject)EditorGUILayout.ObjectField(
            "Existing Echo Dash Shrine", existingShrine, typeof(GameObject), true);
        existingCheckpoint = (GameObject)EditorGUILayout.ObjectField(
            "Existing Root Shrine Checkpoint", existingCheckpoint,
            typeof(GameObject), true);

        if (GUILayout.Button("Auto-find existing scene objects"))
        {
            existingPlayer = GameObject.Find("Player");
            existingShrine = GameObject.Find("EchoDashShrine");
            existingCheckpoint = GameObject.Find("Checkpoint_RootShrine");
        }

        GUILayout.Space(10);
        if (GUILayout.Button("BUILD WORLD - R01 to R12", GUILayout.Height(36)))
            Build();
    }

    private void Build()
    {
        if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != SceneName)
        {
            EditorUtility.DisplayDialog("Wrong scene",
                "Open Assets/_Project/Scenes/World.unity first.", "OK");
            return;
        }
        if (GameObject.Find(RootName) != null)
        {
            EditorUtility.DisplayDialog("Already exists",
                RootName + " already exists. Do NOT build twice. " +
                "Edit its Tilemap instead. For a complete rebuild, " +
                "make a backup, delete ONLY this root, then run again.", "OK");
            return;
        }
        if (greyboxSprite == null || existingPlayer == null ||
            existingShrine == null || existingCheckpoint == null)
        {
            EditorUtility.DisplayDialog("Missing fields",
                "Drag the existing greybox SPRITE, Player, " +
                "EchoDashShrine and Checkpoint_RootShrine.", "OK");
            return;
        }
        int groundLayer = LayerMask.NameToLayer("Ground");
        int interactableLayer = LayerMask.NameToLayer("Interactable");
        if (groundLayer < 0 || interactableLayer < 0)
        {
            EditorUtility.DisplayDialog("Missing layers",
                "Layers Ground and Interactable must exist.", "OK");
            return;
        }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        Tile solid = LoadOrCreateTile(greyboxSprite);
        GameObject root = new GameObject(RootName);
        GameObject env = GameObject.Find("--- ENVIRONMENT ---");
        if (env != null) root.transform.SetParent(env.transform, true);
        root.transform.position = Vector3.zero;
        root.transform.rotation = Quaternion.identity;
        root.transform.localScale = Vector3.one;

        GameObject gridGO = new GameObject("WorldGrid", typeof(Grid));
        gridGO.transform.SetParent(root.transform, false);
        Grid grid = gridGO.GetComponent<Grid>();
        grid.cellSize = Vector3.one;
        grid.cellLayout = GridLayout.CellLayout.Rectangle;

        GameObject solidGO = new GameObject("GroundTilemap",
            typeof(Tilemap), typeof(TilemapRenderer), typeof(TilemapCollider2D));
        solidGO.transform.SetParent(gridGO.transform, false);
        solidGO.layer = groundLayer;
        Tilemap map = solidGO.GetComponent<Tilemap>();
        solidGO.GetComponent<TilemapRenderer>().sortingOrder = 0;
        solidGO.GetComponent<TilemapCollider2D>().isTrigger = false;

        // R01+R02 and R03 left approach (3-cell detour shaft at x44..46).
        Rect(map, solid, 0, 43, -4, -3);
        Rect(map, solid, 47, 51, -4, -3);
        Rect(map, solid, 54, 55, -4, -3);
        // Main R03 gate x56..62 is EMPTY (7 cells).
        Rect(map, solid, 63, 115, -4, -3);

        // R04+R05+R06: lower detour; x44..46 drops down to this level.
        Rect(map, solid, 42, 117, -18, -17);
        // Low obstacles / platforms for basic movement.
        Rect(map, solid, 59, 62, -14, -14);
        Rect(map, solid, 71, 74, -13, -13);
        Rect(map, solid, 84, 87, -14, -14);
        Rect(map, solid, 97, 100, -14, -14);
        // R05 wall-jump test shaft, open on the bottom for entry.
        Rect(map, solid, 79, 79, -13, -10);
        Rect(map, solid, 83, 83, -16, -10);

        // R07: shortcut ABOVE the lower detour; approach from R06 via right shaft.
        Rect(map, solid, 51, 77, -10, -9);
        // R07 Echo Dash gap: EMPTY x78..84 (7 cells).
        Rect(map, solid, 85, 109, -10, -9);
        // Right ascent shaft: leave lower entrance at x110 open.
        Rect(map, solid, 110, 110, -13, -10);
        Rect(map, solid, 115, 115, -16, -10);
        // Left ascent shaft near R03 west side, opens at x52..53.
        Rect(map, solid, 50, 50, -8, -5);
        Rect(map, solid, 55, 55, -8, -5);

        // R09 optional elevated traversal (main floor stays open).
        Rect(map, solid, 99, 102, 0, 0);
        Rect(map, solid, 106, 109, 2, 2);

        // R10 drops 7 units from R09. R11 and R12 follow low level.
        Rect(map, solid, 116, 187, -11, -10);
        Rect(map, solid, 116, 116, -9, -5);
        Rect(map, solid, 121, 121, -9, -5);
        Rect(map, solid, 127, 130, -7, -7);
        Rect(map, solid, 153, 156, -7, -7);
        // Gentle boss room boundaries, but NO fake boss/ending gates.
        Rect(map, solid, 140, 140, -9, -8);
        Rect(map, solid, 163, 163, -9, -8);
        // World boundaries (do not lock internal R10/R11/R12 path).
        Rect(map, solid, -1, -1, -4, 2);
        Rect(map, solid, 188, 188, -11, -4);

        map.CompressBounds();

        Transform roomsParent = NewChild(root.transform, "RoomVolumes").transform;
        // Room zone bounds are DESIGN volumes, not sealed physical walls.
        Room(roomsParent,"R01","RootShrine",     0,-2, 20,8,interactableLayer);
        Room(roomsParent,"R02","RootCorridor",20,-2,20,8,interactableLayer);
        Room(roomsParent,"R03","GreatGap",40,-3,32,9,interactableLayer);
        Room(roomsParent,"R04","AshChapelUpper",42,-17,24,8,interactableLayer);
        Room(roomsParent,"R05","AshChapelLower",66,-17,26,8,interactableLayer);
        Room(roomsParent,"R06","EchoShrine",92,-17,26,8,interactableLayer);
        Room(roomsParent,"R07","ShortcutShaft",51,-10,67,7,interactableLayer);
        Room(roomsParent,"R08","ArchiveEntrance",72,-2,22,8,interactableLayer);
        Room(roomsParent,"R09","DeepArchive",94,-2,22,8,interactableLayer);
        Room(roomsParent,"R10","BellDepths",116,-10,24,9,interactableLayer);
        Room(roomsParent,"R11","BellKeeperGate",140,-10,24,9,interactableLayer);
        Room(roomsParent,"R12","BellChamber",164,-10,24,9,interactableLayer);

        Transform markers = NewChild(root.transform, "StoryAnchors").transform;
        Marker(markers,"CandleKeeperAnchor", 13,-1.25f,
            greyboxSprite,new Color(1f,.82f,.35f,.80f));
        Marker(markers,"FirstHuskAnchor", 30,-1.35f,
            greyboxSprite,new Color(.9f,.45f,.35f,.65f));
        Marker(markers,"GreatGapAnchor", 55,-1.1f,
            greyboxSprite,new Color(1f,.36f,.25f,.75f));
        Marker(markers,"ChapelMementoAnchor", 60,-15.5f,
            greyboxSprite,new Color(.88f,.82f,.60f,.55f));
        Marker(markers,"GroundwaterRootsAnchor", 76,-15.5f,
            greyboxSprite,new Color(.30f,.75f,1f,.55f));
        Marker(markers,"EchoMemory01Anchor", 106,-15.5f,
            greyboxSprite,new Color(.35f,1f,.96f,.65f));
        Marker(markers,"ShortcutEntranceAnchor", 52,-7.0f,
            greyboxSprite,new Color(.35f,.95f,.55f,.75f));
        Marker(markers,"NameScribeAnchor", 84,-1.35f,
            greyboxSprite,new Color(.78f,.55f,1f,.70f));
        Marker(markers,"NameFragmentsAnchor", 102,1.65f,
            greyboxSprite,new Color(.78f,.55f,1f,.70f));
        Marker(markers,"ShadowlessChildAnchor", 132,-8.35f,
            greyboxSprite,new Color(.58f,.79f,1f,.70f));
        Marker(markers,"EchoMemory02Anchor", 124,-8.35f,
            greyboxSprite,new Color(.40f,.95f,1f,.60f));
        Marker(markers,"BellKeeperAnchor", 157,-8.35f,
            greyboxSprite,new Color(1f,.35f,.45f,.65f));
        Marker(markers,"EchoMemory03Anchor", 162,-8.35f,
            greyboxSprite,new Color(.55f,.95f,1f,.60f));
        Marker(markers,"BellMechanismAnchor", 180,-8.35f,
            greyboxSprite,new Color(1f,.87f,.40f,.75f));

        // Reuse the existing scene player, checkpoint, and shrine; do not reconstruct components.
        existingPlayer.transform.position = new Vector3(5f,-1.40f,0f);
        existingCheckpoint.transform.position = new Vector3(8f,-1.30f,0f);
        existingShrine.transform.position = new Vector3(103f,-15.30f,0f);
        // Clone existing checkpoint for CP2/CP3. Preserve its prefab config.
        GameObject cp2 = Instantiate(existingCheckpoint, root.transform);
        cp2.name = "Checkpoint_EchoShrine";
        cp2.transform.position = new Vector3(97f,-15.30f,0f);
        GameObject cp3 = Instantiate(existingCheckpoint, root.transform);
        cp3.name = "Checkpoint_BellKeeperGate";
        cp3.transform.position = new Vector3(145f,-8.30f,0f);

        EditorSceneManager.MarkSceneDirty(
            UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        Selection.activeGameObject = root;
        EditorGUIUtility.PingObject(root);
        Debug.Log("Built world R01-R12. Save World with Ctrl+S. " +
                  "Playtest both dash gaps; adjust geometry to controller if needed.");
        EditorUtility.DisplayDialog("World generated",
            "World greybox created. Existing player systems preserved. " +
            "Next: Save World, inspect GroundTilemap, test R01->R06->R07->R03->R12.", "OK");
    }

    private static Tile LoadOrCreateTile(Sprite sprite)
    {
        Tile tile = AssetDatabase.LoadAssetAtPath<Tile>(TileAssetPath);
        if (tile != null) return tile;
        tile = ScriptableObject.CreateInstance<Tile>();
        tile.sprite = sprite;
        tile.color = Color.white;
        tile.colliderType = Tile.ColliderType.Grid;
        AssetDatabase.CreateAsset(tile, TileAssetPath);
        AssetDatabase.SaveAssets();
        return tile;
    }

    private static void Rect(Tilemap map, TileBase tile,
        int x0,int x1,int y0,int y1)
    {
        for(int x=x0;x<=x1;x++)
        for(int y=y0;y<=y1;y++)
            map.SetTile(new Vector3Int(x,y,0),tile);
    }

    private static GameObject NewChild(Transform parent,string name)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent,false);
        return go;
    }

    private static void Room(Transform parent,string id,string display,
        float x,float y,float w,float h,int layer)
    {
        GameObject go=NewChild(parent,id+"_"+display.Replace(' ','_'));
        go.layer=layer;
        go.transform.position=new Vector3(x+w/2f,y+h/2f,0f);
        BoxCollider2D bc=go.AddComponent<BoxCollider2D>();
        bc.isTrigger=true;
        bc.size=new Vector2(w,h);
        RoomVolume room=go.AddComponent<RoomVolume>();
        room.Configure(id,display);
    }

    private static void Marker(Transform parent,string name,float x,float y,
        Sprite sprite,Color color)
    {
        GameObject go=NewChild(parent,name);
        go.transform.position=new Vector3(x,y,0f);
        go.transform.localScale=new Vector3(.8f,1.2f,1f);
        SpriteRenderer sr=go.AddComponent<SpriteRenderer>();
        sr.sprite=sprite;
        sr.color=color;
        sr.sortingOrder=2;
        // No gameplay components: purely positional story anchors.
    }

}
#endif

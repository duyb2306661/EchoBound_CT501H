using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

public static class VeyraProductionBuilder
{
    private const string WorldScene = "Assets/_Project/Scenes/World.unity";
    private const string ChurchInterior = "Assets/_Project/Art/External/Ansimuz/GothicVaniaChurch/bg-interior.png";
    private const string ChurchColumn = "Assets/_Project/Art/Sources/Ansimuz/GothicVaniaChurch/church-column.png";
    private const string LandmarkWindow = "Assets/_Project/Art/Environment/Veyra/Landmarks/SPR_VeyraLandmark_Window.png";
    private const string LandmarkPillar = "Assets/_Project/Art/Environment/Veyra/Landmarks/SPR_VeyraLandmark_Pillar.png";
    private const string LandmarkAltar = "Assets/_Project/Art/Environment/Veyra/Landmarks/SPR_VeyraLandmark_Altar.png";
    private const string LandmarkShrine = "Assets/_Project/Art/Environment/Veyra/Landmarks/SPR_VeyraLandmark_Shrine.png";
    private const string LandmarkSconce = "Assets/_Project/Art/Environment/Veyra/Landmarks/SPR_VeyraLandmark_Sconce.png";
    private const string BellMonument = "Assets/_Project/Art/Environment/Veyra/SPR_BellOfRemembrance_Monument.png";
    private const string StoneTop = "Assets/_Project/Art/Environment/Veyra/SPR_VeyraStoneTop.png";
    private const string StoneTopAlt = "Assets/_Project/Art/Environment/Veyra/SPR_VeyraStoneTopAlt.png";
    private const string StoneBody = "Assets/_Project/Art/Environment/Veyra/SPR_VeyraStoneBody.png";
    private const string BossIdle = "Assets/_Project/Art/Characters/Boss/BellKeeperGuard/SPR_BellKeeperGuard_Idle.png";
    private const string BossAdvance = "Assets/_Project/Art/Characters/Boss/BellKeeperGuard/SPR_BellKeeperGuard_Advance.png";
    private const string BossSlash = "Assets/_Project/Art/Characters/Boss/BellKeeperGuard/SPR_BellKeeperGuard_Slash.png";
    private const string BossHurt = "Assets/_Project/Art/Characters/Boss/BellKeeperGuard/SPR_BellKeeperGuard_Hurt.png";
    private const string BossControllerPath = "Assets/_Project/Animations/Characters/BellKeeper/CTRL_BellKeeperGuard.controller";

    [MenuItem("EchoBound/Production/Rebuild Veyra Art")]
    public static void Rebuild()
    {
        ConfigureImports();
        BuildStoneTiles();
        RuntimeAnimatorController bossController = BuildBossController();
        UpdateBossPrefab(bossController);
        UpdateEnemyFacingMetadata();
        UpdatePlayerAudio();
        BuildWorldScene();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        Debug.Log("VEYRA_PRODUCTION_REBUILD_COMPLETE");
    }

    private static void ConfigureImports()
    {
        foreach (string path in new[] { ChurchInterior, ChurchColumn, LandmarkWindow, LandmarkPillar, LandmarkAltar, LandmarkShrine, LandmarkSconce, BellMonument })
            ConfigureSingle(path, 32f);
        foreach (string path in new[] { StoneTop, StoneTopAlt, StoneBody })
            ConfigureSingle(path, 16f);
        ConfigureSheet(BossIdle, 38, 48, 4, 20f, "BellKeeperIdle");
        ConfigureSheet(BossAdvance, 44, 48, 18, 20f, "BellKeeperAdvance");
        ConfigureSheet(BossSlash, 48, 48, 12, 20f, "BellKeeperSlash");
        ConfigureSheet(BossHurt, 48, 48, 3, 20f, "BellKeeperHurt");
    }

    private static void ConfigureSingle(string path, float ppu)
    {
        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null) return;
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = ppu;
        importer.spritePivot = new Vector2(0.5f, 0.5f);
        importer.filterMode = FilterMode.Point;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.maxTextureSize = 4096;
        importer.SaveAndReimport();
    }

    private static void ConfigureSheet(string path, int frameWidth, int frameHeight, int frameCount, float ppu, string prefix)
    {
        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null) return;
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Multiple;
        importer.spritePixelsPerUnit = ppu;
        importer.filterMode = FilterMode.Point;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.maxTextureSize = 4096;
        var data = new SpriteMetaData[frameCount];
        for (int i = 0; i < frameCount; i++)
        {
            data[i] = new SpriteMetaData
            {
                name = $"{prefix}_{i + 1:00}",
                rect = new Rect(i * frameWidth, 0, frameWidth, frameHeight),
                alignment = (int)SpriteAlignment.Custom,
                pivot = new Vector2(0.5f, 0f),
                border = Vector4.zero
            };
        }
#pragma warning disable CS0618
        importer.spritesheet = data;
#pragma warning restore CS0618
        importer.SaveAndReimport();
    }

    private static void BuildStoneTiles()
    {
        const string folder = "Assets/_Project/Tilemaps/Veyra";
        Directory.CreateDirectory(folder);
        AssetDatabase.Refresh();
        CreateOrUpdateTile(folder + "/TIL_VeyraStoneTop.asset", LoadSingleSprite(StoneTop));
        CreateOrUpdateTile(folder + "/TIL_VeyraStoneTopAlt.asset", LoadSingleSprite(StoneTopAlt));
        CreateOrUpdateTile(folder + "/TIL_VeyraStoneBody.asset", LoadSingleSprite(StoneBody));
    }

    private static void CreateOrUpdateTile(string path, Sprite sprite)
    {
        Tile tile = AssetDatabase.LoadAssetAtPath<Tile>(path);
        if (tile == null)
        {
            tile = ScriptableObject.CreateInstance<Tile>();
            AssetDatabase.CreateAsset(tile, path);
        }
        tile.sprite = sprite;
        tile.color = Color.white;
        tile.colliderType = Tile.ColliderType.None;
        EditorUtility.SetDirty(tile);
    }

    private static RuntimeAnimatorController BuildBossController()
    {
        string animationFolder = "Assets/_Project/Animations/Characters/BellKeeper/Guard";
        Directory.CreateDirectory(animationFolder);
        AssetDatabase.Refresh();
        AnimationClip idle = CreateClip(animationFolder + "/AN_BellKeeperGuard_Idle.anim", BossIdle, 8f, true);
        AnimationClip advance = CreateClip(animationFolder + "/AN_BellKeeperGuard_Advance.anim", BossAdvance, 12f, true);
        AnimationClip slash = CreateClip(animationFolder + "/AN_BellKeeperGuard_Slash.anim", BossSlash, 14f, false);
        AnimationClip hurt = CreateClip(animationFolder + "/AN_BellKeeperGuard_Hurt.anim", BossHurt, 9f, false);
        AnimationClip fallen = CreateStaticClip(animationFolder + "/AN_BellKeeperGuard_Incapacitated.anim", LastSprite(BossHurt));

        AssetDatabase.DeleteAsset(BossControllerPath);
        AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(BossControllerPath);
        controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
        controller.AddParameter("Airborne", AnimatorControllerParameterType.Bool);
        controller.AddParameter("Striking", AnimatorControllerParameterType.Bool);
        controller.AddParameter("Fallen", AnimatorControllerParameterType.Bool);
        controller.AddParameter("Hurt", AnimatorControllerParameterType.Trigger);
        controller.AddParameter("PhaseTransition", AnimatorControllerParameterType.Bool);
        controller.AddParameter("GuardReturn", AnimatorControllerParameterType.Bool);
        AnimatorStateMachine machine = controller.layers[0].stateMachine;
        AnimatorState idleState = machine.AddState("Guard");
        AnimatorState advanceState = machine.AddState("Advance");
        AnimatorState slashState = machine.AddState("Slash");
        AnimatorState hurtState = machine.AddState("Hurt");
        AnimatorState transitionState = machine.AddState("ResonanceStagger");
        AnimatorState returnState = machine.AddState("ReturnGuard");
        AnimatorState fallenState = machine.AddState("Incapacitated");
        idleState.motion = idle;
        advanceState.motion = advance;
        slashState.motion = slash;
        hurtState.motion = hurt;
        transitionState.motion = hurt;
        returnState.motion = advance;
        fallenState.motion = fallen;
        machine.defaultState = idleState;

        AddTransition(idleState, advanceState, false, 0f, "Speed", AnimatorConditionMode.Greater, 0.1f);
        AddTransition(advanceState, idleState, false, 0f, "Speed", AnimatorConditionMode.Less, 0.1f);
        AnimatorStateTransition slashEntry = machine.AddAnyStateTransition(slashState);
        slashEntry.canTransitionToSelf = false;
        AddTransition(slashEntry, false, 0f, "Striking", AnimatorConditionMode.If, 0f);
        AddTransition(slashState, idleState, false, 0f, "Striking", AnimatorConditionMode.IfNot, 0f);
        AnimatorStateTransition hurtEntry = machine.AddAnyStateTransition(hurtState);
        hurtEntry.canTransitionToSelf = false;
        AddTransition(hurtEntry, false, 0f, "Hurt", AnimatorConditionMode.If, 0f);
        AnimatorStateTransition hurtExit = hurtState.AddTransition(idleState);
        hurtExit.hasExitTime = true;
        hurtExit.exitTime = 0.9f;
        hurtExit.duration = 0.04f;
        AnimatorStateTransition fallenEntry = machine.AddAnyStateTransition(fallenState);
        fallenEntry.canTransitionToSelf = false;
        AddTransition(fallenEntry, false, 0f, "Fallen", AnimatorConditionMode.If, 0f);
        AnimatorStateTransition phaseEntry = machine.AddAnyStateTransition(transitionState);
        phaseEntry.canTransitionToSelf = false;
        AddTransition(phaseEntry, false, 0f, "PhaseTransition", AnimatorConditionMode.If, 0f);
        AddTransition(transitionState, idleState, false, 0f, "PhaseTransition", AnimatorConditionMode.IfNot, 0f);
        AnimatorStateTransition returnEntry = machine.AddAnyStateTransition(returnState);
        returnEntry.canTransitionToSelf = false;
        AddTransition(returnEntry, false, 0f, "GuardReturn", AnimatorConditionMode.If, 0f);
        AddTransition(returnState, idleState, false, 0f, "GuardReturn", AnimatorConditionMode.IfNot, 0f);
        EditorUtility.SetDirty(controller);
        return controller;
    }

    private static void AddTransition(AnimatorState from, AnimatorState to, bool exitTime, float exit, string parameter, AnimatorConditionMode mode, float threshold)
    {
        AnimatorStateTransition transition = from.AddTransition(to);
        AddTransition(transition, exitTime, exit, parameter, mode, threshold);
    }

    private static void AddTransition(AnimatorStateTransition transition, bool exitTime, float exit, string parameter, AnimatorConditionMode mode, float threshold)
    {
        transition.hasExitTime = exitTime;
        transition.exitTime = exit;
        transition.duration = 0.04f;
        transition.AddCondition(mode, threshold, parameter);
    }

    private static AnimationClip CreateClip(string path, string sheetPath, float frameRate, bool loop)
    {
        Sprite[] sprites = LoadSprites(sheetPath);
        AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if (clip == null)
        {
            clip = new AnimationClip();
            AssetDatabase.CreateAsset(clip, path);
        }
        clip.frameRate = frameRate;
        var frames = new ObjectReferenceKeyframe[sprites.Length];
        for (int i = 0; i < sprites.Length; i++)
            frames[i] = new ObjectReferenceKeyframe { time = i / frameRate, value = sprites[i] };
        EditorCurveBinding binding = EditorCurveBinding.PPtrCurve(string.Empty, typeof(SpriteRenderer), "m_Sprite");
        AnimationUtility.SetObjectReferenceCurve(clip, binding, frames);
        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = loop;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
        EditorUtility.SetDirty(clip);
        return clip;
    }

    private static AnimationClip CreateStaticClip(string path, Sprite sprite)
    {
        AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if (clip == null)
        {
            clip = new AnimationClip();
            AssetDatabase.CreateAsset(clip, path);
        }
        clip.frameRate = 8f;
        EditorCurveBinding binding = EditorCurveBinding.PPtrCurve(string.Empty, typeof(SpriteRenderer), "m_Sprite");
        AnimationUtility.SetObjectReferenceCurve(clip, binding, new[]
        {
            new ObjectReferenceKeyframe { time = 0f, value = sprite },
            new ObjectReferenceKeyframe { time = 0.125f, value = sprite }
        });
        EditorUtility.SetDirty(clip);
        return clip;
    }

    private static void UpdateBossPrefab(RuntimeAnimatorController controller)
    {
        const string path = "Assets/_Project/Prefabs/Boss/BellKeeperBoss.prefab";
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            root.transform.localScale = Vector3.one;
            SpriteRenderer renderer = root.GetComponent<SpriteRenderer>();
            Animator animator = root.GetComponent<Animator>();
            BoxCollider2D collider = root.GetComponent<BoxCollider2D>();
            if (renderer != null)
            {
                renderer.sprite = LoadSprites(BossIdle).FirstOrDefault();
                renderer.color = Color.white;
                renderer.sortingLayerName = "Gameplay";
                renderer.sortingOrder = 6;
            }
            if (animator != null) animator.runtimeAnimatorController = controller;
            if (collider != null)
            {
                collider.size = new Vector2(1.05f, 2.1f);
                collider.offset = new Vector2(0f, 1.05f);
            }
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    private static void UpdatePlayerAudio()
    {
        const string path = "Assets/_Project/Prefabs/Player/Player.prefab";
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            EchoBoundGameplayAudio audio = root.GetComponent<EchoBoundGameplayAudio>();
            if (audio != null)
            {
                SerializedObject so = new SerializedObject(audio);
                so.FindProperty("jump").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/SFX/Gameplay/SFX_ArenFootstepWood.wav");
                so.FindProperty("land").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/SFX/Gameplay/SFX_ArenLand.wav");
                so.FindProperty("footstep").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/SFX/Gameplay/SFX_ArenFootstepStone.wav");
                so.FindProperty("dash").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/SFX/Gameplay/SFX_EchoDash.wav");
                so.FindProperty("melee").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/SFX/Gameplay/SFX_ArenMeleeSwing.wav");
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    private static void UpdateEnemyFacingMetadata()
    {
        SetFacingMetadata("Assets/_Project/Prefabs/Enemies/SilentHuskCrawler.prefab", "SilentHuskCrawlerPatrol", false);
        SetFacingMetadata("Assets/_Project/Prefabs/Enemies/SilentHuskCrawler 1.prefab", "SilentHuskCrawlerPatrol", false);
        SetFacingMetadata("Assets/_Project/Prefabs/Enemies/SilentHuskHunter.prefab", "SilentHuskHunterAI", true);
        SetFacingMetadata("Assets/_Project/Prefabs/Enemies/SilentHuskHunter 1.prefab", "SilentHuskHunterAI", true);
        SetFacingMetadata("Assets/_Project/Prefabs/Enemies/SilentHuskFlyer.prefab", "SilentHuskFlyerAI", false);
        SetFacingMetadata("Assets/_Project/Prefabs/Enemies/SilentHuskSpitter.prefab", "SilentHuskSpitterAI", false);
    }

    private static void SetFacingMetadata(string path, string componentTypeName, bool sourceFacesRight)
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null) return;
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            MonoBehaviour component = root.GetComponentsInChildren<MonoBehaviour>(true)
                .FirstOrDefault(x => x != null && x.GetType().Name == componentTypeName);
            if (component == null) return;
            SerializedObject so = new SerializedObject(component);
            SerializedProperty property = so.FindProperty("sourceFacesRight");
            if (property == null) return;
            property.boolValue = sourceFacesRight;
            so.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    private static void BuildWorldScene()
    {
        Scene scene = EditorSceneManager.OpenScene(WorldScene, OpenSceneMode.Single);
        GameObject worldLayout = FindSceneObject(scene, "WorldLayout");
        if (worldLayout == null) throw new InvalidOperationException("WorldLayout was not found.");
        GameObject oldBackdrop = FindSceneObject(scene, "VIS_VeyraBackdrop");
        if (oldBackdrop != null) oldBackdrop.SetActive(false);
        GameObject priorRebuild = FindSceneObject(scene, "VIS_VeyraRebuild");
        if (priorRebuild != null) priorRebuild.SetActive(false);
        GameObject existing = FindSceneObject(scene, "WorldArtRoot");
        if (existing != null) UnityEngine.Object.DestroyImmediate(existing);

        GameObject artRoot = NewChild(worldLayout.transform, "WorldArtRoot");
        GameObject far = NewChild(artRoot.transform, "FarCavern");
        GameObject distant = NewChild(artRoot.transform, "DistantArchitecture");
        GameObject mid = NewChild(artRoot.transform, "MidArchitecture");
        GameObject foreground = NewChild(artRoot.transform, "ForegroundAccents");

        Material unlit = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/MAT_VeyraBackdropUnlit.mat");
        Sprite interior = LoadSingleSprite(ChurchInterior);
        Sprite column = LoadSingleSprite(ChurchColumn);
        Sprite window = LoadSingleSprite(LandmarkWindow);
        Sprite pillar = LoadSingleSprite(LandmarkPillar);
        Sprite altar = LoadSingleSprite(LandmarkAltar);
        Sprite shrine = LoadSingleSprite(LandmarkShrine);
        Sprite sconce = LoadSingleSprite(LandmarkSconce);
        Sprite bell = LoadSingleSprite(BellMonument);

        AddSegments(far.transform, interior, unlit, "Far", -120, new[]
        {
            Segment(10f, 2f, 0.42f, 0.52f, 0.60f), Segment(39f, 2f, 0.40f, 0.49f, 0.57f),
            Segment(68f, 1.5f, 0.40f, 0.48f, 0.56f), Segment(54f, -13f, 0.48f, 0.42f, 0.52f),
            Segment(83f, -13f, 0.44f, 0.47f, 0.54f), Segment(112f, -13f, 0.38f, 0.55f, 0.58f),
            Segment(55f, -6.5f, 0.34f, 0.46f, 0.52f), Segment(84.5f, -6.5f, 0.32f, 0.50f, 0.54f),
            Segment(114f, -6.5f, 0.34f, 0.54f, 0.56f),
            Segment(88f, 2f, 0.46f, 0.44f, 0.50f), Segment(117f, 2f, 0.44f, 0.43f, 0.48f),
            Segment(136f, -5.5f, 0.34f, 0.49f, 0.53f), Segment(165f, -5.5f, 0.31f, 0.47f, 0.51f),
            Segment(190f, -5.5f, 0.35f, 0.53f, 0.55f)
        });

        // The source landmark atlas is pre-separated into transparent sprites.  Keeping
        // each motif independent avoids the rectangular atlas seams seen in moving shots.
        AddLandmark(distant.transform, "R01_Window", window, 9f, 2.8f, 0.78f, unlit);
        AddLandmark(distant.transform, "R02_Pillar", pillar, 30f, 2.7f, 0.72f, unlit);
        AddLandmark(distant.transform, "R03_Altar", altar, 56f, 2.4f, 0.72f, unlit);
        AddLandmark(distant.transform, "R04_Shrine", shrine, 54f, -11.4f, 0.78f, unlit);
        AddLandmark(distant.transform, "R05_Window", window, 79f, -11.3f, 0.72f, unlit);
        AddLandmark(distant.transform, "R06_Altar", altar, 105f, -11.4f, 0.70f, unlit);
        AddLandmark(distant.transform, "R07_WestPillar", pillar, 59f, -5.2f, 0.63f, unlit);
        AddLandmark(distant.transform, "R07_CentralShrine", shrine, 84.5f, -5.2f, 0.72f, unlit);
        AddLandmark(distant.transform, "R07_EastPillar", pillar, 110f, -5.2f, 0.63f, unlit);
        AddLandmark(distant.transform, "R08_Window", window, 83f, 2.7f, 0.74f, unlit);
        AddLandmark(distant.transform, "R09_Shrine", shrine, 105f, 2.5f, 0.78f, unlit);
        AddLandmark(distant.transform, "R10_Pillar", pillar, 128f, -4.1f, 0.68f, unlit);
        AddLandmark(distant.transform, "R11_Altar", altar, 152f, -4.1f, 0.70f, unlit);
        AddLandmark(distant.transform, "R12_Window", window, 176f, -4.0f, 0.76f, unlit);

        foreach (float x in new[] { 4f, 16f, 25f, 36f, 48f, 64f, 75f, 91f, 101f, 113f, 122f, 136f, 146f, 160f, 170f, 184f })
        {
            float y = x >= 42f && x <= 119f ? (x < 72f || x > 94f ? -10.2f : 3.2f) : (x >= 120f ? -3.2f : 3.2f);
            AddLandmark(mid.transform, "Sconce_" + x, sconce, x, y, 0.56f, unlit);
        }

        float[] upperColumns = { 20f, 40f, 72f, 94f, 116f };
        foreach (float x in upperColumns) AddRenderer(foreground.transform, "Arch_" + x, column, new Vector3(x, 3f, 0f), new Color(0.58f, 0.64f, 0.67f), "Mid", -3, unlit, false);
        float[] lowerColumns = { 44f, 68f, 93f, 118f };
        foreach (float x in lowerColumns) AddRenderer(foreground.transform, "AshArch_" + x, column, new Vector3(x, -11f, 0f), new Color(0.62f, 0.55f, 0.64f), "Mid", -3, unlit, x % 2f == 0f);
        float[] vaultColumns = { 140f, 164f, 188f };
        foreach (float x in vaultColumns) AddRenderer(foreground.transform, "VaultArch_" + x, column, new Vector3(x, -3.5f, 0f), new Color(0.48f, 0.66f, 0.68f), "Mid", -3, unlit, false);

        AddRenderer(mid.transform, "BellOfRemembrance", bell, new Vector3(176f, -5.5f, 0f), Color.white, "Mid", -1, unlit, false);
        Sprite pulse = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/Environment/VFX/SPR_BellResonancePulse.png");
        GameObject pulseObject = AddRenderer(distant.transform, "BellResonanceHalo", pulse, new Vector3(176f, -5.5f, 0f), new Color(0.54f, 0.86f, 0.83f, 0.35f), "Far", -2, unlit, false);
        pulseObject.transform.localScale = Vector3.one * 2.7f;

        RebuildVisualTilemap(scene);
        MuteGreyboxRenderers(scene);
        ConfigureLights(artRoot.transform, scene);
        ConfigureParallax(artRoot, far.transform, distant.transform, mid.transform, scene);

        BossController boss = UnityEngine.Object.FindFirstObjectByType<BossController>(FindObjectsInactive.Include);
        if (boss != null) boss.transform.localScale = Vector3.one;
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    private static void RebuildVisualTilemap(Scene scene)
    {
        Tilemap ground = FindSceneObject(scene, "GroundTilemap")?.GetComponent<Tilemap>();
        Tilemap visual = FindSceneObject(scene, "TILE_VeyraStone")?.GetComponent<Tilemap>();
        if (ground == null || visual == null) return;
        Tile top = AssetDatabase.LoadAssetAtPath<Tile>("Assets/_Project/Tilemaps/Veyra/TIL_VeyraStoneTop.asset");
        Tile topAlt = AssetDatabase.LoadAssetAtPath<Tile>("Assets/_Project/Tilemaps/Veyra/TIL_VeyraStoneTopAlt.asset");
        Tile body = AssetDatabase.LoadAssetAtPath<Tile>("Assets/_Project/Tilemaps/Veyra/TIL_VeyraStoneBody.asset");
        visual.ClearAllTiles();
        BoundsInt bounds = ground.cellBounds;
        foreach (Vector3Int position in bounds.allPositionsWithin)
        {
            if (!ground.HasTile(position)) continue;
            bool exposed = !ground.HasTile(position + Vector3Int.up);
            visual.SetTile(position, exposed ? (((position.x + position.y) & 3) == 0 ? topAlt : top) : body);
        }
        TilemapRenderer renderer = visual.GetComponent<TilemapRenderer>();
        if (renderer != null)
        {
            renderer.sortingLayerName = "Gameplay";
            renderer.sortingOrder = -10;
        }
        visual.color = new Color(0.58f, 0.66f, 0.70f, 1f);
    }

    private static void MuteGreyboxRenderers(Scene scene)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        foreach (SpriteRenderer renderer in root.GetComponentsInChildren<SpriteRenderer>(true))
        {
            if (renderer.sprite == null) continue;
            string path = AssetDatabase.GetAssetPath(renderer.sprite);
            if (!path.EndsWith("SPR_GreyboxSolid.png", StringComparison.Ordinal)) continue;
            if (renderer.GetComponentInParent<Tilemap>() != null) continue;
            renderer.color = renderer.name.Contains("Dash", StringComparison.OrdinalIgnoreCase)
                ? new Color(0.30f, 0.65f, 0.64f, 0.9f)
                : new Color(0.22f, 0.27f, 0.31f, 0.9f);
        }
    }

    private static void ConfigureLights(Transform parent, Scene scene)
    {
        foreach (Light2D light in scene.GetRootGameObjects().SelectMany(x => x.GetComponentsInChildren<Light2D>(true)))
            if (light.lightType == Light2D.LightType.Global) light.intensity = 0.50f;
        AddPointLight(parent, "EchoShrineLight", new Vector3(105f, -11f, 0f), new Color(0.40f, 0.88f, 0.84f), 0.75f, 7f);
        AddPointLight(parent, "BellDepthLight", new Vector3(128f, -4f, 0f), new Color(0.35f, 0.72f, 0.75f), 0.65f, 6f);
        AddPointLight(parent, "BellHeartLight", new Vector3(176f, -4.5f, 0f), new Color(0.48f, 0.94f, 0.88f), 0.95f, 8f);
    }

    private static void AddPointLight(Transform parent, string name, Vector3 position, Color color, float intensity, float radius)
    {
        GameObject go = NewChild(parent, name);
        go.transform.position = position;
        Light2D light = go.AddComponent<Light2D>();
        light.lightType = Light2D.LightType.Point;
        light.color = color;
        light.intensity = intensity;
        light.pointLightOuterRadius = radius;
        light.pointLightInnerRadius = radius * 0.25f;
    }

    private static void ConfigureParallax(GameObject artRoot, Transform far, Transform distant, Transform mid, Scene scene)
    {
        VeyraWorldArt controller = artRoot.AddComponent<VeyraWorldArt>();
        Camera camera = scene.GetRootGameObjects().SelectMany(x => x.GetComponentsInChildren<Camera>(true)).FirstOrDefault();
        SerializedObject so = new SerializedObject(controller);
        so.FindProperty("viewCamera").objectReferenceValue = camera;
        SerializedProperty layers = so.FindProperty("layers");
        layers.arraySize = 3;
        SetLayer(layers.GetArrayElementAtIndex(0), far, 0.035f, 0.015f, 1.25f);
        SetLayer(layers.GetArrayElementAtIndex(1), distant, 0.02f, 0.008f, 0.8f);
        SetLayer(layers.GetArrayElementAtIndex(2), mid, 0.008f, 0.003f, 0.35f);
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetLayer(SerializedProperty property, Transform root, float horizontal, float vertical, float maximum)
    {
        property.FindPropertyRelative("root").objectReferenceValue = root;
        property.FindPropertyRelative("horizontalDrift").floatValue = horizontal;
        property.FindPropertyRelative("verticalDrift").floatValue = vertical;
        property.FindPropertyRelative("maximumOffset").floatValue = maximum;
    }

    private static void AddSegments(Transform parent, Sprite sprite, Material material, string layer, int order, IEnumerable<ArtSegment> segments)
    {
        int index = 0;
        foreach (ArtSegment segment in segments)
        {
            GameObject renderer = AddRenderer(parent, $"Segment_{index + 1:00}", sprite,
                new Vector3(segment.x, segment.y, 0f), segment.color, layer, order, material, (index & 1) == 1);
            renderer.transform.localScale = new Vector3(1.04f, 1.04f, 1f);
            index++;
        }
    }

    private static GameObject AddRenderer(Transform parent, string name, Sprite sprite, Vector3 position, Color color, string layer, int order, Material material, bool flipX)
    {
        GameObject go = NewChild(parent, name);
        go.transform.position = position;
        SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.color = color;
        renderer.sortingLayerName = layer;
        renderer.sortingOrder = order;
        renderer.flipX = flipX;
        if (material != null) renderer.sharedMaterial = material;
        return go;
    }

    private static void AddLandmark(Transform parent, string name, Sprite sprite, float x, float y, float brightness, Material material)
    {
        Color tint = new Color(brightness * 0.72f, brightness * 0.76f, brightness, 1f);
        AddRenderer(parent, name, sprite, new Vector3(x, y, 0f), tint, "Far", -35, material, false);
    }

    private static ArtSegment Segment(float x, float y, float r, float g, float b) => new ArtSegment(x, y, new Color(r, g, b, 1f));

    private static GameObject NewChild(Transform parent, string name)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        return go;
    }

    private static GameObject FindSceneObject(Scene scene, string name)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            Transform found = root.GetComponentsInChildren<Transform>(true).FirstOrDefault(x => x.name == name);
            if (found != null) return found.gameObject;
        }
        return null;
    }

    private static Sprite LoadSingleSprite(string path) => AssetDatabase.LoadAssetAtPath<Sprite>(path);
    private static Sprite LastSprite(string path) => LoadSprites(path).LastOrDefault();
    private static Sprite[] LoadSprites(string path) => AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().OrderBy(x => x.name, StringComparer.Ordinal).ToArray();

    private readonly struct ArtSegment
    {
        public readonly float x;
        public readonly float y;
        public readonly Color color;
        public ArtSegment(float x, float y, Color color) { this.x = x; this.y = y; this.color = color; }
    }
}

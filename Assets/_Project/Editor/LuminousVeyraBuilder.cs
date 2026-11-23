using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

public static class LuminousVeyraBuilder
{
    private const string WorldScene = "Assets/_Project/Scenes/World.unity";
    private const string DuelystRoot = "Assets/_Project/Art/External/Counterplay/Duelyst/Units";
    private const string ForestRoot = "Assets/_Project/Art/External/LuizMelo/TinyForest";
    private const string SceneRoot = "Assets/_Project/Art/External/Counterplay/Duelyst/Scenes";
    private const string GeneratedAnimations = "Assets/_Project/Animations/LuminousVeyra";
    private const string GeneratedTiles = "Assets/_Project/Tilemaps/LuminousVeyra";

    private static readonly UnitSpec[] Units =
    {
        new UnitSpec("f2_3rdgeneral", "Aren"),
        new UnitSpec("f1_3rdgeneral", "BellKeeper"),
        new UnitSpec("f4_crawler", "Crawler"),
        new UnitSpec("f4_husk", "Hunter"),
        new UnitSpec("neutral_monsterdragonhawk", "Flyer"),
        new UnitSpec("neutral_shadowranged", "Spitter"),
        new UnitSpec("f6_ghostseraphim", "ShadowlessChild"),
        new UnitSpec("f1_ironcliffemonument", "BellResonator"),
        new UnitSpec("f1_sister", "CandleKeeper"),
        new UnitSpec("neutral_owlshadescholar", "NameScribe")
    };

    private static readonly ZoneSpec[] Zones =
    {
        new ZoneSpec("R01", 10f, 2f, 24f, new Color(0.20f,0.58f,0.52f), new Color(0.38f,0.82f,0.67f)),
        new ZoneSpec("R02", 34f, 2f, 24f, new Color(0.18f,0.52f,0.48f), new Color(0.48f,0.78f,0.58f)),
        new ZoneSpec("R03", 59f, 2f, 26f, new Color(0.17f,0.48f,0.50f), new Color(0.42f,0.72f,0.74f)),
        new ZoneSpec("R04", 55f,-12f, 24f, new Color(0.32f,0.42f,0.50f), new Color(0.66f,0.54f,0.68f)),
        new ZoneSpec("R05", 80f,-12f, 25f, new Color(0.27f,0.45f,0.52f), new Color(0.54f,0.68f,0.72f)),
        new ZoneSpec("R06",105f,-12f, 25f, new Color(0.16f,0.55f,0.58f), new Color(0.42f,0.90f,0.82f)),
        new ZoneSpec("R07", 84f, -6f, 55f, new Color(0.20f,0.48f,0.54f), new Color(0.48f,0.78f,0.76f)),
        new ZoneSpec("R08", 84f,  2f, 24f, new Color(0.32f,0.42f,0.54f), new Color(0.68f,0.64f,0.78f)),
        new ZoneSpec("R09",108f,  2f, 25f, new Color(0.30f,0.40f,0.52f), new Color(0.74f,0.62f,0.76f)),
        new ZoneSpec("R10",130f, -5f, 23f, new Color(0.18f,0.44f,0.54f), new Color(0.36f,0.76f,0.82f)),
        new ZoneSpec("R11",153f, -5f, 24f, new Color(0.25f,0.38f,0.52f), new Color(0.56f,0.70f,0.84f)),
        new ZoneSpec("R12",177f, -5f, 24f, new Color(0.20f,0.50f,0.56f), new Color(0.78f,0.86f,0.72f))
    };

    [MenuItem("EchoBound/Production/Rebuild Luminous Veyra")]
    public static void Rebuild()
    {
        Directory.CreateDirectory(GeneratedAnimations);
        Directory.CreateDirectory(GeneratedTiles);
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        ConfigureForestImports();
        foreach (UnitSpec unit in Units) ConfigureDuelystAtlas(unit.id);
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        RuntimeAnimatorController player = BuildPlayerController();
        RuntimeAnimatorController boss = BuildBossController();
        var enemies = new Dictionary<string, RuntimeAnimatorController>
        {
            ["Crawler"] = BuildHuskController("f4_crawler", "Crawler"),
            ["Hunter"] = BuildHuskController("f4_husk", "Hunter"),
            ["Flyer"] = BuildHuskController("neutral_monsterdragonhawk", "Flyer"),
            ["Spitter"] = BuildHuskController("neutral_shadowranged", "Spitter")
        };
        RuntimeAnimatorController candle = BuildAmbientController("f1_sister", "CandleKeeper");
        RuntimeAnimatorController scribe = BuildAmbientController("neutral_owlshadescholar", "NameScribe");
        RuntimeAnimatorController child = BuildAmbientController("f6_ghostseraphim", "ShadowlessChild");

        // Keep gameplay roots at unit scale so existing colliders, probes and attack origins do not move.
        // Duelyst units are sized by their importer PPU instead of Transform scaling.
        UpdateCharacterPrefab("Assets/_Project/Prefabs/Player/Player.prefab", player, "f2_3rdgeneral", 1f, new Color(0.82f,0.96f,1f));
        UpdateCharacterPrefab("Assets/_Project/Prefabs/Boss/BellKeeperBoss.prefab", boss, "f1_3rdgeneral", 1f, new Color(0.70f,0.90f,0.92f));
        UpdateCharacterPrefab("Assets/_Project/Prefabs/Enemies/SilentHuskCrawler.prefab", enemies["Crawler"], "f4_crawler", 1f, new Color(0.52f,0.82f,0.72f));
        UpdateCharacterPrefab("Assets/_Project/Prefabs/Enemies/SilentHuskHunter.prefab", enemies["Hunter"], "f4_husk", 1f, new Color(0.56f,0.76f,0.70f));
        UpdateCharacterPrefab("Assets/_Project/Prefabs/Enemies/SilentHuskFlyer.prefab", enemies["Flyer"], "neutral_monsterdragonhawk", 1f, new Color(0.58f,0.88f,0.86f));
        UpdateCharacterPrefab("Assets/_Project/Prefabs/Enemies/SilentHuskSpitter.prefab", enemies["Spitter"], "neutral_shadowranged", 1f, new Color(0.68f,0.76f,0.90f));

        BuildWorldScene(player, boss, enemies, candle, scribe, child);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        Debug.Log("LUMINOUS_VEYRA_REBUILD_COMPLETE");
    }

    private static void ConfigureForestImports()
    {
        ConfigureSingle(ForestRoot + "/Background/Layer_01.png", 32f, FilterMode.Bilinear);
        ConfigureSingle(ForestRoot + "/Background/Layer_02.png", 32f, FilterMode.Bilinear);
        ConfigureSingle(ForestRoot + "/Background/Layer_03.png", 32f, FilterMode.Bilinear);
        ConfigureGrid(ForestRoot + "/Tileset(16x16)/Tileset.png", 16, 16, 16f, "RootTile");
        ConfigureSingle(SceneRoot + "/obsidian_woods_obsidian_woods_background.jpg", 100f, FilterMode.Bilinear);
        ConfigureSingle(SceneRoot + "/obsidian_woods_obsidian_woods_cliff.png", 100f, FilterMode.Bilinear);
        ConfigureSingle(SceneRoot + "/obsidian_woods_obsidian_woods_pillar.png", 100f, FilterMode.Bilinear);
        ConfigureSingle(SceneRoot + "/obsidian_woods_obsidian_woods_light_ray.jpg", 100f, FilterMode.Bilinear);
        ConfigureSingle(SceneRoot + "/frostfire_pillars_far.png", 100f, FilterMode.Bilinear);
        ConfigureSingle(SceneRoot + "/frostfire_pillars_near.png", 100f, FilterMode.Bilinear);
    }

    private static void ConfigureSingle(string path, float ppu, FilterMode filter)
    {
        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null) return;
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = ppu;
        importer.spritePivot = new Vector2(0.5f, 0.5f);
        importer.filterMode = filter;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.maxTextureSize = 4096;
        importer.SaveAndReimport();
    }

    private static void ConfigureGrid(string path, int width, int height, float ppu, string prefix)
    {
        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null) return;
        Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if (texture == null) return;
        var data = new List<SpriteMetaData>();
        int index = 0;
        for (int y = 0; y < texture.height; y += height)
        for (int x = 0; x < texture.width; x += width)
            data.Add(new SpriteMetaData { name = $"{prefix}_{index++:00}", rect = new Rect(x,y,width,height), alignment=(int)SpriteAlignment.Center, pivot=new Vector2(0.5f,0.5f) });
        ApplySheet(importer, ppu, data.ToArray());
    }

    private static void ConfigureDuelystAtlas(string id)
    {
        string pngPath = DuelystRoot + "/" + id + ".png";
        string plistPath = DuelystRoot + "/" + id + ".plist";
        TextureImporter importer = AssetImporter.GetAtPath(pngPath) as TextureImporter;
        Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(pngPath);
        if (importer == null || texture == null || !File.Exists(plistPath)) return;

        string xml = File.ReadAllText(plistPath);
        var matches = Regex.Matches(xml,
            @"<key>([^<]+\.png)</key>\s*<dict>.*?<key>frame</key>\s*<string>\{\{(\d+),(\d+)\},\{(\d+),(\d+)\}\}</string>",
            RegexOptions.Singleline);
        var sprites = new List<SpriteMetaData>(matches.Count);
        foreach (Match match in matches)
        {
            int x = int.Parse(match.Groups[2].Value, CultureInfo.InvariantCulture);
            int top = int.Parse(match.Groups[3].Value, CultureInfo.InvariantCulture);
            int width = int.Parse(match.Groups[4].Value, CultureInfo.InvariantCulture);
            int height = int.Parse(match.Groups[5].Value, CultureInfo.InvariantCulture);
            sprites.Add(new SpriteMetaData
            {
                name = Path.GetFileNameWithoutExtension(match.Groups[1].Value),
                rect = new Rect(x, texture.height - top - height, width, height),
                alignment = (int)SpriteAlignment.Custom,
                pivot = new Vector2(0.5f, 0.10f),
                border = Vector4.zero
            });
        }
        ApplySheet(importer, 38f, sprites.ToArray());
    }

    private static void ApplySheet(TextureImporter importer, float ppu, SpriteMetaData[] data)
    {
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Multiple;
        importer.spritePixelsPerUnit = ppu;
        importer.filterMode = FilterMode.Point;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.maxTextureSize = 4096;
#pragma warning disable CS0618
        importer.spritesheet = data;
#pragma warning restore CS0618
        importer.SaveAndReimport();
    }

    private static RuntimeAnimatorController BuildPlayerController()
    {
        AnimationClip idle = Clip("f2_3rdgeneral", "idle", "Aren_Idle", 10f, true);
        AnimationClip run = Clip("f2_3rdgeneral", "run", "Aren_Run", 14f, true);
        AnimationClip jump = Clip("f2_3rdgeneral", "caststart", "Aren_Jump", 12f, false);
        AnimationClip attack = Clip("f2_3rdgeneral", "attack", "Aren_Attack", 18f, false);
        AnimationClip hurt = Clip("f2_3rdgeneral", "hit", "Aren_Hurt", 12f, false);
        string path = GeneratedAnimations + "/CTRL_Aren_Luminous.controller";
        DeleteAsset(path);
        AnimatorController c = AnimatorController.CreateAnimatorControllerAtPath(path);
        c.AddParameter("Speed", AnimatorControllerParameterType.Float);
        c.AddParameter("Airborne", AnimatorControllerParameterType.Bool);
        c.AddParameter("Attack", AnimatorControllerParameterType.Trigger);
        c.AddParameter("Hurt", AnimatorControllerParameterType.Trigger);
        AnimatorStateMachine sm = c.layers[0].stateMachine;
        AnimatorState sIdle=sm.AddState("Idle"), sRun=sm.AddState("Run"), sJump=sm.AddState("Jump"), sAttack=sm.AddState("Attack"), sHurt=sm.AddState("Hurt");
        sIdle.motion=idle; sRun.motion=run; sJump.motion=jump; sAttack.motion=attack; sHurt.motion=hurt; sm.defaultState=sIdle;
        Cond(sIdle.AddTransition(sRun), "Speed", AnimatorConditionMode.Greater, 0.1f);
        Cond(sRun.AddTransition(sIdle), "Speed", AnimatorConditionMode.Less, 0.1f);
        Cond(sm.AddAnyStateTransition(sJump), "Airborne", AnimatorConditionMode.If, 0f);
        Cond(sJump.AddTransition(sIdle), "Airborne", AnimatorConditionMode.IfNot, 0f);
        Trigger(sm.AddAnyStateTransition(sAttack), "Attack"); Exit(sAttack.AddTransition(sIdle), 0.88f);
        Trigger(sm.AddAnyStateTransition(sHurt), "Hurt"); Exit(sHurt.AddTransition(sIdle), 0.88f);
        return c;
    }

    private static RuntimeAnimatorController BuildBossController()
    {
        AnimationClip idle=Clip("f1_3rdgeneral","idle","BellKeeper_Idle",9f,true);
        AnimationClip run=Clip("f1_3rdgeneral","run","BellKeeper_Advance",12f,true);
        AnimationClip attack=Clip("f1_3rdgeneral","attack","BellKeeper_Slash",16f,false);
        AnimationClip hurt=Clip("f1_3rdgeneral","hit","BellKeeper_Hurt",12f,false);
        AnimationClip fallen=Clip("f1_3rdgeneral","death","BellKeeper_Incapacitated",10f,false);
        string path=GeneratedAnimations+"/CTRL_BellKeeper_Luminous.controller"; DeleteAsset(path);
        AnimatorController c=AnimatorController.CreateAnimatorControllerAtPath(path);
        c.AddParameter("Speed",AnimatorControllerParameterType.Float); c.AddParameter("Airborne",AnimatorControllerParameterType.Bool); c.AddParameter("Striking",AnimatorControllerParameterType.Bool);
        c.AddParameter("Fallen",AnimatorControllerParameterType.Bool); c.AddParameter("Hurt",AnimatorControllerParameterType.Trigger);
        c.AddParameter("PhaseTransition",AnimatorControllerParameterType.Bool); c.AddParameter("GuardReturn",AnimatorControllerParameterType.Bool);
        AnimatorStateMachine sm=c.layers[0].stateMachine;
        AnimatorState a=sm.AddState("Guard"), r=sm.AddState("Advance"), at=sm.AddState("Slash"), h=sm.AddState("Hurt"), f=sm.AddState("Incapacitated");
        a.motion=idle;r.motion=run;at.motion=attack;h.motion=hurt;f.motion=fallen;sm.defaultState=a;
        Cond(a.AddTransition(r),"Speed",AnimatorConditionMode.Greater,0.1f); Cond(r.AddTransition(a),"Speed",AnimatorConditionMode.Less,0.1f);
        Cond(sm.AddAnyStateTransition(at),"Striking",AnimatorConditionMode.If,0); Cond(at.AddTransition(a),"Striking",AnimatorConditionMode.IfNot,0);
        Trigger(sm.AddAnyStateTransition(h),"Hurt"); Exit(h.AddTransition(a),0.85f); Cond(sm.AddAnyStateTransition(f),"Fallen",AnimatorConditionMode.If,0);
        return c;
    }

    private static RuntimeAnimatorController BuildHuskController(string id, string name)
    {
        AnimationClip idle=Clip(id,"idle",name+"_Idle",8f,true); AnimationClip run=Clip(id,"run",name+"_Move",12f,true);
        AnimationClip hurt=Clip(id, HasAction(id,"hit")?"hit":"damage",name+"_Hurt",10f,false); AnimationClip fallen=Clip(id,"death",name+"_Fallen",9f,false);
        string path=GeneratedAnimations+"/CTRL_"+name+"_Luminous.controller"; DeleteAsset(path); AnimatorController c=AnimatorController.CreateAnimatorControllerAtPath(path);
        c.AddParameter("Speed",AnimatorControllerParameterType.Float); c.AddParameter("Fallen",AnimatorControllerParameterType.Bool); c.AddParameter("Hurt",AnimatorControllerParameterType.Trigger);
        AnimatorStateMachine sm=c.layers[0].stateMachine; AnimatorState a=sm.AddState("Idle"),r=sm.AddState("Move"),h=sm.AddState("Hurt"),f=sm.AddState("Fallen");
        a.motion=idle;r.motion=run;h.motion=hurt;f.motion=fallen;sm.defaultState=a; Cond(a.AddTransition(r),"Speed",AnimatorConditionMode.Greater,0.08f); Cond(r.AddTransition(a),"Speed",AnimatorConditionMode.Less,0.08f);
        Trigger(sm.AddAnyStateTransition(h),"Hurt"); Exit(h.AddTransition(a),0.85f); Cond(sm.AddAnyStateTransition(f),"Fallen",AnimatorConditionMode.If,0); return c;
    }

    private static RuntimeAnimatorController BuildAmbientController(string id, string name)
    {
        AnimationClip idle=Clip(id,"idle",name+"_Idle",8f,true); string path=GeneratedAnimations+"/CTRL_"+name+"_Luminous.controller"; DeleteAsset(path);
        AnimatorController c=AnimatorController.CreateAnimatorControllerAtPath(path); AnimatorState state=c.layers[0].stateMachine.AddState("Idle"); state.motion=idle; c.layers[0].stateMachine.defaultState=state; return c;
    }

    private static AnimationClip Clip(string id,string action,string name,float fps,bool loop)
    {
        string path=GeneratedAnimations+"/AN_"+name+".anim"; AnimationClip clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if(clip==null){clip=new AnimationClip();AssetDatabase.CreateAsset(clip,path);} clip.frameRate=fps;
        Sprite[] frames=LoadSprites(id).Where(s=>s.name.StartsWith(id+"_"+action+"_",StringComparison.Ordinal)).OrderBy(s=>s.name,StringComparer.Ordinal).ToArray();
        if(frames.Length==0) frames=LoadSprites(id).Take(1).ToArray();
        EditorCurveBinding binding=EditorCurveBinding.PPtrCurve(string.Empty,typeof(SpriteRenderer),"m_Sprite");
        ObjectReferenceKeyframe[] keys=frames.Select((s,i)=>new ObjectReferenceKeyframe{time=i/fps,value=s}).ToArray(); AnimationUtility.SetObjectReferenceCurve(clip,binding,keys);
        SerializedObject so=new SerializedObject(clip); so.FindProperty("m_AnimationClipSettings.m_LoopTime").boolValue=loop; so.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(clip); return clip;
    }

    private static bool HasAction(string id,string action)=>LoadSprites(id).Any(s=>s.name.StartsWith(id+"_"+action+"_",StringComparison.Ordinal));
    private static Sprite[] LoadSprites(string id)=>AssetDatabase.LoadAllAssetsAtPath(DuelystRoot+"/"+id+".png").OfType<Sprite>().OrderBy(s=>s.name,StringComparer.Ordinal).ToArray();

    private static void UpdateCharacterPrefab(string path,RuntimeAnimatorController controller,string id,float scale,Color tint)
    {
        GameObject root=PrefabUtility.LoadPrefabContents(path); try
        {
            SpriteRenderer renderer=root.GetComponent<SpriteRenderer>()??root.GetComponentInChildren<SpriteRenderer>(true); Animator animator=root.GetComponent<Animator>()??root.AddComponent<Animator>();
            if(renderer!=null){renderer.sprite=LoadSprites(id).FirstOrDefault(s=>s.name.Contains("_idle_"))??LoadSprites(id).FirstOrDefault();renderer.color=tint;renderer.sortingLayerName="Gameplay";renderer.sortingOrder=12;renderer.flipX=false;}
            animator.runtimeAnimatorController=controller; if(root.GetComponent<EchoBoundMotionAnimator>()==null) root.AddComponent<EchoBoundMotionAnimator>(); root.transform.localScale=Vector3.one*scale;
            PrefabUtility.SaveAsPrefabAsset(root,path);
        }
        finally{PrefabUtility.UnloadPrefabContents(root);}
    }

    private static void BuildWorldScene(RuntimeAnimatorController player,RuntimeAnimatorController boss,Dictionary<string,RuntimeAnimatorController> enemies,RuntimeAnimatorController candle,RuntimeAnimatorController scribe,RuntimeAnimatorController child)
    {
        Scene scene=EditorSceneManager.OpenScene(WorldScene,OpenSceneMode.Single); GameObject layout=Find(scene,"WorldLayout"); if(layout==null)throw new InvalidOperationException("WorldLayout not found");
        foreach(string oldName in new[]{"VIS_VeyraBackdrop","VIS_VeyraRebuild","WorldArtRoot"}){GameObject old=Find(scene,oldName);if(old!=null)old.SetActive(false);}
        GameObject prior=Find(scene,"LuminousWorldArt");if(prior!=null)UnityEngine.Object.DestroyImmediate(prior);
        GameObject art=Child(layout.transform,"LuminousWorldArt"); GameObject far=Child(art.transform,"FarRoots"); GameObject mid=Child(art.transform,"MidRoots"); GameObject fore=Child(art.transform,"ForegroundRoots");
        Sprite painted=AssetDatabase.LoadAssetAtPath<Sprite>(SceneRoot+"/obsidian_woods_obsidian_woods_background.jpg");
        Sprite cliff=AssetDatabase.LoadAssetAtPath<Sprite>(SceneRoot+"/obsidian_woods_obsidian_woods_cliff.png");
        Sprite stonePillar=AssetDatabase.LoadAssetAtPath<Sprite>(SceneRoot+"/obsidian_woods_obsidian_woods_pillar.png");
        Sprite arches=AssetDatabase.LoadAssetAtPath<Sprite>(SceneRoot+"/frostfire_pillars_far.png");
        Material unlit=AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/MAT_VeyraBackdropUnlit.mat");
        foreach(ZoneSpec z in Zones)
        {
            Color deep=Color.Lerp(z.baseColor,Color.white,0.22f); Color middle=Color.Lerp(z.baseColor,Color.white,0.34f);
            GameObject a=Renderer(far.transform,z.id+"_PaintedDepth",painted,new Vector3(z.x,z.y+0.4f,0),deep,"Far",-120,unlit); a.transform.localScale=new Vector3(z.width/19.2f,1.05f,1);
            GameObject b=Renderer(mid.transform,z.id+"_CavernShelf",cliff,new Vector3(z.x,z.y-1.0f,0),middle,"Far",-72,unlit); b.transform.localScale=new Vector3(z.width/19.2f,0.88f,1);
            GameObject left=Renderer(mid.transform,z.id+"_PillarLeft",stonePillar,new Vector3(z.x-z.width*0.40f,z.y+1.2f,0),Color.Lerp(z.baseColor,Color.white,0.20f),"Far",-42,unlit); left.transform.localScale=Vector3.one*0.78f;
            GameObject right=Renderer(mid.transform,z.id+"_PillarRight",stonePillar,new Vector3(z.x+z.width*0.40f,z.y+1.2f,0),Color.Lerp(z.baseColor,Color.white,0.15f),"Far",-42,unlit); right.transform.localScale=new Vector3(-0.78f,0.78f,1f);
            if(z.id=="R08"||z.id=="R09"||z.id=="R10"||z.id=="R11"||z.id=="R12") { GameObject arch=Renderer(mid.transform,z.id+"_VeyraArcade",arches,new Vector3(z.x,z.y+1.4f,0),Color.Lerp(z.baseColor,Color.white,0.08f),"Far",-50,unlit); arch.transform.localScale=new Vector3(z.width/16.8f,0.82f,1f); }
            AddLight(art.transform,z.id+"_MemoryLight",new Vector3(z.x,z.y,0),z.lightColor,z.id=="R12"?1.25f:0.78f,z.id=="R12"?10f:6.5f);
        }
        BuildTiles(scene); BuildBellChamber(art.transform,unlit); ConfigureParallax(art,far.transform,mid.transform,fore.transform,scene); ConfigureSceneLighting(scene); AssignSceneActors(scene,player,boss,enemies,candle,scribe,child);
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
    }

    private static void BuildTiles(Scene scene)
    {
        Sprite[] sprites=AssetDatabase.LoadAllAssetsAtPath(ForestRoot+"/Tileset(16x16)/Tileset.png").OfType<Sprite>().OrderBy(s=>s.name,StringComparer.Ordinal).ToArray(); if(sprites.Length==0)return;
        Tile top=TileAsset(GeneratedTiles+"/TIL_LuminousRootTop.asset",sprites[Math.Min(9,sprites.Length-1)]); Tile body=TileAsset(GeneratedTiles+"/TIL_LuminousRootBody.asset",sprites[Math.Min(17,sprites.Length-1)]);
        Tilemap source=Find(scene,"GroundTilemap")?.GetComponent<Tilemap>(); Tilemap target=Find(scene,"TILE_VeyraStone")?.GetComponent<Tilemap>(); if(source==null||target==null)return; target.ClearAllTiles();
        foreach(Vector3Int p in source.cellBounds.allPositionsWithin)if(source.HasTile(p))target.SetTile(p,!source.HasTile(p+Vector3Int.up)?top:body);
        TilemapRenderer sourceRenderer=source.GetComponent<TilemapRenderer>(); if(sourceRenderer!=null)sourceRenderer.enabled=false;
        target.color=new Color(0.90f,1f,0.94f,1f); TilemapRenderer tr=target.GetComponent<TilemapRenderer>();if(tr!=null){tr.sortingLayerName="Gameplay";tr.sortingOrder=-8;}
    }

    private static Tile TileAsset(string path,Sprite sprite){Tile t=AssetDatabase.LoadAssetAtPath<Tile>(path);if(t==null){t=ScriptableObject.CreateInstance<Tile>();AssetDatabase.CreateAsset(t,path);}t.sprite=sprite;t.colliderType=Tile.ColliderType.None;EditorUtility.SetDirty(t);return t;}

    private static void BuildBellChamber(Transform root,Material material)
    {
        GameObject old=GameObject.Find("VIS_BellOfRemembrance_R12");if(old!=null)old.SetActive(false); Sprite resonator=LoadSprites("f1_ironcliffemonument").FirstOrDefault(s=>s.name.Contains("_idle_"))??LoadSprites("f1_ironcliffemonument").FirstOrDefault();
        GameObject chamber=Child(root,"R12_HeartBell_Art"); GameObject bell=Renderer(chamber.transform,"BellOfRemembrance_Luminous",resonator,new Vector3(176f,-6.25f,0),new Color(0.78f,0.94f,0.88f),"Mid",4,material);bell.transform.localScale=Vector3.one*1.72f;
        Sprite halo=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/Environment/VFX/SPR_BellResonancePulse.png");
        for(int i=0;i<3;i++){GameObject h=Renderer(chamber.transform,"ResonanceHalo_"+i,halo,new Vector3(176f,-4.8f,0),new Color(0.42f+0.12f*i,0.88f,0.82f,0.22f-0.04f*i),"Far",-8-i,material);h.transform.localScale=Vector3.one*(2.4f+i*1.35f);}
        for(int i=-2;i<=2;i++)AddLight(chamber.transform,"BellRay_"+(i+2),new Vector3(176f+i*1.6f,-3.4f,0),new Color(0.55f,0.96f,0.88f),0.42f,3.2f);
    }

    private static void AssignSceneActors(Scene scene,RuntimeAnimatorController player,RuntimeAnimatorController boss,Dictionary<string,RuntimeAnimatorController> enemies,RuntimeAnimatorController candle,RuntimeAnimatorController scribe,RuntimeAnimatorController child)
    {
        PlayerController playerObject=UnityEngine.Object.FindObjectsByType<PlayerController>(FindObjectsInactive.Include,FindObjectsSortMode.None).FirstOrDefault(x=>x.gameObject.scene==scene);
        BossController bossObject=UnityEngine.Object.FindObjectsByType<BossController>(FindObjectsInactive.Include,FindObjectsSortMode.None).FirstOrDefault(x=>x.gameObject.scene==scene);
        AssignActor(playerObject!=null?playerObject.gameObject:Find(scene,"Player"),player,"f2_3rdgeneral",1f,new Color(0.86f,0.97f,1f));
        AssignActor(bossObject!=null?bossObject.gameObject:Find(scene,"BellKeeperAnchor")??Find(scene,"BellKeeperGuardAnchor_R11"),boss,"f1_3rdgeneral",1f,new Color(0.72f,0.90f,0.92f));
        AssignActor(Find(scene,"NPC_CandleKeeper_R01"),candle,"f1_sister",1f,new Color(1f,0.82f,0.58f)); AssignActor(Find(scene,"NPC_NameScribe_R08"),scribe,"neutral_owlshadescholar",1f,new Color(0.76f,0.86f,1f)); AssignActor(Find(scene,"NPC_ShadowlessChild_R10"),child,"f6_ghostseraphim",1f,new Color(0.48f,0.90f,1f,0.92f));
        foreach(SilentHuskCrawlerPatrol x in UnityEngine.Object.FindObjectsByType<SilentHuskCrawlerPatrol>(FindObjectsInactive.Include,FindObjectsSortMode.None).Where(x=>x.gameObject.scene==scene))AssignActor(x.gameObject,enemies["Crawler"],"f4_crawler",1f,new Color(0.52f,0.82f,0.72f));
        foreach(SilentHuskHunterAI x in UnityEngine.Object.FindObjectsByType<SilentHuskHunterAI>(FindObjectsInactive.Include,FindObjectsSortMode.None).Where(x=>x.gameObject.scene==scene))AssignActor(x.gameObject,enemies["Hunter"],"f4_husk",1f,new Color(0.56f,0.76f,0.70f));
        foreach(SilentHuskFlyerAI x in UnityEngine.Object.FindObjectsByType<SilentHuskFlyerAI>(FindObjectsInactive.Include,FindObjectsSortMode.None).Where(x=>x.gameObject.scene==scene))AssignActor(x.gameObject,enemies["Flyer"],"neutral_monsterdragonhawk",1f,new Color(0.58f,0.88f,0.86f));
        foreach(SilentHuskSpitterAI x in UnityEngine.Object.FindObjectsByType<SilentHuskSpitterAI>(FindObjectsInactive.Include,FindObjectsSortMode.None).Where(x=>x.gameObject.scene==scene))AssignActor(x.gameObject,enemies["Spitter"],"neutral_shadowranged",1f,new Color(0.68f,0.76f,0.90f));
    }

    private static void AssignActor(GameObject go,RuntimeAnimatorController controller,string id,float scale,Color tint)
    {
        if(go==null)return;
        SpriteRenderer[] renderers=go.GetComponentsInChildren<SpriteRenderer>(true);
        SpriteRenderer sr=renderers.FirstOrDefault(r=>r.name.StartsWith("VIS_",StringComparison.Ordinal))??go.GetComponent<SpriteRenderer>()??renderers.FirstOrDefault();
        foreach(SpriteRenderer other in renderers) if(other!=sr) other.enabled=false;
        Animator an=sr!=null?(sr.GetComponent<Animator>()??sr.gameObject.AddComponent<Animator>()):(go.GetComponent<Animator>()??go.AddComponent<Animator>());an.runtimeAnimatorController=controller;
        if(sr!=null){sr.enabled=true;sr.sprite=LoadSprites(id).FirstOrDefault(s=>s.name.Contains("_idle_"))??LoadSprites(id).FirstOrDefault();sr.color=tint;sr.sortingLayerName="Gameplay";sr.sortingOrder=16;sr.flipX=false;sr.transform.localScale=Vector3.one;}
        go.transform.localScale=Vector3.one*scale;
    }

    private static void ConfigureSceneLighting(Scene scene)
    {
        foreach(Light2D l in scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Light2D>(true)))if(l.lightType==Light2D.LightType.Global){l.intensity=0.95f;l.color=new Color(0.78f,0.86f,0.90f);}
        Camera camera=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Camera>(true)).FirstOrDefault();if(camera!=null){camera.backgroundColor=new Color(0.018f,0.04f,0.055f);camera.allowHDR=true;}
    }

    private static void ConfigureParallax(GameObject art,Transform far,Transform mid,Transform fore,Scene scene)
    {
        VeyraWorldArt controller=art.AddComponent<VeyraWorldArt>();SerializedObject so=new SerializedObject(controller);so.FindProperty("viewCamera").objectReferenceValue=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Camera>(true)).FirstOrDefault();SerializedProperty layers=so.FindProperty("layers");layers.arraySize=3;
        Layer(layers.GetArrayElementAtIndex(0),far,0.025f,0.01f,1.2f);Layer(layers.GetArrayElementAtIndex(1),mid,0.012f,0.005f,0.65f);Layer(layers.GetArrayElementAtIndex(2),fore,0.004f,0.002f,0.22f);so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void Layer(SerializedProperty p,Transform root,float x,float y,float max){p.FindPropertyRelative("root").objectReferenceValue=root;p.FindPropertyRelative("horizontalDrift").floatValue=x;p.FindPropertyRelative("verticalDrift").floatValue=y;p.FindPropertyRelative("maximumOffset").floatValue=max;}
    private static void AddLight(Transform parent,string name,Vector3 pos,Color color,float intensity,float radius){GameObject go=Child(parent,name);go.transform.position=pos;Light2D l=go.AddComponent<Light2D>();l.lightType=Light2D.LightType.Point;l.color=color;l.intensity=intensity;l.pointLightInnerRadius=radius*0.22f;l.pointLightOuterRadius=radius;}
    private static GameObject Renderer(Transform parent,string name,Sprite sprite,Vector3 pos,Color color,string layer,int order,Material material){GameObject go=Child(parent,name);go.transform.position=pos;SpriteRenderer sr=go.AddComponent<SpriteRenderer>();sr.sprite=sprite;sr.color=color;sr.sortingLayerName=layer;sr.sortingOrder=order;if(material!=null)sr.sharedMaterial=material;return go;}
    private static GameObject Child(Transform parent,string name){GameObject go=new GameObject(name);go.transform.SetParent(parent,false);return go;}
    private static GameObject Find(Scene scene,string name)=>scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).FirstOrDefault(t=>t.name==name)?.gameObject;
    private static void DeleteAsset(string path){if(AssetDatabase.LoadMainAssetAtPath(path)!=null)AssetDatabase.DeleteAsset(path);}
    private static void Cond(AnimatorStateTransition t,string p,AnimatorConditionMode m,float v){t.hasExitTime=false;t.duration=0.05f;t.AddCondition(m,v,p);}
    private static void Trigger(AnimatorStateTransition t,string p){Cond(t,p,AnimatorConditionMode.If,0f);}
    private static void Exit(AnimatorStateTransition t,float time){t.hasExitTime=true;t.exitTime=time;t.duration=0.05f;}

    private readonly struct UnitSpec{public readonly string id;public readonly string role;public UnitSpec(string id,string role){this.id=id;this.role=role;}}
    private readonly struct ZoneSpec{public readonly string id;public readonly float x,y,width;public readonly Color baseColor,lightColor;public ZoneSpec(string id,float x,float y,float width,Color baseColor,Color lightColor){this.id=id;this.x=x;this.y=y;this.width=width;this.baseColor=baseColor;this.lightColor=lightColor;}}
}

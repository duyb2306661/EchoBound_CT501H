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

public static class EchoBoundCohesiveArtBuilder
{
    private const string WorldScene = "Assets/_Project/Scenes/World.unity";
    private const string Pack = "Assets/_Project/Art/External/Kenney/NewPlatformerPack";
    private const string Backgrounds = Pack + "/Sprites/Backgrounds/Double";
    private const string Characters = Pack + "/Sprites/Characters/Double";
    private const string Enemies = Pack + "/Sprites/Enemies/Double";
    private const string Tiles = Pack + "/Sprites/Tiles/Double";
    private const string GeneratedArt = "Assets/_Project/Art/Generated/CohesiveV4";
    private const string Generated = "Assets/_Project/Animations/CohesiveV4";
    private const string GeneratedTiles = "Assets/_Project/Tilemaps/CohesiveV4";
    private const string ArenStrip = GeneratedArt + "/SPR_Aren_Strip_v4.png";
    private const string BellKeeperStrip = GeneratedArt + "/SPR_BellKeeper_Strip_v4.png";
    private const string NpcStrip = GeneratedArt + "/SPR_NarrativeNPCs_Strip_v4.png";

    private static readonly Zone[] Zones =
    {
        new Zone("R01",10f,2f,24f,Theme.Root,new Color(.10f,.32f,.39f),new Color(.34f,.82f,.72f)),
        new Zone("R02",34f,2f,24f,Theme.Root,new Color(.11f,.29f,.38f),new Color(.38f,.72f,.69f)),
        new Zone("R03",59f,2f,26f,Theme.Gap,new Color(.12f,.27f,.42f),new Color(.44f,.70f,.86f)),
        new Zone("R04",55f,-12f,24f,Theme.Chapel,new Color(.24f,.23f,.38f),new Color(.75f,.54f,.76f)),
        new Zone("R05",80f,-12f,25f,Theme.Chapel,new Color(.21f,.24f,.39f),new Color(.68f,.56f,.79f)),
        new Zone("R06",105f,-12f,25f,Theme.Shrine,new Color(.09f,.32f,.39f),new Color(.45f,.94f,.82f)),
        new Zone("R07",84f,-6f,55f,Theme.Shaft,new Color(.10f,.27f,.37f),new Color(.42f,.78f,.77f)),
        new Zone("R08",84f,2f,24f,Theme.Archive,new Color(.20f,.27f,.42f),new Color(.72f,.70f,.88f)),
        new Zone("R09",108f,2f,25f,Theme.Archive,new Color(.18f,.25f,.40f),new Color(.68f,.63f,.86f)),
        new Zone("R10",130f,-5f,23f,Theme.Bell,new Color(.10f,.25f,.38f),new Color(.42f,.78f,.86f)),
        new Zone("R11",153f,-5f,24f,Theme.Gate,new Color(.15f,.22f,.38f),new Color(.58f,.73f,.90f)),
        new Zone("R12",177f,-5f,24f,Theme.Chamber,new Color(.10f,.29f,.39f),new Color(.86f,.85f,.62f))
    };

    [MenuItem("EchoBound/Production/Rebuild Cohesive V4")]
    public static void Rebuild()
    {
        Directory.CreateDirectory(Generated);
        Directory.CreateDirectory(GeneratedTiles);
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        ConfigureImports();

        RuntimeAnimatorController player = BuildPlayerController();
        RuntimeAnimatorController boss = BuildBossController();
        var enemies = new Dictionary<string, RuntimeAnimatorController>
        {
            ["Crawler"] = BuildEnemyController("Crawler", "slime_spike_rest", "slime_spike_walk_a", "slime_spike_walk_b", "slime_spike_flat"),
            ["Hunter"] = BuildEnemyController("Hunter", "worm_ring_rest", "worm_ring_move_a", "worm_ring_move_b", "worm_ring_rest"),
            ["Flyer"] = BuildEnemyController("Flyer", "fly_rest", "fly_a", "fly_b", "fly_rest"),
            ["Spitter"] = BuildEnemyController("Spitter", "barnacle_attack_rest", "barnacle_attack_a", "barnacle_attack_b", "barnacle_attack_rest")
        };
        RuntimeAnimatorController candle = BuildNpcController("CandleKeeper", 0);
        RuntimeAnimatorController scribe = BuildNpcController("NameScribe", 1);
        RuntimeAnimatorController child = BuildNpcController("ShadowlessChild", 2);

        UpdatePrefab("Assets/_Project/Prefabs/Player/Player.prefab", player, ArenStrip, 0, Color.white);
        UpdatePrefab("Assets/_Project/Prefabs/Boss/BellKeeperBoss.prefab", boss, BellKeeperStrip, 0, Color.white);
        UpdatePrefab("Assets/_Project/Prefabs/Enemies/SilentHuskCrawler.prefab", enemies["Crawler"], Enemy("slime_spike_rest"), new Color(.52f,.78f,.72f));
        UpdatePrefab("Assets/_Project/Prefabs/Enemies/SilentHuskHunter.prefab", enemies["Hunter"], Enemy("worm_ring_rest"), new Color(.64f,.72f,.84f));
        UpdatePrefab("Assets/_Project/Prefabs/Enemies/SilentHuskFlyer.prefab", enemies["Flyer"], Enemy("fly_rest"), new Color(.66f,.86f,.90f));
        UpdatePrefab("Assets/_Project/Prefabs/Enemies/SilentHuskSpitter.prefab", enemies["Spitter"], Enemy("barnacle_attack_rest"), new Color(.72f,.62f,.86f));

        BuildScene(player,boss,enemies,candle,scribe,child);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        Debug.Log("ECHOBOUND_COHESIVE_V4_COMPLETE");
    }

    private static void ConfigureImports()
    {
        foreach(string path in Directory.GetFiles(ToAbsolute(Backgrounds),"*.png",SearchOption.TopDirectoryOnly).Select(ToAssetPath)) ConfigureSprite(path,128f,FilterMode.Bilinear);
        ConfigureSprite(GeneratedArt+"/BG_VeyraRootSanctuary_v4.png",100f,FilterMode.Bilinear);
        ConfigureSprite(GeneratedArt+"/BG_VeyraEchoArchive_v4.png",100f,FilterMode.Bilinear);
        ConfigureSprite(GeneratedArt+"/SPR_HeartBell_v4.png",190f,FilterMode.Bilinear);
        ConfigureSprite(GeneratedArt+"/SPR_EchoShrine_v4.png",500f,FilterMode.Bilinear);
        ConfigureStrip(ArenStrip,181f,"Aren",new[]{new Rect(0,0,270,724),new Rect(275,0,400,724),new Rect(680,0,320,724),new Rect(1005,0,370,724),new Rect(1380,0,410,724),new Rect(1810,0,362,724)});
        ConfigureStrip(BellKeeperStrip,165f,"BellKeeper",new[]{new Rect(0,0,305,724),new Rect(310,0,330,724),new Rect(645,0,345,724),new Rect(995,0,430,724),new Rect(1430,0,370,724),new Rect(1805,0,367,724)});
        ConfigureStrip(NpcStrip,175f,"NarrativeNPC",new[]{new Rect(190,0,570,724),new Rect(800,0,650,724),new Rect(1510,0,510,724)});
        string[] enemyPrefixes={"slime_spike_","worm_ring_","fly_","barnacle_"};
        foreach(string path in Directory.GetFiles(ToAbsolute(Enemies),"*.png",SearchOption.TopDirectoryOnly).Select(ToAssetPath).Where(p=>enemyPrefixes.Any(x=>Path.GetFileName(p).StartsWith(x,StringComparison.Ordinal)))) ConfigureSprite(path,96f,FilterMode.Bilinear);
        string[] tileNames={"terrain_stone_block.png","terrain_stone_block_center.png","terrain_stone_block_top.png","terrain_stone_block_top_left.png","terrain_stone_block_top_right.png","terrain_stone_block_left.png","terrain_stone_block_right.png","terrain_stone_block_bottom.png","terrain_stone_block_bottom_left.png","terrain_stone_block_bottom_right.png","window.png","chain.png","weight.png","torch_on_a.png","torch_on_b.png","door_closed.png","door_closed_top.png","coin_gold.png","grass_purple.png","rock.png","hill.png","hill_top.png"};
        foreach(string name in tileNames) ConfigureSprite(TilePath(name),128f,FilterMode.Bilinear);
    }

    private static void ConfigureSprite(string path,float ppu,FilterMode filter)
    {
        TextureImporter importer=AssetImporter.GetAtPath(path) as TextureImporter;if(importer==null)return;
        importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;importer.spritePixelsPerUnit=ppu;
        importer.spritePivot=new Vector2(.5f,.5f);importer.filterMode=filter;importer.mipmapEnabled=false;importer.alphaIsTransparency=true;
        importer.textureCompression=TextureImporterCompression.Uncompressed;importer.maxTextureSize=2048;importer.SaveAndReimport();
    }

    private static void ConfigureStrip(string path,float ppu,string prefix,Rect[] rects)
    {
        TextureImporter importer=AssetImporter.GetAtPath(path) as TextureImporter;if(importer==null)return;
        importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Multiple;importer.spritePixelsPerUnit=ppu;
        importer.filterMode=FilterMode.Bilinear;importer.mipmapEnabled=false;importer.alphaIsTransparency=true;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.maxTextureSize=4096;
        Texture2D texture=AssetDatabase.LoadAssetAtPath<Texture2D>(path);if(texture==null){importer.SaveAndReimport();texture=AssetDatabase.LoadAssetAtPath<Texture2D>(path);}
        SpriteMetaData[] sprites=new SpriteMetaData[rects.Length];
        for(int i=0;i<rects.Length;i++)sprites[i]=new SpriteMetaData{name=prefix+"_"+i,rect=rects[i],alignment=(int)SpriteAlignment.Custom,pivot=new Vector2(.5f,.06f)};
#pragma warning disable CS0618
        importer.spritesheet=sprites;
#pragma warning restore CS0618
        importer.SaveAndReimport();
    }

    private static RuntimeAnimatorController BuildPlayerController()
    {
        AnimationClip idle=Clip("Aren_Idle",6f,true,StripSprite(ArenStrip,0));
        AnimationClip run=Clip("Aren_Run",9f,true,StripSprite(ArenStrip,1),StripSprite(ArenStrip,2));
        AnimationClip jump=Clip("Aren_Jump",8f,false,StripSprite(ArenStrip,3));
        AnimationClip attack=Clip("Aren_Attack",10f,false,StripSprite(ArenStrip,0),StripSprite(ArenStrip,4),StripSprite(ArenStrip,0));
        AnimationClip hurt=Clip("Aren_Hurt",8f,false,StripSprite(ArenStrip,5),StripSprite(ArenStrip,0));
        AnimatorController c=Controller("CTRL_Aren_Cohesive");
        c.AddParameter("Speed",AnimatorControllerParameterType.Float);c.AddParameter("Airborne",AnimatorControllerParameterType.Bool);c.AddParameter("Attack",AnimatorControllerParameterType.Trigger);c.AddParameter("Hurt",AnimatorControllerParameterType.Trigger);
        AnimatorStateMachine sm=c.layers[0].stateMachine;AnimatorState a=State(sm,"Idle",idle),r=State(sm,"Run",run),j=State(sm,"Jump",jump),at=State(sm,"Attack",attack),h=State(sm,"Hurt",hurt);sm.defaultState=a;
        Cond(a.AddTransition(r),"Speed",AnimatorConditionMode.Greater,.1f);Cond(r.AddTransition(a),"Speed",AnimatorConditionMode.Less,.1f);Cond(sm.AddAnyStateTransition(j),"Airborne",AnimatorConditionMode.If,0);Cond(j.AddTransition(a),"Airborne",AnimatorConditionMode.IfNot,0);Trigger(sm.AddAnyStateTransition(at),"Attack");Exit(at.AddTransition(a),.9f);Trigger(sm.AddAnyStateTransition(h),"Hurt");Exit(h.AddTransition(a),.85f);return c;
    }

    private static RuntimeAnimatorController BuildBossController()
    {
        AnimationClip idle=Clip("BellKeeper_Guard",6f,true,StripSprite(BellKeeperStrip,0));
        AnimationClip run=Clip("BellKeeper_Advance",8f,true,StripSprite(BellKeeperStrip,1),StripSprite(BellKeeperStrip,2));
        AnimationClip slash=Clip("BellKeeper_Slash",10f,false,StripSprite(BellKeeperStrip,0),StripSprite(BellKeeperStrip,3),StripSprite(BellKeeperStrip,0));
        AnimationClip hurt=Clip("BellKeeper_Hurt",8f,false,StripSprite(BellKeeperStrip,4),StripSprite(BellKeeperStrip,0));
        AnimationClip fallen=Clip("BellKeeper_Incapacitated",6f,false,StripSprite(BellKeeperStrip,4),StripSprite(BellKeeperStrip,5));
        AnimatorController c=Controller("CTRL_BellKeeper_Cohesive");c.AddParameter("Speed",AnimatorControllerParameterType.Float);c.AddParameter("Airborne",AnimatorControllerParameterType.Bool);c.AddParameter("Striking",AnimatorControllerParameterType.Bool);c.AddParameter("Fallen",AnimatorControllerParameterType.Bool);c.AddParameter("Hurt",AnimatorControllerParameterType.Trigger);c.AddParameter("PhaseTransition",AnimatorControllerParameterType.Bool);c.AddParameter("GuardReturn",AnimatorControllerParameterType.Bool);
        AnimatorStateMachine sm=c.layers[0].stateMachine;AnimatorState a=State(sm,"Guard",idle),r=State(sm,"Advance",run),s=State(sm,"Slash",slash),h=State(sm,"Hurt",hurt),st=State(sm,"ResonanceStagger",hurt),rg=State(sm,"ReturnGuard",idle),f=State(sm,"Incapacitated",fallen);sm.defaultState=a;
        Cond(a.AddTransition(r),"Speed",AnimatorConditionMode.Greater,.1f);Cond(r.AddTransition(a),"Speed",AnimatorConditionMode.Less,.1f);Cond(sm.AddAnyStateTransition(s),"Striking",AnimatorConditionMode.If,0);Cond(s.AddTransition(a),"Striking",AnimatorConditionMode.IfNot,0);Trigger(sm.AddAnyStateTransition(h),"Hurt");Exit(h.AddTransition(a),.85f);Cond(sm.AddAnyStateTransition(st),"PhaseTransition",AnimatorConditionMode.If,0);Cond(st.AddTransition(rg),"PhaseTransition",AnimatorConditionMode.IfNot,0);Cond(sm.AddAnyStateTransition(rg),"GuardReturn",AnimatorConditionMode.If,0);Cond(rg.AddTransition(a),"GuardReturn",AnimatorConditionMode.IfNot,0);Cond(sm.AddAnyStateTransition(f),"Fallen",AnimatorConditionMode.If,0);return c;
    }

    private static RuntimeAnimatorController BuildEnemyController(string name,string rest,string moveA,string moveB,string fallen)
    {
        AnimationClip idle=Clip(name+"_Idle",7f,true,Enemy(rest));AnimationClip move=Clip(name+"_Move",10f,true,Enemy(moveA),Enemy(moveB));AnimationClip hit=Clip(name+"_Hurt",8f,false,Enemy(moveB),Enemy(rest));AnimationClip down=Clip(name+"_Fallen",6f,false,Enemy(fallen));
        AnimatorController c=Controller("CTRL_"+name+"_Cohesive");c.AddParameter("Speed",AnimatorControllerParameterType.Float);c.AddParameter("Fallen",AnimatorControllerParameterType.Bool);c.AddParameter("Hurt",AnimatorControllerParameterType.Trigger);
        AnimatorStateMachine sm=c.layers[0].stateMachine;AnimatorState a=State(sm,"Idle",idle),r=State(sm,"Move",move),h=State(sm,"Hurt",hit),f=State(sm,"Fallen",down);sm.defaultState=a;Cond(a.AddTransition(r),"Speed",AnimatorConditionMode.Greater,.08f);Cond(r.AddTransition(a),"Speed",AnimatorConditionMode.Less,.08f);Trigger(sm.AddAnyStateTransition(h),"Hurt");Exit(h.AddTransition(a),.85f);Cond(sm.AddAnyStateTransition(f),"Fallen",AnimatorConditionMode.If,0);return c;
    }

    private static RuntimeAnimatorController BuildNpcController(string name,int index)
    {
        AnimationClip idle=Clip(name+"_Idle",2f,true,StripSprite(NpcStrip,index));AnimatorController c=Controller("CTRL_"+name+"_Cohesive");AnimatorState state=State(c.layers[0].stateMachine,"Idle",idle);c.layers[0].stateMachine.defaultState=state;return c;
    }

    private static AnimationClip Clip(string name,float fps,bool loop,params string[] paths)
    {
        string path=Generated+"/AN_"+name+".anim";Delete(path);AnimationClip clip=new AnimationClip{frameRate=fps};AssetDatabase.CreateAsset(clip,path);
        ObjectReferenceKeyframe[] keys=paths.Select((p,i)=>new ObjectReferenceKeyframe{time=i/fps,value=AssetDatabase.LoadAssetAtPath<Sprite>(p)}).ToArray();AnimationUtility.SetObjectReferenceCurve(clip,EditorCurveBinding.PPtrCurve(string.Empty,typeof(SpriteRenderer),"m_Sprite"),keys);
        SerializedObject so=new SerializedObject(clip);so.FindProperty("m_AnimationClipSettings.m_LoopTime").boolValue=loop;so.ApplyModifiedPropertiesWithoutUndo();return clip;
    }

    private static AnimationClip Clip(string name,float fps,bool loop,params Sprite[] sprites)
    {
        string path=Generated+"/AN_"+name+".anim";Delete(path);AnimationClip clip=new AnimationClip{frameRate=fps};AssetDatabase.CreateAsset(clip,path);
        ObjectReferenceKeyframe[] keys=sprites.Select((sprite,i)=>new ObjectReferenceKeyframe{time=i/fps,value=sprite}).ToArray();AnimationUtility.SetObjectReferenceCurve(clip,EditorCurveBinding.PPtrCurve(string.Empty,typeof(SpriteRenderer),"m_Sprite"),keys);
        SerializedObject so=new SerializedObject(clip);so.FindProperty("m_AnimationClipSettings.m_LoopTime").boolValue=loop;so.ApplyModifiedPropertiesWithoutUndo();return clip;
    }

    private static AnimatorController Controller(string name){string path=Generated+"/"+name+".controller";Delete(path);return AnimatorController.CreateAnimatorControllerAtPath(path);}
    private static AnimatorState State(AnimatorStateMachine sm,string name,Motion motion){AnimatorState s=sm.AddState(name);s.motion=motion;return s;}

    private static void UpdatePrefab(string path,RuntimeAnimatorController controller,string spritePath,Color tint)
    {
        GameObject root=PrefabUtility.LoadPrefabContents(path);try{SpriteRenderer sr=root.GetComponent<SpriteRenderer>()??root.GetComponentInChildren<SpriteRenderer>(true);Animator animator=root.GetComponent<Animator>()??root.AddComponent<Animator>();root.transform.localScale=Vector3.one;if(sr!=null){sr.sprite=AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);sr.color=tint;sr.sortingLayerName="Gameplay";sr.sortingOrder=14;sr.flipX=false;}animator.runtimeAnimatorController=controller;if(root.GetComponent<EchoBoundMotionAnimator>()==null)root.AddComponent<EchoBoundMotionAnimator>();if(root.GetComponent<PlayerController>()!=null)AssignJumpAudio(root);PrefabUtility.SaveAsPrefabAsset(root,path);}finally{PrefabUtility.UnloadPrefabContents(root);}
    }

    private static void UpdatePrefab(string path,RuntimeAnimatorController controller,string stripPath,int spriteIndex,Color tint)
    {
        GameObject root=PrefabUtility.LoadPrefabContents(path);try{SpriteRenderer sr=root.GetComponent<SpriteRenderer>()??root.GetComponentInChildren<SpriteRenderer>(true);Animator animator=root.GetComponent<Animator>()??root.AddComponent<Animator>();root.transform.localScale=Vector3.one;if(sr!=null){sr.sprite=StripSprite(stripPath,spriteIndex);sr.color=tint;sr.sortingLayerName="Gameplay";sr.sortingOrder=14;sr.flipX=false;}animator.runtimeAnimatorController=controller;if(root.GetComponent<EchoBoundMotionAnimator>()==null)root.AddComponent<EchoBoundMotionAnimator>();if(root.GetComponent<PlayerController>()!=null)AssignJumpAudio(root);PrefabUtility.SaveAsPrefabAsset(root,path);}finally{PrefabUtility.UnloadPrefabContents(root);}
    }

    private static void AssignJumpAudio(GameObject root)
    {
        EchoBoundGameplayAudio audio=root.GetComponent<EchoBoundGameplayAudio>();if(audio==null)return;SerializedObject so=new SerializedObject(audio);so.FindProperty("jump").objectReferenceValue=AssetDatabase.LoadAssetAtPath<AudioClip>(Pack+"/Sounds/sfx_magic.ogg");so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void BuildScene(RuntimeAnimatorController player,RuntimeAnimatorController boss,Dictionary<string,RuntimeAnimatorController> enemies,RuntimeAnimatorController candle,RuntimeAnimatorController scribe,RuntimeAnimatorController child)
    {
        Scene scene=EditorSceneManager.OpenScene(WorldScene,OpenSceneMode.Single);GameObject layout=Find(scene,"WorldLayout");if(layout==null)throw new InvalidOperationException("WorldLayout not found");
        foreach(string name in new[]{"VIS_VeyraBackdrop","VIS_VeyraRebuild","WorldArtRoot","LuminousWorldArt","EchoBoundWorldArtV4"}){GameObject old=Find(scene,name);if(old!=null){if(name=="EchoBoundWorldArtV4")UnityEngine.Object.DestroyImmediate(old);else old.SetActive(false);}}
        GameObject art=Child(layout.transform,"EchoBoundWorldArtV4");GameObject far=Child(art.transform,"FarEchoRoots");GameObject mid=Child(art.transform,"MidSacredRuins");GameObject fore=Child(art.transform,"ForegroundFrames");Material unlit=AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/MAT_VeyraBackdropUnlit.mat");
        Sprite fill=Sprite(Backgrounds+"/background_solid_sky.png");Sprite trees=Sprite(Backgrounds+"/background_fade_trees.png");Sprite treeColor=Sprite(Backgrounds+"/background_color_trees.png");Sprite mushrooms=Sprite(Backgrounds+"/background_fade_mushrooms.png");Sprite mushroomColor=Sprite(Backgrounds+"/background_color_mushrooms.png");Sprite hills=Sprite(Backgrounds+"/background_fade_hills.png");Sprite hillColor=Sprite(Backgrounds+"/background_color_hills.png");Sprite rootBackdrop=Sprite(GeneratedArt+"/BG_VeyraRootSanctuary_v4.png");Sprite archiveBackdrop=Sprite(GeneratedArt+"/BG_VeyraEchoArchive_v4.png");
        foreach(Zone z in Zones)
        {
            GameObject baseLayer=Render(far.transform,z.id+"_EchoField",fill,new Vector3(z.x,z.y+.3f,0),Color.Lerp(z.baseColor,Color.white,.22f),"Far",-160,unlit);baseLayer.transform.localScale=new Vector3(z.width/4f,3.35f,1);
            Sprite painting=(int)z.theme>=(int)Theme.Archive?archiveBackdrop:rootBackdrop;float targetHeight=(int)z.theme>=(int)Theme.Archive?10.5f:12.4f;Color paintingTint=Color.Lerp(z.baseColor,Color.white,.78f);GameObject painted=Render(far.transform,z.id+"_PaintedSanctuary",painting,new Vector3(z.x,z.y+.2f,0),paintingTint,"Far",-148,unlit);painted.transform.localScale=new Vector3((z.width+1.2f)/painting.bounds.size.x,targetHeight/painting.bounds.size.y,1);if(((int)z.theme+(int)z.x)%2==0)painted.transform.localScale=new Vector3(-painted.transform.localScale.x,painted.transform.localScale.y,1);
            Sprite fade=z.theme==Theme.Chapel||z.theme==Theme.Shrine?mushrooms:(int)z.theme>=(int)Theme.Archive?hills:trees;Sprite color=z.theme==Theme.Chapel||z.theme==Theme.Shrine?mushroomColor:(int)z.theme>=(int)Theme.Archive?hillColor:treeColor;
            Color depthTint=Color.Lerp(z.baseColor,Color.white,.34f);depthTint.a=.16f;GameObject depth=Render(far.transform,z.id+"_DistantRoots",fade,new Vector3(z.x,z.y+.1f,0),depthTint,"Far",-125,unlit);depth.transform.localScale=new Vector3(z.width/4f,2.75f,1);
            Color silhouetteTint=Color.Lerp(z.baseColor,Color.black,.18f);silhouetteTint.a=.13f;GameObject silhouette=Render(mid.transform,z.id+"_RootSilhouette",color,new Vector3(z.x,z.y-.2f,0),silhouetteTint,"Far",-92,unlit);silhouette.transform.localScale=new Vector3(z.width/4f,2.45f,1);
            BuildLandmarks(mid.transform,fore.transform,z,unlit);AddLight(art.transform,z.id+"_Resonance",new Vector3(z.x,z.y-.5f,0),z.accent,z.theme==Theme.Chamber?1.25f:z.theme==Theme.Shrine?1.05f:.72f,z.theme==Theme.Chamber?9f:6f);
        }
        BuildVisualGround(scene);BuildHeartBell(art.transform,unlit);RestyleGameplayMarkers(scene);ConfigureLighting(scene);ConfigureParallax(art,far.transform,mid.transform,fore.transform,scene);AssignActors(scene,player,boss,enemies,candle,scribe,child);EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
    }

    private static void BuildLandmarks(Transform mid,Transform fore,Zone z,Material material)
    {
        Sprite door=Sprite(TilePath("door_closed.png"));Sprite torch=Sprite(TilePath("torch_on_a.png"));Sprite chain=Sprite(TilePath("chain.png"));Sprite rock=Sprite(TilePath("rock.png"));
        float floor=z.y-2.65f;for(int i=-1;i<=1;i+=2){GameObject r=Render(mid,z.id+"_RootStone_"+i,rock,new Vector3(z.x+i*z.width*.34f,floor+.25f,0),Color.Lerp(z.baseColor,Color.white,.32f),"Far",-48,material);r.transform.localScale=Vector3.one*(z.theme==Theme.Gap?2.1f:1.45f);}
        if(z.theme==Theme.Root||z.theme==Theme.Gap||z.theme==Theme.Chapel||z.theme==Theme.Shrine){for(int i=-1;i<=1;i+=2){GameObject t=Render(mid,z.id+"_MemoryTorch_"+i,torch,new Vector3(z.x+i*z.width*.28f,floor+1.15f,0),z.accent,"Mid",-12,material);t.transform.localScale=Vector3.one*.82f;}}
        if(z.theme==Theme.Archive){Color threshold=Color.Lerp(z.baseColor,Color.white,.3f);threshold.a=.62f;GameObject d=Render(mid,z.id+"_Threshold",door,new Vector3(z.x-z.width*.36f,floor+.75f,0),threshold,"Far",-35,material);d.transform.localScale=Vector3.one*1.15f;}
        if(z.theme==Theme.Shaft||(int)z.theme>=(int)Theme.Bell){for(int i=-1;i<=1;i+=2)for(int k=0;k<5;k++){GameObject c=Render(fore,z.id+"_HangingRoot_"+i+"_"+k,chain,new Vector3(z.x+i*z.width*.36f,z.y+4.2f-k*.9f,0),Color.Lerp(z.baseColor,Color.white,.15f),"Foreground",-5,material);c.transform.localScale=Vector3.one*.9f;}}
    }

    private static void BuildVisualGround(Scene scene)
    {
        Tilemap source=Find(scene,"GroundTilemap")?.GetComponent<Tilemap>();Tilemap target=Find(scene,"TILE_VeyraStone")?.GetComponent<Tilemap>();if(source==null||target==null)return;TilemapRenderer sourceRenderer=source.GetComponent<TilemapRenderer>();if(sourceRenderer!=null)sourceRenderer.enabled=false;target.ClearAllTiles();
        var tiles=new Dictionary<string,Tile>();foreach(string n in new[]{"center","top","top_left","top_right","left","right","bottom","bottom_left","bottom_right"})tiles[n]=TileAsset(GeneratedTiles+"/TIL_EchoStone_"+n+".asset",Sprite(TilePath("terrain_stone_block_"+n+".png")));
        Tile fallback=TileAsset(GeneratedTiles+"/TIL_EchoStone_block.asset",Sprite(TilePath("terrain_stone_block.png")));
        foreach(Vector3Int p in source.cellBounds.allPositionsWithin)if(source.HasTile(p))
        {
            bool up=source.HasTile(p+Vector3Int.up),down=source.HasTile(p+Vector3Int.down),left=source.HasTile(p+Vector3Int.left),right=source.HasTile(p+Vector3Int.right);Tile tile=fallback;
            if(!up&&!left)tile=tiles["top_left"];else if(!up&&!right)tile=tiles["top_right"];else if(!up)tile=tiles["top"];else if(!down&&!left)tile=tiles["bottom_left"];else if(!down&&!right)tile=tiles["bottom_right"];else if(!left)tile=tiles["left"];else if(!right)tile=tiles["right"];else if(!down)tile=tiles["bottom"];else tile=tiles["center"];target.SetTile(p,tile);
        }
        target.color=new Color(.70f,.84f,.88f,1f);TilemapRenderer tr=target.GetComponent<TilemapRenderer>();if(tr!=null){tr.enabled=true;tr.sortingLayerName="Gameplay";tr.sortingOrder=-8;}
    }

    private static Tile TileAsset(string path,Sprite sprite){Tile t=AssetDatabase.LoadAssetAtPath<Tile>(path);if(t==null){t=ScriptableObject.CreateInstance<Tile>();AssetDatabase.CreateAsset(t,path);}t.sprite=sprite;t.colliderType=Tile.ColliderType.None;EditorUtility.SetDirty(t);return t;}

    private static void BuildHeartBell(Transform parent,Material material)
    {
        GameObject old=GameObject.Find("VIS_BellOfRemembrance_R12");if(old!=null)old.SetActive(false);GameObject root=Child(parent,"R12_HeartBellV4");Sprite chain=Sprite(TilePath("chain.png"));Sprite bellSprite=Sprite(GeneratedArt+"/SPR_HeartBell_v4.png");Sprite halo=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/Environment/VFX/SPR_BellResonancePulse.png");
        for(int k=0;k<7;k++){GameObject c=Render(root.transform,"HeartChain_"+k,chain,new Vector3(176f,1.0f-k*.85f,0),new Color(.56f,.68f,.76f),"Mid",0,material);c.transform.localScale=Vector3.one*1.12f;}
        GameObject bell=Render(root.transform,"BellOfRemembrance_Cohesive",bellSprite,new Vector3(176f,-5.30f,0),Color.white,"Mid",4,material);bell.transform.localScale=Vector3.one*.88f;
        for(int i=0;i<3;i++){GameObject h=Render(root.transform,"BellHalo_"+i,halo,new Vector3(176f,-5.45f,0),new Color(.45f,.94f,.87f,.22f-i*.04f),"Far",-18-i,material);h.transform.localScale=Vector3.one*(2.7f+i*1.25f);}AddLight(root.transform,"HeartBellLight",new Vector3(176f,-5.45f,0),new Color(.64f,1f,.88f),1.45f,7.5f);
    }

    private static void RestyleGameplayMarkers(Scene scene)
    {
        GameObject shrine=Find(scene,"EchoDashShrine");if(shrine!=null){SpriteRenderer sr=shrine.GetComponent<SpriteRenderer>();if(sr!=null){sr.sprite=Sprite(GeneratedArt+"/SPR_EchoShrine_v4.png");sr.color=new Color(.72f,1f,.92f,1f);sr.sortingLayerName="Gameplay";sr.sortingOrder=13;}}
        foreach(string checkpointName in new[]{"Checkpoint_RootShrine","Checkpoint_EchoShrine","Checkpoint_BellKeeperGate"}){GameObject checkpoint=Find(scene,checkpointName);if(checkpoint==null)continue;SpriteRenderer sr=checkpoint.GetComponent<SpriteRenderer>();if(sr!=null){sr.sprite=Sprite(TilePath("torch_on_a.png"));sr.color=checkpointName.Contains("BellKeeper")?new Color(.72f,.88f,1f):new Color(.48f,1f,.86f);sr.sortingLayerName="Gameplay";sr.sortingOrder=13;}}
        GameObject interactions=Find(scene,"BellChamberInteractions_R12");if(interactions!=null)foreach(SpriteRenderer sr in interactions.GetComponentsInChildren<SpriteRenderer>(true))sr.enabled=false;
        GameObject anchors=Find(scene,"StoryAnchors");if(anchors!=null)foreach(SpriteRenderer sr in anchors.GetComponentsInChildren<SpriteRenderer>(true))sr.enabled=false;
        GameObject telegraph=Find(scene,"BellKeeperAttackTelegraph");if(telegraph!=null){SpriteRenderer sr=telegraph.GetComponent<SpriteRenderer>();if(sr!=null){sr.sprite=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/Environment/VFX/SPR_BellResonancePulse.png");sr.color=new Color(.48f,.95f,.88f,.10f);sr.sortingLayerName="Gameplay";sr.sortingOrder=15;}}
    }

    private static void AssignActors(Scene scene,RuntimeAnimatorController player,RuntimeAnimatorController boss,Dictionary<string,RuntimeAnimatorController> enemies,RuntimeAnimatorController candle,RuntimeAnimatorController scribe,RuntimeAnimatorController child)
    {
        PlayerController p=UnityEngine.Object.FindObjectsByType<PlayerController>(FindObjectsInactive.Include,FindObjectsSortMode.None).FirstOrDefault(x=>x.gameObject.scene==scene);BossController b=UnityEngine.Object.FindObjectsByType<BossController>(FindObjectsInactive.Include,FindObjectsSortMode.None).FirstOrDefault(x=>x.gameObject.scene==scene);AssignActor(p?.gameObject,player,StripSprite(ArenStrip,0),Color.white);AssignActor(b?.gameObject,boss,StripSprite(BellKeeperStrip,0),Color.white);
        AssignActor(Find(scene,"NPC_CandleKeeper_R01"),candle,StripSprite(NpcStrip,0),Color.white);AssignActor(Find(scene,"NPC_NameScribe_R08"),scribe,StripSprite(NpcStrip,1),Color.white);AssignActor(Find(scene,"NPC_ShadowlessChild_R10"),child,StripSprite(NpcStrip,2),Color.white);
        foreach(SilentHuskCrawlerPatrol x in UnityEngine.Object.FindObjectsByType<SilentHuskCrawlerPatrol>(FindObjectsInactive.Include,FindObjectsSortMode.None).Where(x=>x.gameObject.scene==scene))AssignActor(x.gameObject,enemies["Crawler"],Enemy("slime_spike_rest"),new Color(.52f,.78f,.72f));
        foreach(SilentHuskHunterAI x in UnityEngine.Object.FindObjectsByType<SilentHuskHunterAI>(FindObjectsInactive.Include,FindObjectsSortMode.None).Where(x=>x.gameObject.scene==scene))AssignActor(x.gameObject,enemies["Hunter"],Enemy("worm_ring_rest"),new Color(.64f,.72f,.84f));
        foreach(SilentHuskFlyerAI x in UnityEngine.Object.FindObjectsByType<SilentHuskFlyerAI>(FindObjectsInactive.Include,FindObjectsSortMode.None).Where(x=>x.gameObject.scene==scene))AssignActor(x.gameObject,enemies["Flyer"],Enemy("fly_rest"),new Color(.66f,.86f,.90f));
        foreach(SilentHuskSpitterAI x in UnityEngine.Object.FindObjectsByType<SilentHuskSpitterAI>(FindObjectsInactive.Include,FindObjectsSortMode.None).Where(x=>x.gameObject.scene==scene))AssignActor(x.gameObject,enemies["Spitter"],Enemy("barnacle_attack_rest"),new Color(.72f,.62f,.86f));if(p!=null)AssignJumpAudio(p.gameObject);
    }

    private static void AssignActor(GameObject go,RuntimeAnimatorController controller,string spritePath,Color tint)
    {
        if(go==null)return;SpriteRenderer[] renderers=go.GetComponentsInChildren<SpriteRenderer>(true);SpriteRenderer sr=renderers.FirstOrDefault(x=>x.name.StartsWith("VIS_",StringComparison.Ordinal))??go.GetComponent<SpriteRenderer>()??renderers.FirstOrDefault();foreach(SpriteRenderer other in renderers)other.enabled=other==sr;if(sr==null)return;Animator selected=sr.GetComponent<Animator>()??sr.gameObject.AddComponent<Animator>();foreach(Animator other in go.GetComponentsInChildren<Animator>(true))if(other!=selected)UnityEngine.Object.DestroyImmediate(other);selected.enabled=true;selected.runtimeAnimatorController=controller;sr.sprite=Sprite(spritePath);sr.color=tint;sr.sortingLayerName="Gameplay";sr.sortingOrder=16;sr.flipX=false;sr.transform.localScale=Vector3.one;go.transform.localScale=Vector3.one;
    }

    private static void AssignActor(GameObject go,RuntimeAnimatorController controller,Sprite sprite,Color tint)
    {
        if(go==null)return;SpriteRenderer[] renderers=go.GetComponentsInChildren<SpriteRenderer>(true);SpriteRenderer sr=renderers.FirstOrDefault(x=>x.name.StartsWith("VIS_",StringComparison.Ordinal))??go.GetComponent<SpriteRenderer>()??renderers.FirstOrDefault();foreach(SpriteRenderer other in renderers)other.enabled=other==sr;if(sr==null)return;Animator selected=sr.GetComponent<Animator>()??sr.gameObject.AddComponent<Animator>();foreach(Animator other in go.GetComponentsInChildren<Animator>(true))if(other!=selected)UnityEngine.Object.DestroyImmediate(other);selected.enabled=true;selected.runtimeAnimatorController=controller;sr.sprite=sprite;sr.color=tint;sr.sortingLayerName="Gameplay";sr.sortingOrder=16;sr.flipX=false;sr.transform.localScale=Vector3.one;go.transform.localScale=Vector3.one;
    }

    private static void ConfigureLighting(Scene scene)
    {
        foreach(Light2D light in scene.GetRootGameObjects().SelectMany(x=>x.GetComponentsInChildren<Light2D>(true)))if(light.lightType==Light2D.LightType.Global){light.intensity=.92f;light.color=new Color(.80f,.88f,.92f);}Camera camera=scene.GetRootGameObjects().SelectMany(x=>x.GetComponentsInChildren<Camera>(true)).FirstOrDefault();if(camera!=null){camera.backgroundColor=new Color(.035f,.075f,.11f);camera.allowHDR=true;}
    }

    private static void ConfigureParallax(GameObject art,Transform far,Transform mid,Transform fore,Scene scene)
    {
        VeyraWorldArt controller=art.AddComponent<VeyraWorldArt>();SerializedObject so=new SerializedObject(controller);so.FindProperty("viewCamera").objectReferenceValue=scene.GetRootGameObjects().SelectMany(x=>x.GetComponentsInChildren<Camera>(true)).FirstOrDefault();SerializedProperty layers=so.FindProperty("layers");layers.arraySize=3;Layer(layers.GetArrayElementAtIndex(0),far,.022f,.008f,1.0f);Layer(layers.GetArrayElementAtIndex(1),mid,.012f,.004f,.55f);Layer(layers.GetArrayElementAtIndex(2),fore,.004f,.002f,.20f);so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void Layer(SerializedProperty p,Transform root,float x,float y,float max){p.FindPropertyRelative("root").objectReferenceValue=root;p.FindPropertyRelative("horizontalDrift").floatValue=x;p.FindPropertyRelative("verticalDrift").floatValue=y;p.FindPropertyRelative("maximumOffset").floatValue=max;}
    private static void AddLight(Transform parent,string name,Vector3 pos,Color color,float intensity,float radius){GameObject go=Child(parent,name);go.transform.position=pos;Light2D light=go.AddComponent<Light2D>();light.lightType=Light2D.LightType.Point;light.color=color;light.intensity=intensity;light.pointLightInnerRadius=radius*.2f;light.pointLightOuterRadius=radius;}
    private static GameObject Render(Transform parent,string name,Sprite sprite,Vector3 pos,Color color,string layer,int order,Material material){GameObject go=Child(parent,name);go.transform.position=pos;SpriteRenderer sr=go.AddComponent<SpriteRenderer>();sr.sprite=sprite;sr.color=color;sr.sortingLayerName=layer;sr.sortingOrder=order;if(material!=null)sr.sharedMaterial=material;return go;}
    private static GameObject Child(Transform parent,string name){GameObject go=new GameObject(name);go.transform.SetParent(parent,false);return go;}
    private static GameObject Find(Scene scene,string name)=>scene.GetRootGameObjects().SelectMany(x=>x.GetComponentsInChildren<Transform>(true)).FirstOrDefault(x=>x.name==name)?.gameObject;
    private static Sprite Sprite(string path)=>AssetDatabase.LoadAssetAtPath<Sprite>(path);
    private static Sprite StripSprite(string path,int index)=>AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().OrderBy(x=>x.name,StringComparer.Ordinal).ElementAt(index);
    private static string Character(string name)=>Characters+"/"+name+".png";
    private static string Enemy(string name)=>Enemies+"/"+name+".png";
    private static string TilePath(string name)=>Tiles+"/"+name;
    private static string ToAbsolute(string assetPath)=>Path.GetFullPath(Path.Combine(Application.dataPath,"..",assetPath));
    private static string ToAssetPath(string absolute)=>absolute.Replace('\\','/').Substring(Path.GetFullPath(Path.Combine(Application.dataPath,"..")).Replace('\\','/').Length+1);
    private static void Delete(string path){if(AssetDatabase.LoadMainAssetAtPath(path)!=null)AssetDatabase.DeleteAsset(path);}
    private static void Cond(AnimatorStateTransition t,string p,AnimatorConditionMode m,float v){t.hasExitTime=false;t.duration=.05f;t.AddCondition(m,v,p);}
    private static void Trigger(AnimatorStateTransition t,string p)=>Cond(t,p,AnimatorConditionMode.If,0);
    private static void Exit(AnimatorStateTransition t,float time){t.hasExitTime=true;t.exitTime=time;t.duration=.05f;}

    private enum Theme{Root,Gap,Chapel,Shrine,Shaft,Archive,Bell,Gate,Chamber}
    private readonly struct Zone
    {
        public readonly string id;public readonly float x,y,width;public readonly Theme theme;public readonly Color baseColor,accent;
        public Zone(string id,float x,float y,float width,Theme theme,Color baseColor,Color accent){this.id=id;this.x=x;this.y=y;this.width=width;this.theme=theme;this.baseColor=baseColor;this.accent=accent;}
    }
}

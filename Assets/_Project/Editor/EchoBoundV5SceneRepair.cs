#if UNITY_EDITOR
// ECHOBOUND V5 — source-aware repair of the pushed Cohesive V4 scene.
// Run once: EchoBound > Production > Repair V4 Scene From Actual Terrain (V5)
// No runtime component, new concept art, collider tile, gameplay state or dialogue is created.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using UnityEngine.Rendering.Universal;

public static class EchoBoundV5SceneRepair
{
    private const string ScenePath = "Assets/_Project/Scenes/World.unity";
    private const string Source = "Assets/_Project/Art/Generated/CohesiveV4";
    private const string Output = "Assets/_Project/Art/Adapted/V5_Reviewed";
    private const string OriginalAnimations = "Assets/_Project/Animations/CohesiveV4";
    private const string Vfx = "Assets/_Project/Art/Environment/VFX/SPR_BellResonancePulse.png";
    private const string BellAsset = Source + "/SPR_HeartBell_v4.png";
    private static readonly Dictionary<string, Sprite> Derived = new Dictionary<string, Sprite>();
    private static readonly List<string> LogLines = new List<string>();
    private static string backupDirectory;
    private static readonly string[] Rooms = { "R01", "R02", "R03", "R04", "R05", "R06", "R07", "R08", "R09", "R10", "R11", "R12" };

    [MenuItem("EchoBound/Production/Repair V4 Scene From Actual Terrain (V5)")]
    public static void Execute()
    {
        try
        {
            Scene active = SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Exit Play Mode before repairing the scene.");
            if (active.IsValid() && active.isDirty)
                throw new InvalidOperationException("The active scene has unsaved changes. Save it with Ctrl+S before running the repair.");
            if (!File.Exists(Abs(ScenePath)))
                throw new FileNotFoundException("World scene is absent", ScenePath);

            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Tilemap collisionGround = Find(scene, "GroundTilemap")?.GetComponent<Tilemap>();
            Tilemap visualGround = Find(scene, "TILE_VeyraStone")?.GetComponent<Tilemap>();
            GameObject artRoot = Find(scene, "EchoBoundWorldArtV4");
            if (collisionGround == null || visualGround == null || artRoot == null)
                throw new InvalidOperationException("Expected V4 GroundTilemap, TILE_VeyraStone, or EchoBoundWorldArtV4 is absent. Do not run on V2.");
            RoomVolume[] volumes = scene.GetRootGameObjects()
                .SelectMany(x => x.GetComponentsInChildren<RoomVolume>(true)).ToArray();
            if (volumes.Length != 12 || Rooms.Any(id => volumes.Count(r => r.RoomId == id) != 1))
                throw new InvalidOperationException("The twelve canonical room volumes are incomplete or duplicated.");
            int before = CountTiles(collisionGround);
            if (before != 691)
                throw new InvalidOperationException("Ground tile inventory has changed: " + before + ", expected 691. No art repair was applied.");
            foreach (string path in Required())
                if (AssetDatabase.LoadMainAssetAtPath(path) == null)
                    throw new InvalidOperationException("Required V4 asset absent: " + path);
            if (AssetDatabase.LoadAssetAtPath<Sprite>(Vfx) == null)
                throw new InvalidOperationException("Cannot locate original ECHOBOUND resonance sprite: " + Vfx);

            backupDirectory = Path.Combine(Directory.GetParent(Application.dataPath).FullName,
                ".codex-work", "backups", "pre-v5-scene-repair-" + DateTime.Now.ToString("yyyyMMdd-HHmmss"));
            Directory.CreateDirectory(backupDirectory);
            Backup(ScenePath);
            foreach (string file in AnimationFiles()) if (AssetDatabase.LoadMainAssetAtPath(file) != null) Backup(file);
            LogLines.Clear();
            Note("Preflight verified: 12 rooms, 691 gameplay tiles, and V4 source images. Backup: " + backupDirectory);

            MakeFolder(Output);
            RepairCharacterPoses();
            RetargetSceneSpriteReferences(scene);
            RetargetPrefabs();
            PlaceGroundedStoryActors(scene, collisionGround);
            MakePainterlyBackdropsContinuous(artRoot.transform);
            RepairGroundAppearance(collisionGround, visualGround);
            ReplaceFalseBellAtShrine(scene);
            SupportAndPositionRealHeartBell(scene, collisionGround);
            QuietJarringMarkers(scene);
            Audit(scene, collisionGround, visualGround, before);
            EditorSceneManager.MarkSceneDirty(scene);
            AssetDatabase.SaveAssets();
            if (!EditorSceneManager.SaveScene(scene))
                throw new IOException("World scene could not be saved.");
            string report = Path.Combine(backupDirectory, "V5_REPAIR_REPORT.txt");
            File.WriteAllLines(report, LogLines.ToArray());
            AssetDatabase.Refresh();
            Debug.Log("ECHOBOUND V5: repair completed, scene saved. Report: " + report);
        }
        catch (Exception ex)
        {
            Debug.LogError("ECHOBOUND V5: repair stopped: " + ex + "\nIf art was partially changed, reopen the backup scene from .codex-work/backups and retry only after identifying the cause.");
            if (!string.IsNullOrEmpty(backupDirectory))
                File.WriteAllLines(Path.Combine(backupDirectory, "V5_REPAIR_ERROR.txt"), LogLines.Concat(new[] { ex.ToString() }));
        }
    }

    private static IEnumerable<string> Required()
    {
        yield return Source + "/SPR_Aren_Strip_v4.png";
        yield return Source + "/SPR_BellKeeper_Strip_v4.png";
        yield return Source + "/SPR_NarrativeNPCs_Strip_v4.png";
        yield return Source + "/BG_VeyraRootSanctuary_v4.png";
        yield return Source + "/BG_VeyraEchoArchive_v4.png";
        yield return BellAsset;
    }

    private static IEnumerable<string> AnimationFiles()
    {
        foreach (string n in new[] { "Aren_Idle", "Aren_Run", "Aren_Jump", "Aren_Attack", "Aren_Hurt",
                 "BellKeeper_Guard", "BellKeeper_Advance", "BellKeeper_Slash", "BellKeeper_Hurt", "BellKeeper_Incapacitated",
                 "CandleKeeper_Idle", "NameScribe_Idle", "ShadowlessChild_Idle" })
            yield return OriginalAnimations + "/AN_" + n + ".anim";
    }

    private static void RepairCharacterPoses()
    {
        GenerateTrimmedPoses("Aren", Source + "/SPR_Aren_Strip_v4.png", 2.45f, 0.55f);
        GenerateTrimmedPoses("BellKeeper", Source + "/SPR_BellKeeper_Strip_v4.png", 3.15f, 0.60f);
        GenerateTrimmedPoses("NarrativeNPC", Source + "/SPR_NarrativeNPCs_Strip_v4.png", 2.65f, 0f);
        int changed = 0;
        foreach (string path in AnimationFiles())
        {
            AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (clip == null) continue;
            foreach (EditorCurveBinding binding in AnimationUtility.GetObjectReferenceCurveBindings(clip))
            {
                if (binding.type != typeof(SpriteRenderer) || binding.propertyName != "m_Sprite") continue;
                ObjectReferenceKeyframe[] keys = AnimationUtility.GetObjectReferenceCurve(clip, binding);
                bool dirty = false;
                for (int i = 0; i < keys.Length; i++)
                {
                    Sprite old = keys[i].value as Sprite;
                    if (old == null) continue;
                    Sprite replacement;
                    string key = old.name.StartsWith("SPR_V5_", StringComparison.Ordinal)
                        ? old.name.Substring("SPR_V5_".Length) : old.name;
                    if (!Derived.TryGetValue(key, out replacement)) continue;
                    if (keys[i].value == replacement) { changed++; continue; }
                    ObjectReferenceKeyframe frame = keys[i];
                    frame.value = replacement;
                    keys[i] = frame;
                    dirty = true;
                    changed++;
                }
                if (dirty) AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);
            }
            EditorUtility.SetDirty(clip);
        }
        if (changed < 18)
            throw new InvalidOperationException("Only " + changed + " animation sprite references were retargeted; expected at least 18. Check sprite naming before saving.");
        Note("Rebuilt cropped source poses, with grounded pivots; retargeted " + changed + " animation keyframes. No artwork was generated.");
    }

    private sealed class Cropped
    {
        public Sprite original;
        public int x, y, width, height;
        public Color32[] pixels;
    }

    private static void GenerateTrimmedPoses(string prefix, string sourcePath, float targetHeight, float footOffset)
    {
        string absolute = Abs(sourcePath);
        if (!File.Exists(absolute)) throw new FileNotFoundException("PNG missing", absolute);
        Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, false, false);
        try
        {
            if (!ImageConversion.LoadImage(tex, File.ReadAllBytes(absolute), false))
                throw new InvalidOperationException("Could not decode sprite strip: " + sourcePath);
            Color32[] src = tex.GetPixels32();
            List<Cropped> crops = new List<Cropped>();
            Sprite[] sprites = AssetDatabase.LoadAllAssetsAtPath(sourcePath).OfType<Sprite>()
                .Where(x => x.name.StartsWith(prefix + "_", StringComparison.Ordinal))
                .OrderBy(x => x.name, StringComparer.Ordinal).ToArray();
            if (sprites.Length != (prefix == "NarrativeNPC" ? 3 : 6))
                throw new InvalidOperationException("Unexpected number of sprites in " + sourcePath + ": " + sprites.Length);
            foreach (Sprite sprite in sprites)
            {
                Rect r = sprite.rect;
                int l = Mathf.Max(0, Mathf.FloorToInt(r.x)), b = Mathf.Max(0, Mathf.FloorToInt(r.y));
                int right = Mathf.Min(tex.width, Mathf.CeilToInt(r.xMax));
                int top = Mathf.Min(tex.height, Mathf.CeilToInt(r.yMax));
                int minX = right, minY = top, maxX = l - 1, maxY = b - 1;
                for (int y = b; y < top; y++)
                    for (int x = l; x < right; x++)
                        if (src[y * tex.width + x].a >= 48)
                        { minX = Math.Min(minX, x); minY = Math.Min(minY, y); maxX = Math.Max(maxX, x); maxY = Math.Max(maxY, y); }
                if (maxX < minX || maxY < minY)
                    throw new InvalidOperationException("No sufficiently opaque subject pixels in " + sprite.name);
                int cropW = maxX - minX + 1, cropH = maxY - minY + 1;
                Color32[] pixelCopy = new Color32[cropW * cropH];
                for (int y = 0; y < cropH; y++) Array.Copy(src, (minY+y)*tex.width+minX, pixelCopy, y*cropW, cropW);
                crops.Add(new Cropped{original=sprite,x=minX,y=minY,width=cropW,height=cropH,pixels=pixelCopy});
            }
            float ppu = crops.Max(c => c.height) / targetHeight;
            int pad = 8;
            foreach (Cropped c in crops)
            {
                Texture2D output = new Texture2D(c.width+pad*2, c.height+pad*2, TextureFormat.RGBA32,false,false);
                try
                {
                    Color32[] outPixels = new Color32[output.width*output.height];
                    for (int y=0;y<c.height;y++) Array.Copy(c.pixels,y*c.width,outPixels,(y+pad)*output.width+pad,c.width);
                    output.SetPixels32(outPixels);output.Apply(false,false);
                    string assetPath=Output+"/SPR_V5_"+c.original.name+".png";
                    string outputAbs=Abs(assetPath);
                    Directory.CreateDirectory(Path.GetDirectoryName(outputAbs));
                    File.WriteAllBytes(outputAbs,output.EncodeToPNG());
                    AssetDatabase.ImportAsset(assetPath,ImportAssetOptions.ForceSynchronousImport);
                    TextureImporter imp=AssetImporter.GetAtPath(assetPath) as TextureImporter;
                    if(imp==null)throw new InvalidOperationException("Importer not found for "+assetPath);
                    imp.textureType=TextureImporterType.Sprite;
                    imp.spriteImportMode=SpriteImportMode.Single;
                    imp.spritePixelsPerUnit=ppu;
                    // Unity 6.3: spriteAlignment belongs to TextureImporterSettings,
                    // not TextureImporter. Apply alignment and pivot together.
                    TextureImporterSettings spriteSettings = new TextureImporterSettings();
                    imp.ReadTextureSettings(spriteSettings);
                    spriteSettings.spriteAlignment = (int)SpriteAlignment.Custom;
                    spriteSettings.spritePivot = new Vector2(
                        .5f, Mathf.Clamp01((pad + footOffset * ppu) / output.height));
                    imp.SetTextureSettings(spriteSettings);
                    imp.alphaIsTransparency=true;imp.filterMode=FilterMode.Bilinear;
                    imp.mipmapEnabled=false;imp.textureCompression=TextureImporterCompression.Uncompressed;
                    imp.SaveAndReimport();
                    Sprite result=AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
                    if(result==null)throw new InvalidOperationException("Derived sprite missing: "+assetPath);
                    Derived[c.original.name]=result;
                }
                finally{UnityEngine.Object.DestroyImmediate(output);}
            }
            Note(prefix + " trimmed " + crops.Count + " poses, common PPU " + ppu.ToString("F1") + ", foot pivot " + footOffset + " world units below actor origin.");
        }
        finally{UnityEngine.Object.DestroyImmediate(tex);}
    }

    private static void RetargetSceneSpriteReferences(Scene scene)
    {
        int changed=0;
        foreach(SpriteRenderer sr in scene.GetRootGameObjects().SelectMany(x=>x.GetComponentsInChildren<SpriteRenderer>(true)))
        {
            if(sr.sprite==null)continue;
            Sprite d;
            if(Derived.TryGetValue(sr.sprite.name,out d)){sr.sprite=d;EditorUtility.SetDirty(sr);changed++;}
        }
        Note("Scene static renderer sprite references updated: " + changed);
    }

    private static void RetargetPrefabs()
    {
        string[] paths={"Assets/_Project/Prefabs/Player/Player.prefab", "Assets/_Project/Prefabs/Boss/BellKeeperBoss.prefab"};
        foreach(string path in paths)
        {
            if(AssetDatabase.LoadAssetAtPath<GameObject>(path)==null)continue;
            Backup(path);
            GameObject root=PrefabUtility.LoadPrefabContents(path);
            try{
                foreach(SpriteRenderer sr in root.GetComponentsInChildren<SpriteRenderer>(true))
                {
                    Sprite d;
                    if(sr.sprite!=null && Derived.TryGetValue(sr.sprite.name,out d))sr.sprite=d;
                }
                PrefabUtility.SaveAsPrefabAsset(root,path);
            }
            finally{PrefabUtility.UnloadPrefabContents(root);}
        }
    }

    private static void PlaceGroundedStoryActors(Scene scene, Tilemap ground)
    {
        PlayerController player=AllScene<PlayerController>(scene).FirstOrDefault();
        BossController boss=AllScene<BossController>(scene).FirstOrDefault();
        if(player==null || boss==null)throw new InvalidOperationException("Player or Bell Keeper missing from V4 World.");
        SnapColliderFootToRealGround("Aren",player.gameObject,ground,1.8f);
        SnapColliderFootToRealGround("Bell Keeper",boss.gameObject,ground,1.8f);
        foreach(string name in new[]{"NPC_CandleKeeper_R01","NPC_NameScribe_R08"})
        {
            GameObject go=Find(scene,name);
            if(go==null){Note("NPC not found: "+name);continue;}
            SnapVisibleFootToRealGround(name,go,ground,2.2f);
        }
        // Mara is an Echo Memory, not a living character; its lack of a cast shadow is canonical.
        GameObject echo=Find(scene,"NPC_ShadowlessChild_R10");
        if(echo!=null)Note("Kept Shadowless Child echo presentation distinct: no forced living-character floor snap.");
    }

    private static void SnapColliderFootToRealGround(string label, GameObject actor, Tilemap map, float maximumShift)
    {
        Collider2D body=actor.GetComponents<Collider2D>().FirstOrDefault(c=>!c.isTrigger && c.enabled);
        if(body==null){Note(label+": no active solid body collider; not moved.");return;}
        float groundY;
        if(!TryFloor(map,body.bounds.center.x,body.bounds.min.y+1.5f,out groundY))
        {Note(label+": no top ground tile directly underneath; not moved.");return;}
        float delta=groundY+0.025f-body.bounds.min.y;
        if(Mathf.Abs(delta)>maximumShift){Note(label+": would require large move ("+delta.ToString("F2")+"), unchanged.");return;}
        actor.transform.position+=Vector3.up*delta;
        EditorUtility.SetDirty(actor.transform);
        Note(label+": aligned solid collider bottom with nearest actual ground surface; deltaY="+delta.ToString("F3"));
    }

    private static void SnapVisibleFootToRealGround(string label, GameObject actor, Tilemap map,float maximumShift)
    {
        SpriteRenderer sr=actor.GetComponentsInChildren<SpriteRenderer>(true)
            .FirstOrDefault(x=>x.enabled && x.gameObject.activeInHierarchy && x.sprite!=null);
        if(sr==null){Note(label+": no enabled sprite, not moved.");return;}
        float y;
        if(!TryFloor(map,sr.bounds.center.x,sr.bounds.min.y+1.2f,out y))
        {Note(label+": no nearest ground; not moved.");return;}
        // Derived NPC frames have foot pivot at their opaque lower border (+8 px padding).
        float visibleBottom=sr.bounds.min.y+8f/Mathf.Max(1,sr.sprite.pixelsPerUnit)*Mathf.Abs(sr.transform.lossyScale.y);
        float shift=y+0.025f-visibleBottom;
        if(Mathf.Abs(shift)>maximumShift){Note(label+": suspected unsupported location, shift="+shift.ToString("F2")+", unchanged.");return;}
        actor.transform.position+=Vector3.up*shift;
        EditorUtility.SetDirty(actor.transform);
        Note(label+": artist-visible feet snapped to real floor; deltaY="+shift.ToString("F3"));
    }

    private static bool TryFloor(Tilemap map, float x,float bodyY,out float surfaceY)
    {
        bool found=false;surfaceY=0f;float score=float.MaxValue;
        foreach(Vector3Int cell in map.cellBounds.allPositionsWithin)
        {
            if(!map.HasTile(cell)||map.HasTile(cell+Vector3Int.up))continue;
            Vector3 c=map.GetCellCenterWorld(cell);
            float dx=Mathf.Abs(c.x-x);
            if(dx>0.85f)continue;
            float fy=map.CellToWorld(cell+Vector3Int.up).y;
            if(fy>bodyY+0.6f || fy<bodyY-3f)continue;
            float s=dx*5f+Mathf.Abs(fy-bodyY);
            if(s<score){score=s;surfaceY=fy;found=true;}
        }
        return found;
    }

    private static void MakePainterlyBackdropsContinuous(Transform art)
    {
        Sprite root=MakeFeathered("BG_VeyraRootSanctuary_v4.png","BG_VeyraRootSanctuary_feather.png");
        Sprite archive=MakeFeathered("BG_VeyraEchoArchive_v4.png","BG_VeyraEchoArchive_feather.png");
        int count=0;
        foreach(SpriteRenderer sr in art.GetComponentsInChildren<SpriteRenderer>(true))
        {
            if(!sr.name.EndsWith("_PaintedSanctuary",StringComparison.Ordinal))continue;
            Sprite old=sr.sprite;
            if(old==null)continue;
            bool alreadyFeathered=old.name.EndsWith("_feather",StringComparison.Ordinal);
            sr.sprite=old.name.Contains("EchoArchive")?archive:root;
            if(!alreadyFeathered)
            {
                // Feathered sides need overlapping canvas; keep original vertical scale.
                Vector3 scale=sr.transform.localScale;
                sr.transform.localScale=new Vector3(scale.x*1.30f,scale.y,scale.z);
                sr.color=Color.Lerp(sr.color,Color.white,.46f);
            }
            count++;
        }
        Note("Softened hard rectangular edges on "+count+" painterly backdrops, derived only from existing V4 images (no image generation).");
    }

    private static Sprite MakeFeathered(string input,string output)
    {
        string source=Source+"/"+input, destination=Output+"/"+output;
        Texture2D tex=new Texture2D(2,2,TextureFormat.RGBA32,false,false);
        try{
            if(!ImageConversion.LoadImage(tex,File.ReadAllBytes(Abs(source)),false))throw new InvalidOperationException("PNG unreadable: "+source);
            Color32[] pixels=tex.GetPixels32();int w=tex.width,h=tex.height;
            float edge=Mathf.Max(1,w*.13f);
            for(int y=0;y<h;y++)for(int x=0;x<w;x++)
            {
                int i=y*w+x;float a=Mathf.Clamp01(Mathf.Min(x,w-1-x)/edge);
                a=a*a*(3f-2f*a);Color32 p=pixels[i];p.a=(byte)Mathf.RoundToInt(p.a*a);pixels[i]=p;
            }
            tex.SetPixels32(pixels);tex.Apply(false,false);
            File.WriteAllBytes(Abs(destination),tex.EncodeToPNG());
            AssetDatabase.ImportAsset(destination,ImportAssetOptions.ForceSynchronousImport);
            TextureImporter importer=AssetImporter.GetAtPath(destination) as TextureImporter;
            if(importer==null)throw new InvalidOperationException("No importer: "+destination);
            importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;
            importer.spritePixelsPerUnit=100f;importer.mipmapEnabled=false;importer.filterMode=FilterMode.Bilinear;
            importer.alphaIsTransparency=true;importer.textureCompression=TextureImporterCompression.Uncompressed;
            importer.maxTextureSize=4096;importer.SaveAndReimport();
            Sprite result=AssetDatabase.LoadAssetAtPath<Sprite>(destination);
            if(result==null)throw new InvalidOperationException("No derived background: "+destination);
            return result;
        }finally{UnityEngine.Object.DestroyImmediate(tex);}
    }

    private static void RepairGroundAppearance(Tilemap source,Tilemap visual)
    {
        // Keep existing V4 691 visual cells and zero visual colliders; correct the clashing tint.
        TilemapRenderer collisionRenderer=source.GetComponent<TilemapRenderer>();
        if(collisionRenderer!=null)collisionRenderer.enabled=false;
        visual.color=new Color(.34f,.55f,.52f,.83f);
        TilemapRenderer v=visual.GetComponent<TilemapRenderer>();
        if(v!=null){v.enabled=true;v.sortingLayerName="Gameplay";v.sortingOrder=-8;}
        foreach(TilemapRenderer t in visual.GetComponentsInChildren<TilemapRenderer>(true))
            if(t!=v && t.GetComponent<Tilemap>()!=source)Note("Unexpected extra visual Tilemap renderer: "+t.name);
        Note("Neutralized bright rectangular Kenney tiles to subdued subterranean mineral tones; gameplay tilemap unchanged.");
    }

    private static void ReplaceFalseBellAtShrine(Scene scene)
    {
        GameObject shrine=Find(scene,"EchoDashShrine");
        if(shrine==null)throw new InvalidOperationException("R06 shrine is missing.");
        SpriteRenderer sr=shrine.GetComponent<SpriteRenderer>();
        if(sr==null)throw new InvalidOperationException("R06 shrine sprite renderer missing.");
        Sprite pulse=AssetDatabase.LoadAssetAtPath<Sprite>(Vfx);
        sr.sprite=pulse;sr.color=new Color(.55f,.96f,.91f,.82f);
        sr.sortingLayerName="Gameplay";sr.sortingOrder=11;
        // Never scale the shrine's Transform: it owns the gameplay trigger.
        // The glyph is the existing original resonance sprite, not a second bell.
        Note("R06 replaced mistaken bell-shaped EchoDashShrine art with existing original resonance glyph; Dash logic unchanged.");
    }

    private static void SupportAndPositionRealHeartBell(Scene scene,Tilemap ground)
    {
        GameObject bellRoot=Find(scene,"R12_HeartBellV4");
        if(bellRoot==null)throw new InvalidOperationException("R12 HeartBell root missing.");
        SpriteRenderer sr=bellRoot.GetComponentsInChildren<SpriteRenderer>(true).FirstOrDefault(x=>x.name=="BellOfRemembrance_Cohesive");
        if(sr==null||sr.sprite==null)throw new InvalidOperationException("R12 bell sprite is missing.");
        float fy;
        RoomVolume chamber = AllScene<RoomVolume>(scene).FirstOrDefault(r=>r.RoomId=="R12");
        if(chamber==null)throw new InvalidOperationException("R12 collider volume absent.");
        float footSearchY=chamber.GetComponent<BoxCollider2D>().bounds.min.y+1.5f;
        if(!TryFloor(ground,176f,footSearchY,out fy))throw new InvalidOperationException("Cannot find real R12 floor near x=176; bell position unchanged.");
        // Stop the large bell from cutting through platform or hovering with no suspension geometry.
        float targetBottom=fy+.92f;
        sr.transform.position+=Vector3.up*(targetBottom-sr.bounds.min.y);
        // Reposition and scale original source-chain sprites into a continuous vertical run.
        SpriteRenderer[] links=bellRoot.GetComponentsInChildren<SpriteRenderer>(true)
            .Where(x=>x.name.StartsWith("HeartChain_",StringComparison.Ordinal)).OrderBy(x=>x.name).ToArray();
        float chainTop=sr.bounds.max.y-.18f;
        float ceiling=Mathf.Max(chainTop+.4f,fy+8f);
        if(links.Length>0)
        {
            for(int i=0;i<links.Length;i++)
            {
                float t=(i+.5f)/links.Length;
                SpriteRenderer link=links[i];
                link.transform.position=new Vector3(sr.bounds.center.x,Mathf.Lerp(ceiling,chainTop,t),sr.transform.position.z);
                float needed=(ceiling-chainTop)/links.Length +.12f;
                float size=link.sprite!=null?Mathf.Max(.01f,link.sprite.bounds.size.y):1f;
                float scale=Mathf.Clamp(needed/size,.12f,1.7f);
                link.transform.localScale=new Vector3(scale*.58f,scale,1);
                link.sortingLayerName="Mid";link.sortingOrder=0;
                link.color=new Color(.42f,.57f,.57f,.85f);
            }
        }
        foreach(Light2D light in bellRoot.GetComponentsInChildren<Light2D>(true))
            if(light.name=="HeartBellLight")light.transform.position=new Vector3(sr.bounds.center.x,sr.bounds.center.y,0);
        Note("R12 bell bottom now at actual floor+0.92u, with "+links.Length+" existing source-chain links from bell crown toward cavern ceiling. No new bell was drawn.");
    }

    private static void QuietJarringMarkers(Scene scene)
    {
        int count=0;
        foreach(string name in new[]{"Checkpoint_RootShrine","Checkpoint_EchoShrine","Checkpoint_BellKeeperGate"})
        {
            GameObject go=Find(scene,name);if(go==null)continue;
            SpriteRenderer sr=go.GetComponent<SpriteRenderer>();
            if(sr!=null){sr.sprite=AssetDatabase.LoadAssetAtPath<Sprite>(Vfx);sr.color=new Color(.59f,.94f,.86f,.6f);sr.sortingOrder=10;count++;}
        }
        Note("Restyled "+count+" Kenney checkpoint icons as original ECHOBOUND resonance sigils, scripts and triggers preserved.");
    }

    private static void Audit(Scene scene,Tilemap gameplay,Tilemap visual,int tileCount)
    {
        if(CountTiles(gameplay)!=tileCount)throw new InvalidOperationException("Gameplay tilemap count changed during repair.");
        if(visual.GetComponent<Collider2D>()!=null)throw new InvalidOperationException("Visual-only tilemap acquired collision.");
        foreach(string room in Rooms)
            if(!scene.GetRootGameObjects().SelectMany(x=>x.GetComponentsInChildren<RoomVolume>(true)).Any(r=>r.RoomId==room))
                throw new InvalidOperationException("Missing RoomVolume: "+room);
        for(int x=56;x<=64;x++)for(int y=-4;y<=-3;y++)
            if(gameplay.HasTile(new Vector3Int(x,y,0)))throw new InvalidOperationException("R03 Great Gap is blocked at "+x+","+y);
        foreach(string actorName in new[]{"NPC_CandleKeeper_R01","NPC_NameScribe_R08","NPC_ShadowlessChild_R10"})
        {
            GameObject actor=Find(scene,actorName);if(actor==null)throw new InvalidOperationException("Narrative actor absent: "+actorName);
            foreach(SpriteRenderer sr in actor.GetComponentsInChildren<SpriteRenderer>(true))
                if(sr.enabled && sr.sprite==null)throw new InvalidOperationException("Enabled NPC sprite is missing: "+actorName);
        }
        Note("Final static scene audit: 12 rooms intact, " + tileCount + " physics tiles unchanged, R03 gap clear, visual Tilemap collision absent, NPC sprite references non-null.");
    }

    private static int CountTiles(Tilemap tilemap)
    {int n=0;foreach(Vector3Int p in tilemap.cellBounds.allPositionsWithin)if(tilemap.HasTile(p))n++;return n;}
    private static IEnumerable<T> AllScene<T>(Scene scene) where T: Component
    {return scene.GetRootGameObjects().SelectMany(x=>x.GetComponentsInChildren<T>(true));}
    private static GameObject Find(Scene scene,string name)
    {return scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).FirstOrDefault(x=>x.name==name)?.gameObject;}
    private static string Abs(string assetPath)
    {return Path.Combine(Directory.GetParent(Application.dataPath).FullName,assetPath.Replace('/',Path.DirectorySeparatorChar));}
    private static void Backup(string assetPath)
    {
        string source=Abs(assetPath);if(!File.Exists(source))return;
        string dst=Path.Combine(backupDirectory,assetPath.Replace('/',Path.DirectorySeparatorChar));
        Directory.CreateDirectory(Path.GetDirectoryName(dst));File.Copy(source,dst,true);
        string meta=source+".meta";if(File.Exists(meta))File.Copy(meta,dst+".meta",true);
    }
    private static void MakeFolder(string path)
    {
        if(AssetDatabase.IsValidFolder(path))return;
        string parent=Path.GetDirectoryName(path)?.Replace('\\','/');
        if(string.IsNullOrEmpty(parent)||parent=="Assets")return;
        MakeFolder(parent);AssetDatabase.CreateFolder(parent,Path.GetFileName(path));
    }
    private static void Note(string value){LogLines.Add(value);Debug.Log("ECHOBOUND V5: "+value);}
}
#endif

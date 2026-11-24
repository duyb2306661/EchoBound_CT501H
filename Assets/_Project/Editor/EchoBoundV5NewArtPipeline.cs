// EchoBound: new-source art preparation + standalone player builds.
// Unity 6000.3.25f1. Install under Assets/_Project/Editor.
// Source preparation never edits a scene, prefab, collider, animation or old asset.
// No image generation, no Codex dependency. Staging is outside Assets.
#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using Debug = UnityEngine.Debug;

public static class EchoBoundV5NewArtPipeline
{
    const string Ref = "520a0c794dd75723a14bcc668b8705a76d8e6a32";
    const string Raw = "https://raw.githubusercontent.com/series-ai/jam-ready-assets/" + Ref + "/";
    const string Media = "https://media.githubusercontent.com/media/series-ai/jam-ready-assets/" + Ref + "/";
    const string Forest = "https://store.godotengine.org/asset/anokolisa/free-pixel-art-asset-pack-sidescroller-fantasy-16x16-forest-sprites/download/107/";
    const string Bell = "https://freesvg.org/converts/204138/300";
    const long MaxFile = 128L * 1024 * 1024;
    const long MaxExtracted = 512L * 1024 * 1024;
    static string Project => Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
    static string Stage => Path.Combine(Project, "EchoBound_ArtStaging_V5");
    static readonly HttpClient Http = new HttpClient(new HttpClientHandler { AllowAutoRedirect = true }) { Timeout = TimeSpan.FromSeconds(90) };
    static readonly List<string> Log = new List<string>();
    static readonly List<string> Manifest = new List<string>();
    static readonly List<string> Preview = new List<string>();
    static int errors;

    sealed class Pack
    {
        public readonly string folder, prefix, role;
        public readonly Color32 shadow, middle, light;
        public readonly string[] actions;
        public Pack(string f, string p, string r, Color32 s, Color32 m, Color32 l, params string[] a)
        { folder = f; prefix = p; role = r; shadow = s; middle = m; light = l; actions = a; }
        public string Root => "foozle-lucifer-" + folder + "/2D/characters/";
    }
    static Color32 C(byte r, byte g, byte b) => new Color32(r, g, b, 255);
    // Candidate assignments only, not approved canon designs. Preserve original silhouettes.
    static readonly Pack[] Packs = {
        new Pack("warrior", "Warrior", "Aren / Bell Keeper candidate", C(25,35,48), C(86,112,131), C(220,231,207), "Idle", "Walk", "Jump", "Attack01", "Hurt", "Death"),
        new Pack("cultist", "Cultist", "Former resident / Candle Keeper candidate", C(43,33,38), C(126,100,79), C(247,211,151), "Idle", "Walk", "Attack01", "Hurt", "Death"),
        new Pack("possessed", "Possesed", "Crawler / Hunter candidate", C(29,35,49), C(104,106,125), C(196,218,203), "Idle", "Walk", "Attack01", "Hurt", "Death"),
        new Pack("sorceress", "Sorceress", "Name Scribe / resident candidate", C(38,39,57), C(100,116,141), C(221,220,194), "Idle", "Run", "Jump", "Hurt", "Death"),
        new Pack("necromancer", "Necromancer", "Spitter / resident candidate", C(29,42,47), C(90,122,115), C(204,227,190), "Idle", "Jump")
    };

    [MenuItem("EchoBound/V5 New Art/1. Download and prepare new sources")]
    public static void Prepare()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating)
        { Debug.LogError("Exit Play Mode and wait for compilation before preparing art."); return; }
        errors = 0; Log.Clear(); Manifest.Clear(); Preview.Clear();
        Directory.CreateDirectory(Stage);
        Manifest.Add("role\tsource_url\tlocal_file\tsha256\tlicense\tstatus");
        Note("Project: " + Project + " | Unity: " + Application.unityVersion);
        Note("Preparation only. All previous project assets and scene references remain untouched.");
        try
        {
            int n = Packs.Sum(p => p.actions.Length) + 4, i = 0;
            foreach (Pack p in Packs)
            {
                Progress("License: " + p.folder, i++, n);
                bool licensed = Attempt("CC0 license " + p.folder, () => {
                    byte[] data = FetchGit(p.Root + "License.txt");
                    string license = Encoding.UTF8.GetString(data);
                    if (!license.Contains("CC0-1.0") || !license.Contains("Foozle")) throw new InvalidDataException("Expected source-specific CC0 license not found.");
                    Save("licenses/" + p.folder + ".txt", data);
                    Record(p.role, Raw + EscapePath(p.Root + "License.txt"), "licenses/" + p.folder + ".txt", data, "CC0-1.0", "LICENSE");
                });
                foreach (string action in p.actions)
                {
                    Progress(p.folder + " / " + action, i++, n);
                    if (!licensed) continue;
                    Attempt(p.folder + " / " + action, () => PrepareAction(p, action));
                }
            }
            Progress("High Forest 2.0 environment", i++, n);
            Attempt("Anokolisa environment archive", PrepareForest);
            Progress("Public-domain bell source", i++, n);
            Attempt("Bell image", () => {
                byte[] bytes = Fetch(Bell, MaxFile);
                string path = "original/bell/church-bell.png";
                Texture2D tex = Decode(bytes);
                try { Save(path, bytes); AddPreview("Church bell — candidate, source page license must be retained", path, tex.width, tex.height); }
                finally { UnityEngine.Object.DestroyImmediate(tex); }
                Record("R12 bell candidate", Bell, path, bytes, "Public domain (source page)", "CANDIDATE");
                Save("licenses/bell-source.txt", Encoding.UTF8.GetBytes("Source: https://freesvg.org/church-bell\nArtist: Stipo\nReview source terms and original artwork before production use.\n"));
            });
            WriteCanonChecklist();
        }
        catch (Exception e) { errors++; Note("FATAL: " + e); }
        finally
        {
            EditorUtility.ClearProgressBar();
            SaveText("manifest.tsv", string.Join("\n", Manifest));
            SaveText("preview.html", "<!doctype html><meta charset='utf-8'><title>EchoBound V5 candidate source review</title>" +
                "<style>body{background:#1c2730;color:#e5e2d5;font:16px system-ui;margin:24px}section{display:grid;grid-template-columns:repeat(auto-fill,minmax(200px,1fr));gap:12px}figure{margin:0;background:#30404b;padding:10px;overflow-wrap:anywhere}img{max-width:100%;max-height:260px;image-rendering:pixelated;object-fit:contain;background:#71818a}figcaption{font-size:13px}</style>" +
                "<h1>EchoBound V5 — new source candidates</h1><p>Original and recolored assets; not an approved final game render. No scene has been edited.</p><section>" + string.Join("\n", Preview) + "</section>");
            Note("Source preparation ended: " + errors + " error(s). No production art was replaced. See manifest.tsv and preview.html.");
            SaveText("report.txt", string.Join("\n", Log));
            Debug.Log("EchoBound V5 staging: " + Stage + " | errors=" + errors + " | scene unchanged.");
        }
    }

    static void PrepareAction(Pack p, string action)
    {
        string stem = p.prefix + "Right" + action;
        string pngPath = p.Root + "Right/Png/" + stem + ".png";
        string asePath = p.Root + "Right/Ase/" + stem + ".aseprite";
        byte[] png = FetchGit(pngPath), ase = FetchGit(asePath);
        if (ase.Length < 128 || U16(ase, 4) != 0xA5E0 || U32(ase, 0) != ase.Length)
            throw new InvalidDataException("Invalid Aseprite header: " + asePath);
        int count = U16(ase, 6), w = U16(ase, 8), h = U16(ase, 10);
        if (count < 1 || count > 512 || w < 1 || h < 1 || w > 1024 || h > 1024) throw new InvalidDataException("Unsafe frame dimensions.");
        string basePath = "original/" + p.folder + "/" + stem;
        Save(basePath + ".png", png); Save(basePath + ".aseprite", ase);
        Record(p.role, Raw + EscapePath(pngPath), basePath + ".png", png, "CC0-1.0", "ORIGINAL");
        Record(p.role, Raw + EscapePath(asePath), basePath + ".aseprite", ase, "CC0-1.0", "ORIGINAL_METADATA");
        Texture2D sheet = Decode(png);
        try
        {
            AddPreview(p.folder + " " + action + " — original atlas", basePath + ".png", sheet.width, sheet.height);
            // Only accept the exact canvas and frame count from the source metadata.
            // A packed/ambiguous atlas requires review, not guessed slicing.
            bool horizontal = sheet.width == checked(w * count) && sheet.height == h;
            bool vertical = sheet.width == w && sheet.height == checked(h * count);
            if (!horizontal && !vertical) throw new InvalidDataException("Atlas layout differs from Aseprite canvas; source preserved, slicing refused: " + sheet.width + "x" + sheet.height + ", " + count + " frames " + w + "x" + h);
            var durations = ReadDurations(ase, count);
            var frames = new List<Color32[]>();
            int left = w, bottom = h, right = -1, top = -1;
            Color32[] atlas = sheet.GetPixels32();
            for (int f = 0; f < count; f++)
            {
                int ox = horizontal ? f * w : 0, oy = horizontal ? 0 : sheet.height - (f + 1) * h;
                var pixels = new Color32[w * h];
                for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
                {
                    Color32 c = atlas[(oy + y) * sheet.width + ox + x];
                    pixels[y*w+x] = c;
                    if (c.a != 0) { left = Math.Min(left, x); bottom = Math.Min(bottom, y); right = Math.Max(right, x); top = Math.Max(top, y); }
                }
                if (!pixels.Any(c => c.a != 0)) throw new InvalidDataException("Blank source frame " + f);
                frames.Add(pixels);
            }
            // A single common crop for the whole action avoids frame-to-frame pivot jumps.
            // Metadata keeps the original canvas and origin for later cross-action alignment.
            string dir = "adapted/" + p.folder + "/" + action;
            int cw = right-left+1, ch = top-bottom+1;
            var meta = new StringBuilder("frame\tduration_ms\toriginal_width\toriginal_height\tcrop_left\tcrop_bottom\tcrop_width\tcrop_height\n");
            for (int f=0; f<count; f++)
            {
                var cropped = new Color32[cw*ch];
                for(int y=0;y<ch;y++) for(int x=0;x<cw;x++) cropped[y*cw+x] = Recolor(frames[f][(bottom+y)*w+left+x], p);
                Texture2D t = new Texture2D(cw, ch, TextureFormat.RGBA32, false);
                try
                {
                    t.SetPixels32(cropped); t.Apply(false,false);
                    string path = dir + "/" + f.ToString("D3") + ".png";
                    byte[] data = t.EncodeToPNG(); Save(path,data);
                    Record(p.role, Raw+EscapePath(pngPath), path,data,"CC0-1.0","RECOLORED_CANDIDATE_FRAME");
                    AddPreview(p.folder+" / "+action+" / "+f, path,cw,ch);
                }
                finally { UnityEngine.Object.DestroyImmediate(t); }
                meta.AppendLine(string.Join("\t", new[]{f,durations[f],w,h,left,bottom,cw,ch}));
            }
            SaveText(dir+"/frames.tsv", meta.ToString());
            Note("OK " + p.folder + "/" + action + " — " + count + " source frames; shared crop " + cw + "x" + ch);
        }
        finally { UnityEngine.Object.DestroyImmediate(sheet); }
    }

    static int[] ReadDurations(byte[] ase, int count)
    {
        var durations = new int[count]; int offset = 128; int defaultMs = Math.Max(1, U16(ase, 16));
        for(int i=0;i<count;i++)
        {
            if (offset > ase.Length-16 || U16(ase,offset+4)!=0xF1FA) throw new InvalidDataException("Invalid Aseprite frame block.");
            uint size = U32(ase,offset); int ms = U16(ase,offset+8);
            if(size<16 || size>ase.Length-offset) throw new InvalidDataException("Invalid Aseprite frame length.");
            durations[i] = ms > 0 ? ms : defaultMs; offset += (int)size;
        }
        return durations;
    }
    static Color32 Recolor(Color32 c, Pack p)
    {
        if (c.a == 0) return c;
        float l = (0.2126f*c.r + 0.7152f*c.g + 0.0722f*c.b)/255f;
        Color32 v = l < .48f ? Color32.Lerp(p.shadow,p.middle,l/.48f) : Color32.Lerp(p.middle,p.light,(l-.48f)/.52f);
        // Small original-color contribution retains source detail and avoids flat monotone silhouettes.
        v = Color32.Lerp(v,c,.22f); v.a = c.a; return v;
    }

    static void PrepareForest()
    {
        byte[] bytes = Fetch(Forest, MaxFile);
        if(bytes.Length<4 || bytes[0]!=0x50 || bytes[1]!=0x4b) throw new InvalidDataException("Official download did not return ZIP bytes.");
        string path="original/environment/high-forest.zip"; Save(path,bytes);
        Record("Environment candidate",Forest,path,bytes,"Apache-2.0 listed by publisher; retain original notices","ARCHIVE_CANDIDATE");
        string root=SafePath("original/environment/extracted"); Directory.CreateDirectory(root);
        long total=0; int pngCount=0; var seen=new HashSet<string>(StringComparer.OrdinalIgnoreCase); var licenses=new List<string>();
        using(var stream=new MemoryStream(bytes,false)) using(var zip=new ZipArchive(stream,ZipArchiveMode.Read,false))
        {
            if(zip.Entries.Count>12000) throw new InvalidDataException("Archive has too many entries.");
            foreach(var entry in zip.Entries)
            {
                if(string.IsNullOrEmpty(entry.Name)) continue;
                string name=entry.FullName.Replace('\\','/');
                string ext=Path.GetExtension(name).ToLowerInvariant();
                bool notice=entry.Name.IndexOf("license",StringComparison.OrdinalIgnoreCase)>=0 || entry.Name.IndexOf("notice",StringComparison.OrdinalIgnoreCase)>=0 || entry.Name.IndexOf("readme",StringComparison.OrdinalIgnoreCase)>=0;
                if(ext!=".png" && ext!=".ase" && ext!=".aseprite" && !notice) continue;
                if(entry.Length<0 || entry.Length>MaxFile || (total+=entry.Length)>MaxExtracted) throw new InvalidDataException("Archive extraction limit reached.");
                string rel="original/environment/extracted/"+name;
                string target=SafePath(rel);
                if(!target.StartsWith(root+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase) || !seen.Add(target)) throw new InvalidDataException("Unsafe or duplicate ZIP entry: "+name);
                byte[] item;
                using(var input=entry.Open()) item=ReadBounded(input,Math.Min(MaxFile,entry.Length));
                if(item.LongLength!=entry.Length) throw new InvalidDataException("Truncated ZIP entry: "+name);
                Save(rel,item);
                if(notice) licenses.Add(rel);
                if(ext==".png")
                {
                    Texture2D t=Decode(item);
                    try { AddPreview("Environment / "+name,rel,t.width,t.height); } finally { UnityEngine.Object.DestroyImmediate(t); }
                    pngCount++;
                    Record("Terrain / background candidate",Forest,rel,item,"Apache-2.0 listed by publisher; review archive license","ORIGINAL_CANDIDATE");
                }
            }
        }
        if(pngCount==0) throw new InvalidDataException("No usable PNG in the downloaded archive.");
        SaveText("licenses/environment-source.txt","Official source: "+Forest+"\nPublisher: Anokolisa\nArchive license/notice files:\n"+string.Join("\n",licenses)+"\nRetain license and notices; review source terms before production import.\n");
        Note("Environment inventory: "+pngCount+" PNGs; "+licenses.Count+" notice/readme files; not assigned to terrain yet.");
    }

    static byte[] FetchGit(string path)
    {
        string escaped=EscapePath(path);
        byte[] raw=Fetch(Raw+escaped,MaxFile);
        string prefix=Encoding.ASCII.GetString(raw,0,Math.Min(raw.Length,256));
        if(!prefix.StartsWith("version https://git-lfs.github.com/spec/v1",StringComparison.Ordinal)) return raw;
        var sha=Regex.Match(prefix,@"oid sha256:([a-f0-9]{64})"); var size=Regex.Match(prefix,@"size ([0-9]+)");
        if(!sha.Success || !size.Success || !long.TryParse(size.Groups[1].Value,out long len) || len<1 || len>MaxFile) throw new InvalidDataException("Invalid LFS pointer "+path);
        byte[] media=Fetch(Media+escaped,len);
        if(media.LongLength!=len || !string.Equals(Hash(media),sha.Groups[1].Value,StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException("LFS SHA-256 or length mismatch: "+path);
        return media;
    }
    static byte[] Fetch(string url,long max)
    {
        Exception last=null;
        for(int attempt=0;attempt<2;attempt++)
        {
            try
            {
                using(var req=new HttpRequestMessage(HttpMethod.Get,url))
                {
                    req.Headers.UserAgent.ParseAdd("EchoBoundArtPreparation/1.0");
                    using(var response=Http.SendAsync(req,HttpCompletionOption.ResponseContentRead).GetAwaiter().GetResult())
                    {
                        response.EnsureSuccessStatusCode();
                        if(response.Content.Headers.ContentLength.HasValue && response.Content.Headers.ContentLength.Value>max) throw new InvalidDataException("Download size exceeds limit.");
                        using(var stream=response.Content.ReadAsStreamAsync().GetAwaiter().GetResult()) return ReadBounded(stream,max);
                    }
                }
            }
            catch(Exception e) {last=e; if(attempt==0) System.Threading.Thread.Sleep(500);}
        }
        throw new IOException("Download failed: "+url,last);
    }
    static byte[] ReadBounded(Stream stream,long max)
    {
        using(var output=new MemoryStream()) {byte[] buffer=new byte[65536]; int read; while((read=stream.Read(buffer,0,buffer.Length))>0) {if(output.Length+read>max) throw new InvalidDataException("Size limit exceeded."); output.Write(buffer,0,read);} return output.ToArray();}
    }
    static Texture2D Decode(byte[] bytes)
    {
        if(bytes.Length<24 || bytes[0]!=137 || bytes[1]!=80 || bytes[2]!=78 || bytes[3]!=71 || bytes[4]!=13 || bytes[5]!=10 || bytes[6]!=26 || bytes[7]!=10) throw new InvalidDataException("Expected PNG, not HTML/error response.");
        int w=(bytes[16]<<24)|(bytes[17]<<16)|(bytes[18]<<8)|bytes[19], h=(bytes[20]<<24)|(bytes[21]<<16)|(bytes[22]<<8)|bytes[23];
        if(w<1 || h<1 || w>8192 || h>8192 || (long)w*h>32000000) throw new InvalidDataException("Unsafe PNG dimensions.");
        var t=new Texture2D(2,2,TextureFormat.RGBA32,false);
        if(!ImageConversion.LoadImage(t,bytes,false)) {UnityEngine.Object.DestroyImmediate(t);throw new InvalidDataException("PNG decode failed.");} return t;
    }
    static int U16(byte[] b,int offset) => b[offset] | (b[offset+1]<<8);
    static uint U32(byte[] b,int offset) => (uint)b[offset] | ((uint)b[offset+1]<<8) | ((uint)b[offset+2]<<16) | ((uint)b[offset+3]<<24);
    static string EscapePath(string p) => string.Join("/",p.Split('/').Select(Uri.EscapeDataString));
    static string Hash(byte[] b) {using(var sha=SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(b)).Replace("-","").ToLowerInvariant();}
    static string SafePath(string rel)
    {
        if(Path.IsPathRooted(rel) || rel.Split(new[]{'/','\\'}).Any(x=>x==".." || x.Contains(":"))) throw new InvalidDataException("Unsafe relative path: "+rel);
        string root=Path.GetFullPath(Stage)+Path.DirectorySeparatorChar, full=Path.GetFullPath(Path.Combine(root,rel));
        if(!full.StartsWith(root,StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException("Path escapes staging."); return full;
    }
    static void Save(string rel,byte[] bytes) {string full=SafePath(rel);Directory.CreateDirectory(Path.GetDirectoryName(full));File.WriteAllBytes(full,bytes);}
    static void SaveText(string rel,string content) => Save(rel,Encoding.UTF8.GetBytes(content));
    static void Note(string s) => Log.Add(s);
    static bool Attempt(string name,Action action) {try{action();return true;}catch(Exception e){errors++;Note("FAILED "+name+": "+e);return false;}}
    static void Progress(string s,int i,int n) => EditorUtility.DisplayProgressBar("EchoBound V5 — new art sources",s,Mathf.Clamp01((float)i/Math.Max(1,n)));
    static void Record(string role,string url,string file,byte[] bytes,string license,string status) => Manifest.Add(string.Join("\t",new[]{role,url,file,Hash(bytes),license,status}));
    static void AddPreview(string label,string rel,int w,int h)
    {
        Preview.Add("<figure><img loading='lazy' src='"+WebUtility.HtmlEncode(EscapePath(rel))+"' width='"+Math.Min(640,Math.Max(80,w*2))+"'><figcaption>"+WebUtility.HtmlEncode(label+" ("+w+"×"+h+")")+"</figcaption></figure>");
    }
    static void WriteCanonChecklist()
    {
        SaveText("canon-role-review.tsv","Role\tRequired design\tApproval\n"+
            "Aren\tFormer engineer; chest-bound core; distinct from the guard; full movement and combat frames\tPENDING\n"+
            "Bell Keeper\tLiving former colleague; readable guarded stance; not a monster\tPENDING\n"+
            "Crawler\tFormer Veyra resident; grounded movement; distinct silhouette\tPENDING\n"+
            "Hunter\tFormer Veyra resident; pursuit and clear attack anticipation\tPENDING\n"+
            "Flyer\tFormer Veyra resident; coherent airborne silhouette, not generic fauna\tPENDING\n"+
            "Spitter\tFormer Veyra resident; readable projectile origin and windup\tPENDING\n"+
            "Candle Keeper\tDistinct living resident and candle\tPENDING\n"+
            "Name Scribe\tDistinct archive resident and records\tPENDING\n"+
            "Shadowless Child\tMara echo; child-shaped; no cast shadow; not resurrected\tPENDING\n"+
            "Terrain\tContinuous underground city and ancient roots; match original 691 physics cells; no tile seams\tPENDING\n"+
            "R03/R07\tGreat Gap and return route; preserve nine-cell gap and Echo Dash dependency\tPENDING\n"+
            "R06\tEcho shrine provides primer rhythm; not a bell\tPENDING\n"+
            "R12\tHeart Bell suspended with visible support and root network; preserve all endings\tPENDING\n"+
            "Audio/VFX/UI\tNew licensed source; preserve localization and gameplay timings\tPENDING\n");
    }

    // Explicitly builds the CURRENT saved project; does not claim staged art has been installed.
    [MenuItem("EchoBound/V5 New Art/2. Build CURRENT project - Windows x64")]
    public static void BuildWindows() => Build(BuildTarget.StandaloneWindows64,"Windows64/EchoBound.exe");
    [MenuItem("EchoBound/V5 New Art/3. Build CURRENT project - macOS")]
    public static void BuildMac() => Build(BuildTarget.StandaloneOSX,"macOS/EchoBound.app");
    static void Build(BuildTarget target,string rel)
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) {Debug.LogError("Exit Play Mode and wait for compilation.");return;}
        for(int i=0;i<UnityEngine.SceneManagement.SceneManager.sceneCount;i++) if(UnityEngine.SceneManagement.SceneManager.GetSceneAt(i).isDirty) {Debug.LogError("Save all open scenes before building. No scene will be modified.");return;}
        if(!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone,target)) {Debug.LogError("Install the matching Unity Build Support module first: "+target);return;}
        string[] scenes=EditorBuildSettings.scenes.Where(s=>s.enabled).Select(s=>s.path).ToArray();
        if(scenes.Length==0 || !scenes.Any(s=>s.EndsWith("/World.unity",StringComparison.OrdinalIgnoreCase)) || !scenes.Any(s=>s.EndsWith("/MainMenu.unity",StringComparison.OrdinalIgnoreCase))) {Debug.LogError("Build Profiles must contain enabled MainMenu.unity and World.unity. Existing order is preserved.");return;}
        if(scenes.Any(s=>!File.Exists(Path.Combine(Project,s)))) {Debug.LogError("Enabled scene file is missing.");return;}
        string output=Path.Combine(Project,"EchoBound_Builds",DateTime.Now.ToString("yyyyMMdd_HHmmss_fff"),rel);Directory.CreateDirectory(Path.GetDirectoryName(output));
        try
        {
            BuildReport report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=scenes,target=target,locationPathName=output,options=BuildOptions.StrictMode});
            string message="CURRENT PROJECT build: "+report.summary.result+" | errors="+report.summary.totalErrors+" | warnings="+report.summary.totalWarnings+" | "+output;
            File.WriteAllText(Path.Combine(Path.GetDirectoryName(output),"build-result.txt"),message);
            if(report.summary.result==BuildResult.Succeeded) Debug.Log(message);else Debug.LogError(message);
        }
        catch(Exception e){Debug.LogException(e);}
    }
    [MenuItem("EchoBound/V5 New Art/Open staging folder")]
    public static void OpenStaging(){Directory.CreateDirectory(Stage);EditorUtility.RevealInFinder(Stage);}
}
#endif

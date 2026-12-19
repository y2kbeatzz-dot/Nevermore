using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Nevermore {
 // Data-only importer for CMTheme v1 archives. No source scripts, assemblies, external paths or network requests.
 internal static class CmThemeImport {
  [Serializable] sealed class Entry {public string key,hex,image;}
  [Serializable] sealed class Fx {
   public bool enabled=true,tintImages;public string effect,tint="#FFFFFF";public string[] images;
   public float amount=.4f,speed=1,size=1,opacity=.6f,angle;
  }
  [Serializable] sealed class Wall {
   public string window,image,tint="#FFFFFF",effect,effectTint="#FFFFFF",gradientBottom="#000000";
   public bool enabled=true,flipX,flipY,gradient,onTop;
   public int fit;
   public float opacity=.5f,size=100,x=.5f,y=.5f,rotation,blurLike,blur,gradientBottomOpacity,effectAmount=.4f,effectSpeed=1,effectSize=1,effectOpacity=.6f;
   public Fx[] effects;
  }
  [Serializable] sealed class Manifest {
   public int version;public string name,description,author;public Entry[] colors,overrides,icons;
   public Wall[] backgrounds;public bool useIcons=true,tintIcons,playGifs=true;public float gifSpeed=1;
  }
  sealed class Reader {
   internal readonly ZipArchive zip;
   internal readonly List<string> created=new List<string>();
   readonly Dictionary<string,string> saved=new Dictionary<string,string>(StringComparer.Ordinal);
   internal Reader(ZipArchive archive){zip=archive;}
   internal string Image(string path,bool icon){
    if(string.IsNullOrWhiteSpace(path))return "";
    if(saved.TryGetValue((icon?"i:":"w:")+path,out var result))return result;
    // Never join an archive-supplied path to the project filesystem.
    string[] parts=path.Split('/');
    if(parts.Length!=2||parts.Any(s=>s.Length==0||s==".."||s=="."||s.Contains("\\")||s.Contains(":"))||
       (icon?(parts[0]!="icons"&&parts[0]!="particles"):parts[0]!="pictures"))return "";
    string ext=Path.GetExtension(parts[1]).ToLowerInvariant();
    if(ext!=".png"&&ext!=".jpg"&&ext!=".jpeg"&&(icon||ext!=".gif"))return "";
    var entry=zip.GetEntry(path);if(entry==null||entry.Length<8)return "";
    string dir=icon?MediaAssets.IconDir:MediaAssets.WallDir;
    Directory.CreateDirectory(dir);
    string file="NM-"+Guid.NewGuid().ToString("N").Substring(0,10)+"-"+SafeName(Path.GetFileNameWithoutExtension(parts[1]))+ext;
    string destination=Path.Combine(dir,file);
    using(var input=entry.Open()){
     var bytes=new byte[(int)entry.Length];int offset=0,count;while(offset<bytes.Length&&(count=input.Read(bytes,offset,bytes.Length-offset))>0)offset+=count;
     if(offset!=bytes.Length||input.ReadByte()!=-1)throw new InvalidDataException("Theme image length mismatch.");
     bool png=bytes[0]==137&&bytes[1]==80&&bytes[2]==78&&bytes[3]==71;
     bool jpg=bytes[0]==255&&bytes[1]==216;
     bool gif=bytes[0]==71&&bytes[1]==73&&bytes[2]==70&&bytes[3]==56;
     if((ext==".png"&&!png)||(ext==".gif"&&!gif)||((ext==".jpg"||ext==".jpeg")&&!jpg))return "";
     created.Add(destination);File.WriteAllBytes(destination,bytes);
    }
    result=icon?"Custom:"+file:destination;saved[(icon?"i:":"w:")+path]=result;return result;
   }
   internal void Rollback(){foreach(var path in created)try{if(File.Exists(path))File.Delete(path);}catch{}}
  }
  static string SafeName(string s){var chars=s.Where(c=>char.IsLetterOrDigit(c)||c=='-'||c=='_').Take(70).ToArray();return chars.Length==0?"image":new string(chars);}
  static string ColorValue(string value,string fallback){return !string.IsNullOrEmpty(value)&&ColorUtility.TryParseHtmlString(value,out var c)?Theme.Hex(c):fallback;}
  static string Get(Entry[] list,string key,string fallback){
   var e=list?.FirstOrDefault(x=>x!=null&&string.Equals(x.key,key,StringComparison.OrdinalIgnoreCase));
   return ColorValue(e?.hex,fallback);
  }
  static string Panel(string name){
   switch((name??"").ToLowerInvariant()){
    case "hierarchy":return "Hierarchy";case "project":return "Project";case "inspector":return "Inspector";
    case "console":return "Console";case "scene":return "Scene";case "game":return "Game Controls";
    case "animator":return "Animator";case "animation":return "Animation";case "vrchat":return "VRChat SDK";
    default:return null;
   }
  }
  static string Effect(string effect){
   switch((effect??"").ToLowerInvariant()){
    case "hearts":return "Floating Hearts";case "sakura":case "petals":return "Rose Petals";case "embers":return "Purple Embers";
    case "sparkles":return "Sparkles";case "notes":return "Floating Stars";case "snow":return "Snow";case "rain":return "Rain";case "stars":return "Floating Stars";
    case "bats":return "Flying Bats";case "fireflies":return "Fireflies";case "smoke":return "Smoke";case "skulls":return "Falling Skulls";
    default:return "None";
   }
  }
  static PanelStyle Profile(WorkspacePreset preset,string kind){
   var p=preset.panels.Find(x=>x.panel==kind);
   if(p==null){p=preset.global.Clone();p.panel=kind;p.inherit=false;preset.panels.Add(p);}return p;
  }
  static string Category(string key){
   switch(key){
    case "Folder Icon":return "Folder";case "cs Script Icon":return "Script";case "Material Icon":return "Material";
    case "Texture Icon":return "Texture";case "Prefab Icon":return "Prefab";case "GameObject Icon":return "GameObject";
    case "Camera Icon":return "Camera";case "Light Icon":return "Light";case "AudioClip Icon":return "Audio";
    case "AnimationClip Icon":return "Animation";case "Shader Icon":return "Shader";case "SceneAsset Icon":return "Scene";
    case "Avatar Icon":return "Avatar";case "ParticleSystem Icon":return "Particle";default:return null;
   }
  }
  // Additional exact type matches keep components and asset types separate where Nevermore has a native callback.
  static string TypeKey(string key){
   switch(key){
    case "AnimatorController Icon":return "AnimatorController";case "Animator Icon":return "Animator";
    case "AudioSource Icon":return "AudioSource";case "BoxCollider Icon":return "BoxCollider";
    case "MeshRenderer Icon":return "MeshRenderer";case "Mesh Icon":return "Mesh";case "Rigidbody Icon":return "Rigidbody";
    case "SkinnedMeshRenderer Icon":return "SkinnedMeshRenderer";case "Transform Icon":return "Transform";case "TextAsset Icon":return "TextAsset";
    case "ScriptableObject Icon":return "ScriptableObject";case "AvatarMask Icon":return "AvatarMask";case "AssemblyDefinitionAsset Icon":return "AssemblyDefinitionAsset";
    default:return null;
   }
  }
  internal static WorkspacePreset Import(string path,out string report){
   report="";if(new FileInfo(path).Length>160L*1024*1024)throw new InvalidDataException("CMTheme archive is too large.");
   using(var file=File.OpenRead(path))using(var zip=new ZipArchive(file,ZipArchiveMode.Read)){
    if(zip.Entries.Count>200)throw new InvalidDataException("Too many theme entries.");
    long total=0;var names=new HashSet<string>(StringComparer.Ordinal);
    foreach(var entry in zip.Entries){
     if(!names.Add(entry.FullName)||entry.Length>24L*1024*1024||(total+=entry.Length)>160L*1024*1024)throw new InvalidDataException("Duplicate entries or theme size limit exceeded.");
    }
    var manifest=zip.GetEntry("theme.json");if(manifest==null||manifest.Length>1024*1024)throw new InvalidDataException("Missing or oversized CMTheme manifest.");
    Manifest cm;using(var input=new StreamReader(manifest.Open()))cm=JsonUtility.FromJson<Manifest>(input.ReadToEnd());
    if(cm==null||cm.version!=1||string.IsNullOrWhiteSpace(cm.name)||cm.colors==null||cm.colors.Length==0)throw new InvalidDataException("Unsupported CMTheme format (expected version 1).");
    var reader=new Reader(zip);try{
     var t=new Theme{name=cm.name.Trim(),description=cm.description??"",creator=cm.author??"Unknown",icon="Folder",effect="None",sourceFormat="CMTheme v1",sourceName=cm.name.Trim(),sourceCreator=cm.author??"Unknown"};
     t.background=Get(cm.colors,"bg",t.background);t.panel=Get(cm.colors,"panel",t.panel);t.text=Get(cm.colors,"text",t.text);t.accent=Get(cm.colors,"accent",t.accent);
     var g=PanelStyle.FromTheme(t);g.wallpaper="";g.wallpaperEnabled=false;g.effectsEnabled=false;g.effect="None";g.defaultIcon="Folder";g.tabIcon="Unity";g.onlyAssignedIcons=true;
     g.icon=cm.tintIcons?t.accent:"#FFFFFF";g.header=t.panel;g.button=Get(cm.colors,"panel-alt",g.button);g.search=g.button;g.inactiveTab=t.panel;
     g.selection=Get(cm.colors,"selected",g.selection);g.activeTab=g.selection;g.hover=Get(cm.overrides,"ControlHover",Get(cm.colors,"hover",g.hover));
     g.border=Get(cm.overrides,"Border",Get(cm.colors,"border",g.border));g.separator=g.border;g.scrollbar=Get(cm.colors,"subtext",g.scrollbar);
     var preset=new WorkspacePreset{name=t.name,description=t.description,creator=t.creator,theme=t,global=g};
     int walls=0,icons=0,assigned=0,effects=0;var unmapped=new HashSet<string>();
     foreach(var b in cm.backgrounds??Array.Empty<Wall>()){
      if(b==null)continue;string panel=Panel(b.window);if(panel==null){if(b.enabled&&!string.IsNullOrEmpty(b.image))unmapped.Add(b.window??"Other");continue;}
      var p=Profile(preset,panel);p.wallpaper=reader.Image(b.image,false);p.wallpaperEnabled=b.enabled&&!string.IsNullOrEmpty(p.wallpaper);
      if(p.wallpaperEnabled)walls++;
      p.wallOpacity=Mathf.Clamp01(b.opacity);p.wallZoom=Mathf.Clamp(b.size/100f,.1f,3);p.wallX=Mathf.Clamp01(b.x);p.wallY=Mathf.Clamp01(b.y);
      p.rotation=Mathf.Clamp(b.rotation,-180,180);p.wallFlipX=b.flipX;p.wallFlipY=b.flipY;p.wallTint=ColorValue(b.tint,"#FFFFFF");
      p.fit=b.fit==0?"Fit":b.fit==1?"Crop":b.fit==2?"Stretch":"Tile";p.blur=Mathf.Clamp(Mathf.Max(b.blur,b.blurLike),0,4);
      p.wallFreeze=!cm.playGifs;p.wallSpeed=Mathf.Clamp(cm.gifSpeed,.1f,3);
      p.gradientOpacity=b.gradient?Mathf.Clamp01(b.gradientBottomOpacity):0;p.gradient=ColorValue(b.gradientBottom,g.gradient);
      var fx=b.effects?.FirstOrDefault(x=>x!=null&&x.enabled&&(!string.IsNullOrEmpty(x.effect)||(x.images!=null&&x.images.Length>0)));
      p.effect=Effect(fx?.effect??b.effect);p.effectColor=ColorValue(fx?.tint??b.effectTint,g.icon);
      p.effectSpeed=Mathf.Clamp(fx?.speed??b.effectSpeed,.1f,3);p.effectSize=Mathf.Clamp(fx?.size??b.effectSize,.4f,3);
      p.effectOpacity=Mathf.Clamp01(fx?.opacity??b.effectOpacity);p.density=Mathf.Clamp(Mathf.RoundToInt((fx?.amount??b.effectAmount)*50),1,50);
      p.effectDirection=fx?.angle??0;
      if(fx?.images!=null)foreach(var image in fx.images){p.effectIcon=reader.Image(image,true);p.effectTintImage=fx.tintImages;if(!string.IsNullOrEmpty(p.effectIcon)){if(p.effect=="None")p.effect="Floating Stars";break;}}
      var second=b.effects?.FirstOrDefault(x=>x!=null&&x!=fx&&x.enabled&&x.images!=null&&x.images.Length>0);
      if(second!=null){string art="";foreach(var image in second.images){art=reader.Image(image,true);if(!string.IsNullOrEmpty(art))break;}
       if(!string.IsNullOrEmpty(art))p.secondaryEffect=new ParticleLayer{effect="Floating Stars",icon=art,tintImage=second.tintImages,color=ColorValue(second.tint,"#FFFFFF"),density=Mathf.Clamp(Mathf.RoundToInt(second.amount*50),1,50),speed=Mathf.Clamp(second.speed,.1f,3),size=Mathf.Clamp(second.size,.4f,3),opacity=Mathf.Clamp01(second.opacity),direction=second.angle};}
      p.effectsEnabled=b.enabled&&(p.effect!="None"||p.secondaryEffect!=null);if(p.effectsEnabled)effects++;
     }
     foreach(var entry in cm.icons??Array.Empty<Entry>()){
      if(entry==null||string.IsNullOrEmpty(entry.key))continue;string icon=reader.Image(entry.image,true);if(string.IsNullOrEmpty(icon))continue;
      icons++;if(!t.galleryIcons.Contains(icon))t.galleryIcons.Add(icon);if(!cm.useIcons)continue;
      var key=entry.key;string tab=null;
      if(key.StartsWith("tab:",StringComparison.Ordinal))tab=Panel(key.Substring(4));
      else if(key=="UnityEditor.AnimationWindow")tab="Animation";else if(key=="UnityEditor.ConsoleWindow")tab="Console";
      else if(key=="Package Manager")tab="Package Manager";
      if(tab!=null){var p=Profile(preset,tab);p.tabIcon=icon;p.tabIconOverride=true;assigned++;continue;}
      string category=Category(key),type=TypeKey(key);
      if(key.StartsWith("folder:",StringComparison.Ordinal)&&key.Length>7){preset.rules.Add(new IconRule{category="Folder",folderName=key.Substring(7),icon=icon});assigned++;}
      else if(category!=null){preset.rules.Add(new IconRule{category=category,icon=icon});assigned++;}
      else if(type!=null){preset.rules.Add(new IconRule{typeName=type,icon=icon});assigned++;}
      // Toolbar, console status, folder-state variants and other unsupported icons are still in the local icon library.
     }
     // Preserve remaining art for manual use, including unassigned particle images.
     foreach(var entry in zip.Entries){if(entry.FullName.StartsWith("particles/",StringComparison.Ordinal)){var art=reader.Image(entry.FullName,true);if(!string.IsNullOrEmpty(art)&&!t.galleryIcons.Contains(art))t.galleryIcons.Add(art);}}
     report=walls+" panel wallpapers • "+icons+" icon entries ("+assigned+" automatic assignments) • "+effects+" panel effects.\n\n"
      +"Original creator: "+preset.creator+". All artwork stays local. Folder artwork is placed on the native folder shell; unsupported controls and extra effect layers remain available only where supported."
      +(unmapped.Count>0?"\nUnmapped backgrounds: "+string.Join(", ",unmapped)+".":"");
     return preset;
    }catch{reader.Rollback();throw;}
   }
  }
  static WorkspacePreset SavePreset(string path,out string report){
   var preset=Import(path,out report);string original=preset.name;int suffix=2;
   while(Store.Data.presets.Any(x=>x!=null&&x.name==preset.name))preset.name=original+" ("+(suffix++)+")";
   Store.Data.presets.Add(preset);return preset;
  }
  internal static void Choose(){
   string path=EditorUtility.OpenFilePanel("Import CMTheme","","cmtheme");if(string.IsNullOrEmpty(path))return;
   try{var preset=SavePreset(path,out string report);Workspace.Apply(preset);
    EditorUtility.DisplayDialog("CMTheme imported — "+preset.name,report,"OK");
   }catch(Exception e){EditorUtility.DisplayDialog("CMTheme could not be imported",e.Message,"OK");}
  }
  internal static void ChooseFolder(){
   string path=EditorUtility.OpenFolderPanel("Choose folder containing CMThemes","","");if(string.IsNullOrEmpty(path))return;
   try{
    var files=Directory.GetFiles(path).Where(x=>Path.GetExtension(x).Equals(".cmtheme",StringComparison.OrdinalIgnoreCase)).OrderBy(x=>x).Take(40).ToArray();
    int count=0;WorkspacePreset last=null;var errors=new List<string>();
    foreach(var file in files)try{last=SavePreset(file,out _);count++;}catch(Exception ex){errors.Add(Path.GetFileName(file)+": "+ex.Message);}
    if(last!=null)Workspace.Apply(last);
    EditorUtility.DisplayDialog("CMTheme folder import",count+" theme(s) saved. "+(last!=null?"Applied "+last.name+". ":"")+"Find them in Theme Library → Saved workspace themes."+(errors.Count>0?"\n\n"+string.Join("\n",errors):""),"OK");
   }catch(Exception e){EditorUtility.DisplayDialog("CMTheme folder import",e.Message,"OK");}
  }
 }
}

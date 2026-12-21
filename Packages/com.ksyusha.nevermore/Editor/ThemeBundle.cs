using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using UnityEngine;
using UnityEditor;
namespace Nevermore {
 internal static class ThemeBundle {
  internal const string Extension="nevermore";
  internal const string Format="nevermore.theme";
  [Serializable] sealed class NativeManifest {public string format,title,creator,sourceFormat,sourceName,sourceCreator;public int version;}
  static NativeManifest Header(WorkspacePreset p)=>new NativeManifest{format=Format,version=1,title=p.name,creator=p.creator,sourceFormat=p.theme?.sourceFormat,sourceName=p.theme?.sourceName,sourceCreator=p.theme?.sourceCreator};
  internal static void Export(string path,WorkspacePreset original){
   if(original==null||original.global==null)throw new Exception("A workspace is required.");
   if(!Path.GetExtension(path).Equals("."+Extension,StringComparison.OrdinalIgnoreCase))path+="."+Extension;
   var preset=JsonUtility.FromJson<WorkspacePreset>(JsonUtility.ToJson(original));var walls=new List<PanelStyle>{preset.global};walls.AddRange(preset.panels);var media=new Dictionary<string,string>();int num=0;
   using(var file=File.Create(path))using(var zip=new ZipArchive(file,ZipArchiveMode.Create)){
    foreach(var panel in walls){
     if(panel==null)continue;
     panel.wallpaper=Pack(panel.wallpaper);
     panel.overlay=Pack(panel.overlay);
    }
    string Pack(string source){
     if(string.IsNullOrEmpty(source))return "";
     if(source.StartsWith("builtin:",StringComparison.Ordinal))return source;
     if(!Path.GetFullPath(source).StartsWith(Path.GetFullPath(MediaAssets.WallDir)+Path.DirectorySeparatorChar,StringComparison.Ordinal))throw new Exception("Wallpaper must be imported into Nevermore first.");
     if(!File.Exists(source)&&!Directory.Exists(source)){return "";}
     if(!media.TryGetValue(source,out string target)){
      target="wall/"+(++num);media[source]=target;
      if(Directory.Exists(source)){foreach(var image in Directory.GetFiles(source).Where(x=>IsImage(x)).Take(32))Copy(zip,image,target+"/"+Path.GetFileName(image));}
      else {target+=Path.GetExtension(source).ToLowerInvariant();media[source]=target;Copy(zip,source,target);}
     }
     return "pack:"+target;
    }
    var icons=new HashSet<string>(preset.theme?.galleryIcons??new List<string>());foreach(var rule in preset.rules??new List<IconRule>())if(rule!=null&&rule.icon!=null&&rule.icon.StartsWith("Custom:"))icons.Add(rule.icon);
    foreach(var panel in walls)if(panel!=null){if(panel.defaultIcon!=null&&panel.defaultIcon.StartsWith("Custom:"))icons.Add(panel.defaultIcon);if(panel.tabIcon!=null&&panel.tabIcon.StartsWith("Custom:"))icons.Add(panel.tabIcon);if(panel.effectIcon!=null&&panel.effectIcon.StartsWith("Custom:"))icons.Add(panel.effectIcon);if(panel.secondaryEffect?.icon!=null&&panel.secondaryEffect.icon.StartsWith("Custom:"))icons.Add(panel.secondaryEffect.icon);}
    foreach(var icon in icons){if(string.IsNullOrEmpty(icon)||!icon.StartsWith("Custom:",StringComparison.Ordinal))continue;string fileName=Path.GetFileName(icon.Substring(7));string local=Path.Combine(MediaAssets.IconDir,fileName);if(File.Exists(local))Copy(zip,local,"icons/"+fileName);}
    using(var writer=new StreamWriter(zip.CreateEntry("manifest.json").Open()))writer.Write(JsonUtility.ToJson(Header(preset),true));
    using(var writer=new StreamWriter(zip.CreateEntry("workspace.json").Open()))writer.Write(JsonUtility.ToJson(preset,true));
   }
  }
  static bool IsImage(string p){var e=Path.GetExtension(p).ToLowerInvariant();return e==".jpg"||e==".jpeg"||e==".png"||e==".gif";}
  static void Copy(ZipArchive zip,string source,string path){if(new FileInfo(source).Length>24*1024*1024)throw new Exception("Theme artwork exceeds the per-file limit.");using(var entry=zip.CreateEntry(path).Open())using(var file=File.OpenRead(source))file.CopyTo(entry);}
  internal static WorkspacePreset Import(string path){
   var root=Path.Combine(MediaAssets.WallDir,"Theme-"+Guid.NewGuid().ToString("N").Substring(0,12));Directory.CreateDirectory(root);Directory.CreateDirectory(MediaAssets.IconDir);
   var icons=new Dictionary<string,string>();var copiedIcons=new List<string>();
   try{
    using(var file=File.OpenRead(path))using(var zip=new ZipArchive(file,ZipArchiveMode.Read)){
     if(zip.Entries.Count>150)throw new Exception("Theme contains too many files.");long total=0;
     var seen=new HashSet<string>(StringComparer.Ordinal);
     foreach(var entry in zip.Entries)if(!seen.Add(entry.FullName))throw new Exception("Duplicate theme entry.");
     var header=zip.GetEntry("manifest.json");NativeManifest native=null;
     if(header!=null){
      if(header.Length>65536)throw new Exception("Oversized Nevermore manifest.");
      using(var reader=new StreamReader(header.Open()))native=JsonUtility.FromJson<NativeManifest>(reader.ReadToEnd());
      if(native==null||native.format!=Format||native.version!=1)throw new Exception("Unsupported Nevermore theme format or version.");
     }else if(Path.GetExtension(path).Equals("."+Extension,StringComparison.OrdinalIgnoreCase))throw new Exception("Missing Nevermore manifest.");
     var manifest=zip.GetEntry(native==null?"theme.json":"workspace.json");
     if(manifest==null||manifest.Length>1024*1024)throw new Exception("Missing or oversized workspace settings.");
     WorkspacePreset preset;using(var reader=new StreamReader(manifest.Open()))preset=JsonUtility.FromJson<WorkspacePreset>(reader.ReadToEnd());
     if(preset==null||preset.global==null||string.IsNullOrWhiteSpace(preset.name))throw new Exception("Invalid theme preset.");
     if(preset.theme==null)preset.theme=new Theme();
     if(native!=null){
      if(native.title!=preset.name)throw new Exception("Theme name does not match its manifest.");
      if(!string.IsNullOrEmpty(native.sourceFormat))preset.theme.sourceFormat=native.sourceFormat;
      if(!string.IsNullOrEmpty(native.sourceName))preset.theme.sourceName=native.sourceName;
      if(!string.IsNullOrEmpty(native.sourceCreator))preset.theme.sourceCreator=native.sourceCreator;
     }
     foreach(var entry in zip.Entries){
      if(entry.FullName==(native==null?"theme.json":"workspace.json")||(native!=null&&entry.FullName=="manifest.json")||entry.FullName.EndsWith("/"))continue;
      total+=entry.Length;if(entry.Length>24*1024*1024||total>160L*1024*1024)throw new Exception("Theme exceeds extraction size limit.");
      string[] segments=entry.FullName.Split('/');if(segments.Any(x=>x==".."||x=="."||x.Length==0||x.Contains("\\")||x.Contains(":"))||!IsImage(entry.FullName))throw new Exception("Unsafe or unsupported theme asset.");
      string target;
      if(segments[0]=="wall"&&(segments.Length==2||segments.Length==3)){target=Path.Combine(root,Path.Combine(segments));}
      else if(segments[0]=="icons"&&segments.Length==2){string name=Guid.NewGuid().ToString("N").Substring(0,8)+"-"+segments[1];target=Path.Combine(MediaAssets.IconDir,name);icons["Custom:"+segments[1]]="Custom:"+name;copiedIcons.Add(target);}
      else throw new Exception("Unknown theme asset path.");
      Directory.CreateDirectory(Path.GetDirectoryName(target));using(var input=entry.Open())using(var output=File.Create(target)){var buffer=new byte[8192];long written=0;int read;while((read=input.Read(buffer,0,buffer.Length))>0){written+=read;if(written>entry.Length||written>24*1024*1024)throw new Exception("Theme asset length mismatch.");output.Write(buffer,0,read);}}
     }
     var panels=new List<PanelStyle>{preset.global};panels.AddRange(preset.panels??new List<PanelStyle>());
     foreach(var panel in panels){if(panel==null)continue;if(panel.wallpaper!=null&&panel.wallpaper.StartsWith("pack:wall/")){var relative=panel.wallpaper.Substring(5);var full=Path.GetFullPath(Path.Combine(root,relative));panel.wallpaper=full.StartsWith(Path.GetFullPath(root)+Path.DirectorySeparatorChar,StringComparison.Ordinal)&& (File.Exists(full)||Directory.Exists(full))?full:"";}else if(string.IsNullOrEmpty(panel.wallpaper)||!panel.wallpaper.StartsWith("builtin:",StringComparison.Ordinal))panel.wallpaper="";
      if(panel.overlay!=null&&panel.overlay.StartsWith("pack:wall/")){var relative=panel.overlay.Substring(5);var full=Path.GetFullPath(Path.Combine(root,relative));panel.overlay=full.StartsWith(Path.GetFullPath(root)+Path.DirectorySeparatorChar,StringComparison.Ordinal)&& (File.Exists(full)||Directory.Exists(full))?full:"";}else if(string.IsNullOrEmpty(panel.overlay)||!panel.overlay.StartsWith("builtin:",StringComparison.Ordinal))panel.overlay="";
      if(panel.defaultIcon!=null&&icons.TryGetValue(panel.defaultIcon,out var newIcon))panel.defaultIcon=newIcon;
      if(panel.tabIcon!=null&&icons.TryGetValue(panel.tabIcon,out var newTabIcon))panel.tabIcon=newTabIcon;
      if(panel.effectIcon!=null&&icons.TryGetValue(panel.effectIcon,out var newEffectIcon))panel.effectIcon=newEffectIcon;
      if(panel.secondaryEffect?.icon!=null&&icons.TryGetValue(panel.secondaryEffect.icon,out var newSecondaryIcon))panel.secondaryEffect.icon=newSecondaryIcon;
     }
     foreach(var rule in preset.rules??new List<IconRule>()){if(rule!=null&&rule.icon!=null&&icons.TryGetValue(rule.icon,out var icon))rule.icon=icon;}
     // Keep every packaged icon available for future editing and re-export, even if not assigned.
     preset.theme.galleryIcons=icons.Values.Distinct().ToList();
     return preset;
    }
   }catch{if(Directory.Exists(root))Directory.Delete(root,true);foreach(var icon in copiedIcons)if(File.Exists(icon))File.Delete(icon);throw;}
  }
  internal static void SaveImported(WorkspacePreset preset){
   string name=preset.name;int n=2;
   while(Store.Data.presets.Any(x=>x!=null&&x.name==preset.name))preset.name=name+" ("+(n++)+")";
   Store.Data.presets.Add(preset);
  }
  internal static void Choose(){
   string path=EditorUtility.OpenFilePanel("Import Nevermore theme","",Extension);if(string.IsNullOrEmpty(path))return;
   try{var preset=Import(path);SaveImported(preset);Workspace.Apply(preset);EditorUtility.DisplayDialog("Nevermore", "Imported "+preset.name+".","OK");}
   catch(Exception e){EditorUtility.DisplayDialog("Theme import failed",e.Message,"OK");}
  }
  internal static void ChooseFolder(){
   var folder=EditorUtility.OpenFolderPanel("Import Nevermore theme collection","","");if(string.IsNullOrEmpty(folder))return;
   try{
    int count=0;WorkspacePreset last=null;var errors=new List<string>();
    foreach(var path in Directory.GetFiles(folder).Where(x=>Path.GetExtension(x).Equals("."+Extension,StringComparison.OrdinalIgnoreCase)).OrderBy(x=>x).Take(40)){
     try{last=Import(path);SaveImported(last);count++;}catch(Exception e){errors.Add(Path.GetFileName(path)+": "+e.Message);}
    }
    if(last!=null)Workspace.Apply(last);
    EditorUtility.DisplayDialog("Nevermore collection",count+" themes imported."+(errors.Count>0?"\n\n"+string.Join("\n",errors):""),"OK");
   }catch(Exception e){EditorUtility.DisplayDialog("Theme import failed",e.Message,"OK");}
  }
  internal static void ChooseExport(WorkspacePreset preset){
   string name=SafeName(preset.name);
   string file=EditorUtility.SaveFilePanel("Export Nevermore theme","",name,Extension);if(string.IsNullOrEmpty(file))return;
   try{Export(file,preset);EditorUtility.DisplayDialog("Nevermore","Theme exported to "+Path.GetFileName(file)+".","OK");}
   catch(Exception e){EditorUtility.DisplayDialog("Theme export failed",e.Message,"OK");}
  }
  static string SafeName(string name){var value=new string((name??"Theme").Select(c=>char.IsLetterOrDigit(c)||c=='-'||c=='_'||c==' '?c:'-').Take(90).ToArray()).Trim();return value.Length==0?"Nevermore Theme":value;}
  internal static void ExportSavedFolder(){
   string folder=EditorUtility.OpenFolderPanel("Export saved Nevermore themes","","");if(string.IsNullOrEmpty(folder))return;
   int count=0;var errors=new List<string>();
   foreach(var preset in Store.Data.presets.Where(x=>x!=null)){
    try{string name=SafeName(preset.name),file=Path.Combine(folder,name+"."+Extension);int n=2;while(File.Exists(file))file=Path.Combine(folder,name+" ("+(n++)+")."+Extension);Export(file,preset);count++;}
    catch(Exception e){errors.Add(preset.name+": "+e.Message);}
   }
   EditorUtility.DisplayDialog("Nevermore",count+" .nevermore files exported."+(errors.Count>0?"\n\n"+string.Join("\n",errors):""),"OK");
  }
 }
}

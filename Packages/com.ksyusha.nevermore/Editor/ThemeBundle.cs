using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using UnityEngine;
namespace Nevermore {
 internal static class ThemeBundle {
  internal static void Export(string path,WorkspacePreset original){
   var preset=JsonUtility.FromJson<WorkspacePreset>(JsonUtility.ToJson(original));var walls=new List<PanelStyle>{preset.global};walls.AddRange(preset.panels);var media=new Dictionary<string,string>();int num=0;
   using(var file=File.Create(path))using(var zip=new ZipArchive(file,ZipArchiveMode.Create)){
    foreach(var panel in walls){
     if(panel==null||string.IsNullOrEmpty(panel.wallpaper))continue;string source=panel.wallpaper;
     if(source.StartsWith("builtin:",StringComparison.Ordinal))continue;
     if(!Path.GetFullPath(source).StartsWith(Path.GetFullPath(MediaAssets.WallDir)+Path.DirectorySeparatorChar,StringComparison.Ordinal))throw new Exception("Wallpaper must be imported into Nevermore first.");
     if(!File.Exists(source)&&!Directory.Exists(source)){panel.wallpaper="";continue;}
     if(!media.TryGetValue(source,out string target)){
      target="wall/"+(++num);media[source]=target;
      if(Directory.Exists(source)){foreach(var image in Directory.GetFiles(source).Where(x=>IsImage(x)).Take(32))Copy(zip,image,target+"/"+Path.GetFileName(image));}
      else {target+=Path.GetExtension(source).ToLowerInvariant();media[source]=target;Copy(zip,source,target);}
     }
     panel.wallpaper="pack:"+target;
    }
    var icons=new HashSet<string>();foreach(var rule in preset.rules??new List<IconRule>())if(rule!=null&&rule.icon!=null&&rule.icon.StartsWith("Custom:"))icons.Add(rule.icon);
    foreach(var panel in walls)if(panel!=null){if(panel.defaultIcon!=null&&panel.defaultIcon.StartsWith("Custom:"))icons.Add(panel.defaultIcon);if(panel.tabIcon!=null&&panel.tabIcon.StartsWith("Custom:"))icons.Add(panel.tabIcon);if(panel.effectIcon!=null&&panel.effectIcon.StartsWith("Custom:"))icons.Add(panel.effectIcon);if(panel.secondaryEffect?.icon!=null&&panel.secondaryEffect.icon.StartsWith("Custom:"))icons.Add(panel.secondaryEffect.icon);}
    foreach(var icon in icons){string fileName=Path.GetFileName(icon.Substring(7));string local=Path.Combine(MediaAssets.IconDir,fileName);if(File.Exists(local))Copy(zip,local,"icons/"+fileName);}
    using(var writer=new StreamWriter(zip.CreateEntry("theme.json").Open()))writer.Write(JsonUtility.ToJson(preset,true));
   }
  }
  static bool IsImage(string p){var e=Path.GetExtension(p).ToLowerInvariant();return e==".jpg"||e==".jpeg"||e==".png"||e==".gif";}
  static void Copy(ZipArchive zip,string source,string path){if(new FileInfo(source).Length>24*1024*1024)throw new Exception("Theme artwork exceeds the per-file limit.");using(var entry=zip.CreateEntry(path).Open())using(var file=File.OpenRead(source))file.CopyTo(entry);}
  internal static WorkspacePreset Import(string path){
   var root=Path.Combine(MediaAssets.WallDir,"Theme-"+Guid.NewGuid().ToString("N").Substring(0,12));Directory.CreateDirectory(root);Directory.CreateDirectory(MediaAssets.IconDir);
   var icons=new Dictionary<string,string>();var copiedIcons=new List<string>();
   try{
    using(var file=File.OpenRead(path))using(var zip=new ZipArchive(file,ZipArchiveMode.Read)){
     if(zip.Entries.Count>150)throw new Exception("Theme contains too many files.");long total=0;var manifest=zip.GetEntry("theme.json");if(manifest==null||manifest.Length>1024*1024)throw new Exception("Missing or oversized theme manifest.");
     WorkspacePreset preset;using(var reader=new StreamReader(manifest.Open()))preset=JsonUtility.FromJson<WorkspacePreset>(reader.ReadToEnd());
     if(preset==null||preset.global==null)throw new Exception("Invalid theme preset.");
     foreach(var entry in zip.Entries){
      if(entry.FullName=="theme.json"||entry.FullName.EndsWith("/"))continue;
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
      if(panel.defaultIcon!=null&&icons.TryGetValue(panel.defaultIcon,out var newIcon))panel.defaultIcon=newIcon;
      if(panel.tabIcon!=null&&icons.TryGetValue(panel.tabIcon,out var newTabIcon))panel.tabIcon=newTabIcon;
      if(panel.effectIcon!=null&&icons.TryGetValue(panel.effectIcon,out var newEffectIcon))panel.effectIcon=newEffectIcon;
      if(panel.secondaryEffect?.icon!=null&&icons.TryGetValue(panel.secondaryEffect.icon,out var newSecondaryIcon))panel.secondaryEffect.icon=newSecondaryIcon;
     }
     foreach(var rule in preset.rules??new List<IconRule>()){if(rule!=null&&rule.icon!=null&&icons.TryGetValue(rule.icon,out var icon))rule.icon=icon;}
     return preset;
    }
   }catch{if(Directory.Exists(root))Directory.Delete(root,true);foreach(var icon in copiedIcons)if(File.Exists(icon))File.Delete(icon);throw;}
  }
 }
}

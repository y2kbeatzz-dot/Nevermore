"""Compile the real CMTheme importer with narrow stand-ins for Unity APIs.
Synthetic data only; no third-party theme artwork in the repository.
This checks import logic, not Unity JsonUtility or editor rendering.
"""
import os
from pathlib import Path
import subprocess
import tempfile
from xml.sax.saxutils import escape

editor = Path("Packages/com.ksyusha.nevermore/Editor").resolve()
major = int(subprocess.check_output(["dotnet", "--version"], text=True).split(".")[0])
program = r'''
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using Nevermore;
namespace UnityEngine {
 public struct Color { public string hex; public static Color white=>new Color{hex="#FFFFFF"}; }
 public static class ColorUtility { public static bool TryParseHtmlString(string s,out Color c){c=new Color{hex=s};return s!=null&&s.Length==7&&s[0]=='#';} }
 public static class Mathf {
  public static float Clamp(float x,float a,float b)=>Math.Clamp(x,a,b);
  public static int Clamp(int x,int a,int b)=>Math.Clamp(x,a,b);
  public static float Clamp01(float x)=>Clamp(x,0,1);
  public static float Max(float a,float b)=>Math.Max(a,b);
  public static int RoundToInt(float f)=>(int)Math.Round(f);
 }
 public static class JsonUtility {
  static readonly JsonSerializerOptions options=new JsonSerializerOptions{IncludeFields=true,TypeInfoResolver=new DefaultJsonTypeInfoResolver{Modifiers={ info=>{if(info.Kind==JsonTypeInfoKind.Object)info.CreateObject=()=>Activator.CreateInstance(info.Type,true);}}}};
  public static T FromJson<T>(string json)=>JsonSerializer.Deserialize<T>(json,options);
  public static string ToJson(object value,bool pretty=false)=>JsonSerializer.Serialize(value,value.GetType(),options);
 }
}
namespace UnityEditor {
 public static class EditorUtility {
  public static string OpenFilePanel(string a,string b,string c)=>"";
  public static string SaveFilePanel(string a,string b,string c,string d)=>"";
  public static string OpenFolderPanel(string a,string b,string c)=>"";
  public static bool DisplayDialog(string a,string b,string c)=>true;
 }
}
namespace Nevermore {
 using UnityEngine;
 public class Theme {
  public string sourceFormat,sourceName,sourceCreator;public List<string> galleryIcons=new List<string>();
  public string name,description,creator,icon,effect,background="#000000",panel="#111111",accent="#777777",text="#FFFFFF";
  public static string Hex(Color c)=>c.hex;
 }
 public class PanelStyle {
  public string panel,overlay,wallpaper,effect,defaultIcon,tabIcon,icon,header,button,search,inactiveTab,selection,activeTab,hover,border,separator,scrollbar,wallTint,fit,gradient="#000000",effectColor,effectIcon;
  public bool inherit,wallpaperEnabled,effectsEnabled,onlyAssignedIcons,tabIconOverride,wallFlipX,wallFlipY,wallFreeze,effectTintImage;
  public float wallOpacity,wallZoom,wallX,wallY,rotation,blur,wallSpeed,gradientOpacity,effectSpeed,effectSize,effectOpacity,effectDirection;
  public int density; public ParticleLayer secondaryEffect;
  public static PanelStyle FromTheme(Theme t)=>new PanelStyle();
  public PanelStyle Clone()=>(PanelStyle)MemberwiseClone();
 }
 public class ParticleLayer {public string effect,icon,color;public bool tintImage;public int density;public float speed,size,opacity,direction;}
 public class IconRule {public string category,typeName,folderName,icon;}
 public class WorkspacePreset {
  public string name,description,creator;public Theme theme;public PanelStyle global;
  public List<PanelStyle> panels=new List<PanelStyle>();public List<IconRule> rules=new List<IconRule>();
 }
 public static class MediaAssets {
  public static string WallDir=>Path.Combine(Program.Root,"wall");
  public static string IconDir=>Path.Combine(Program.Root,"icons");
 }
 public static class Workspace {public static void Apply(WorkspacePreset p){}}
 public static class Store {public static DataClass Data=new DataClass();public class DataClass{public List<WorkspacePreset> presets=new List<WorkspacePreset>();}}
}
public static class Program {
 public static string Root;
 static void Check(bool ok,string label){if(!ok)throw new Exception(label);}
 static void FileInZip(ZipArchive z,string name,byte[] bytes){using var s=z.CreateEntry(name).Open();s.Write(bytes);}
 static void Main(){
  Root=Path.Combine(Path.GetTempPath(),"nevermore-cm-test-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(Root);
  try{
   var path=Path.Combine(Root,"fixture.cmtheme");
   byte[] png=Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+/l9sAAAAASUVORK5CYII=");
   using(var zip=ZipFile.Open(path,ZipArchiveMode.Create)){
    using(var w=new StreamWriter(zip.CreateEntry("theme.json").Open()))w.Write(@"{""version"":1,""name"":""Fixture"",""author"":""Original"",""colors"":[{""key"":""bg"",""hex"":""#123456""}],""playGifs"":false,""useIcons"":true,""backgrounds"":[{""window"":""hierarchy"",""enabled"":true,""image"":""pictures/one.png"",""fit"":3,""size"":150,""flipX"":true,""effects"":[{""enabled"":true,""effect"":""hearts""},{""enabled"":true,""images"":[""particles/two.png""]}]},{""window"":""project"",""enabled"":true,""image"":""pictures/one.png"",""fit"":0}],""icons"":[{""key"":""Folder Icon"",""image"":""icons/one.png""},{""key"":""folder:materials"",""image"":""icons/one.png""},{""key"":""tab:vrchat"",""image"":""icons/one.png""},{""key"":""Animator Icon"",""image"":""icons/one.png""},{""key"":""tab:scene"",""image"":""icons/../bad.png""}]}");
    FileInZip(zip,"pictures/one.png",png);FileInZip(zip,"icons/one.png",png);FileInZip(zip,"particles/two.png",png);
   }
   var p=CmThemeImport.Import(path,out var report);
   Check(p.creator=="Original"&&p.theme.background=="#123456","creator/palette");
   var h=p.panels.Single(x=>x.panel=="Hierarchy");var project=p.panels.Single(x=>x.panel=="Project");
   Check(h.wallpaperEnabled&&File.Exists(h.wallpaper)&&h.wallpaper==project.wallpaper,"shared media dedup");
   Check(h.fit=="Tile"&&project.fit=="Fit"&&h.wallFlipX&&h.wallFreeze&&h.wallZoom==1.5f,"panel wallpaper controls");
   Check(h.effect=="Floating Hearts"&&h.secondaryEffect!=null&&h.secondaryEffect.icon.StartsWith("Custom:"),"custom particle layer");
   Check(p.rules.Any(r=>r.category=="Folder"&&r.folderName=="materials")&&p.rules.Any(r=>r.typeName=="Animator"),"icon rules");
   Check(p.panels.Single(x=>x.panel=="VRChat SDK").tabIconOverride,"VRChat tab");
   Check(!p.panels.Any(x=>x.panel=="Scene"),"unsafe reference not imported");
   Check(Directory.GetFiles(MediaAssets.IconDir).Length==2,"deduplicated icon + particle");
   Check(p.theme.sourceCreator=="Original"&&p.theme.sourceFormat=="CMTheme v1","source credit");
   string nativePath=Path.Combine(Root,"fixture.nevermore");
   h.overlay=h.wallpaper;
   ThemeBundle.Export(nativePath,p);
   using(var nativeZip=ZipFile.OpenRead(nativePath)){
    Check(nativeZip.GetEntry("manifest.json")!=null&&nativeZip.GetEntry("workspace.json")!=null&&nativeZip.GetEntry("theme.json")==null,"native package has own schema");
    using var read=new StreamReader(nativeZip.GetEntry("manifest.json").Open());using var head=JsonDocument.Parse(read.ReadToEnd());
    Check(head.RootElement.GetProperty("format").GetString()=="nevermore.theme"&&head.RootElement.GetProperty("version").GetInt32()==1,"format identifier");
   }
   var copy=ThemeBundle.Import(nativePath);
   Check(File.Exists(copy.panels.Single(x=>x.panel=="Hierarchy").overlay),"roundtrip second wallpaper");
   Check(copy.theme.sourceCreator=="Original"&&copy.theme.galleryIcons.Count==2,"roundtrip provenance and artwork");
   Check(File.Exists(copy.panels.Single(x=>x.panel=="Hierarchy").wallpaper),"roundtrip wallpaper");
   Check(copy.rules.Any(x=>x.folderName=="materials"&&x.icon.StartsWith("Custom:")),"roundtrip folder rule");
   Console.WriteLine("CMTheme import and native .nevermore round-trip, palette, panel mappings, particle layers, provenance, icon rules and unsafe path checks passed (Unity API stand-ins).");
  }finally{Directory.Delete(Root,true);}
 }
}
'''
with tempfile.TemporaryDirectory(prefix="nevermore-cm-") as tmp:
    root = Path(tmp)
    (root/"NuGet.Config").write_text('<configuration><packageSources><clear /></packageSources></configuration>')
    (root/"Program.cs").write_text(program)
    (root/"Check.csproj").write_text(f'''<Project Sdk="Microsoft.NET.Sdk">
<PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net{major}.0</TargetFramework><LangVersion>9.0</LangVersion><ImplicitUsings>disable</ImplicitUsings><Nullable>disable</Nullable></PropertyGroup>
<ItemGroup><Compile Include="{escape(str(editor / "CmThemeImport.cs"))}" Link="CmThemeImport.cs" /><Compile Include="{escape(str(editor / "ThemeBundle.cs"))}" Link="ThemeBundle.cs" /></ItemGroup></Project>''')
    subprocess.run(["dotnet","run","--project",str(root/"Check.csproj")],check=True,timeout=120,env=dict(os.environ,DOTNET_CLI_TELEMETRY_OPTOUT="1",DOTNET_NOLOGO="1"))

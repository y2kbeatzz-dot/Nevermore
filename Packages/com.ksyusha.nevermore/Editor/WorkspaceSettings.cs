using System;
using System.Collections.Generic;
using UnityEngine;
namespace Nevermore {
 [Serializable] internal class PanelStyle {
  public string panel="All Panels";
  public string overlay="",fontGuid="";
  public int textSize=0;
  public float glass=0,rounding=0;
  public bool boldLabels=false;
  public float overlayOpacity=.45f,edgeGlow=0,dimInactive=0;
  public bool parallax=false;
  public bool inherit=true, enabled=true, wallpaperEnabled=true, effectsEnabled=true;
  public string background="#100D16",header="#21172B",text="#EEDDF5",selection="#654E86",hover="#30213F",button="#2B2138",border="#584369",scrollbar="#51405E",search="#20192B",icon="#AA91CE",activeTab="#483359",inactiveTab="#21172B",accent="#AA91CE",separator="#37283F",gradient="#241934";
  public float opacity=1,gradientOpacity=0,wallOpacity=.45f,wallZoom=1,wallX=.5f,wallY=.5f,rotation=0,brightness=1,contrast=1,saturation=1,blur=0,wallSpeed=1,wallInterval=20,effectSpeed=1,effectSize=1,effectOpacity=.65f,effectDirection=0;
  public int density=18;
  public string wallpaper="",fit="Crop",wallTint="#FFFFFF",effect="None",effectColor="#AA91CE",defaultIcon="Black Rose";
  public bool wallRotate=false,tabIconOverride=false,wallFreeze=false,wallFlipX=false,wallFlipY=false,onlyAssignedIcons=false;
  public string effectIcon="";public bool effectTintImage=false;
  public ParticleLayer secondaryEffect;
  public float folderEmblemSize=.48f;
  public string folderDecoration="Decorated";
  // Missing/empty values in older preferences retain safe defaults.
  public string wallLayout="Per Panel", iconPlacement="Replace", tabIcon="Default", projectLabelMode="Auto", assetThumbnailMode="Keep Previews";
  public Color ColorOf(string value,Color fallback)=>Theme.Read(value,fallback);
  public static PanelStyle FromTheme(Theme t){
   Color panel=t.Panel,accent=t.Accent;
   return new PanelStyle{inherit=false,background=t.background,header=t.panel,text=t.text,selection=Theme.Hex(Color.Lerp(panel,accent,.54f)),hover=Theme.Hex(Color.Lerp(panel,accent,.24f)),button=Theme.Hex(Color.Lerp(panel,accent,.11f)),border=Theme.Hex(Color.Lerp(panel,accent,.35f)),scrollbar=Theme.Hex(Color.Lerp(panel,accent,.55f)),search=Theme.Hex(Color.Lerp(t.Background,panel,.55f)),icon=t.accent,activeTab=Theme.Hex(Color.Lerp(panel,accent,.32f)),inactiveTab=t.panel,accent=t.accent,separator=Theme.Hex(Color.Lerp(panel,accent,.18f)),gradient=t.panel,effectColor=t.accent,defaultIcon=t.icon,effect=t.effect,wallpaper="builtin:"+t.name,wallOpacity=.20f};
  }
  public PanelStyle Clone()=>JsonUtility.FromJson<PanelStyle>(JsonUtility.ToJson(this));
 }
 [Serializable] internal class ParticleLayer {
  public string effect="None",icon="",color="#FFFFFF";public bool tintImage=false;public int density=1;public float speed=1,size=1,opacity=.6f,direction=0;
 }
 [Serializable] internal class IconRule {
  public string category="",icon="Skull",color="",folderGuid="",folderName="",typeName="";
  public float size=16,opacity=1;public bool glow=false;
 }
 [Serializable] internal class WorkspacePreset {
  public string name="My workspace",description="",creator="Ksyusha (Ксюша)";
  public Theme theme=new Theme();
  public PanelStyle global=new PanelStyle();
  public List<PanelStyle> panels=new List<PanelStyle>();
  public List<IconRule> rules=new List<IconRule>();
 }
 internal static class Workspace {
  internal static readonly string[] Panels={"All Panels","Hierarchy","Inspector","Project","Console","Scene","Game Controls","Animator","Animation","Toolbar","Package Manager","VRChat SDK","Project folders"};
  internal static readonly string[] Effects={"None","Cherry Blossoms","Falling Crosses","Blood Drops","Ravens","Butterflies","Shooting Stars","Fog","Music Notes","Rain Splash","Snow","Rain","Floating Hearts","Rose Petals","Falling Skulls","Flying Bats","Floating Stars","Fireflies","Purple Embers","Smoke","Floating Feathers","Sparkles","Animated Gradient","RGB Lighting","Glowing Border","Cursor Trail"};
  internal static readonly string[] IconCategories={"Folder","Script","Material","Texture","Prefab","GameObject","Camera","Light","Audio","Animation","Shader","Scene","Avatar","World","Udon","PhysBone","Contact","Constraint","Particle","Component","Other"};
  internal static PanelStyle For(string name){
   var d=Store.Data;var custom=d.panels.Find(x=>x!=null&&x.panel==name);
   if(name=="Project folders"&&(custom==null||custom.inherit))return For("Project");
   return custom==null||custom.inherit?d.globalStyle:custom;
  }
  internal static string TabIconFor(string name){
   var custom=Store.Data.panels.Find(x=>x!=null&&x.panel==name);
   return custom!=null&&custom.tabIconOverride?custom.tabIcon:For(name).tabIcon;
  }
  internal static PanelStyle Editable(string name){
   var d=Store.Data;if(name=="All Panels")return d.globalStyle;
   var custom=d.panels.Find(x=>x!=null&&x.panel==name);
   if(custom==null){custom=d.globalStyle.Clone();custom.panel=name;custom.inherit=true;d.panels.Add(custom);}return custom;
  }
  internal static string WindowKind(Type type){
   if(type==typeof(RavenWindow))return "VRChat SDK";
   switch(type.Name){case "SceneHierarchyWindow":return "Hierarchy";case "InspectorWindow":case "PropertyEditor":return "Inspector";case "ProjectBrowser":return "Project";case "ConsoleWindow":return "Console";case "SceneView":return "Scene";case "GameView":return "Game Controls";case "AnimatorControllerTool":return "Animator";case "AnimationWindow":return "Animation";case "PackageManagerWindow":return "Package Manager";}
   var full=type.FullName??"";if((full.StartsWith("VRC.",StringComparison.Ordinal)||full.StartsWith("VRCSDK",StringComparison.OrdinalIgnoreCase)||full.StartsWith("VRChat",StringComparison.OrdinalIgnoreCase)||((type.Assembly.GetName().Name??"").IndexOf("VRCSDK",StringComparison.OrdinalIgnoreCase)>=0)||type.Name.IndexOf("VRCSdkControlPanel",StringComparison.OrdinalIgnoreCase)>=0)&&typeof(UnityEditor.EditorWindow).IsAssignableFrom(type))return "VRChat SDK";return null;
  }
  internal static void ApplyTheme(Theme theme){Store.Data.theme=theme.Clone();Store.Data.globalStyle=PanelStyle.FromTheme(theme);Store.Data.workspaceStyling=true;Store.Data.enabled=true;Store.Save();}
  internal static WorkspacePreset Capture(string name,string description,string creator){
   var d=Store.Data;return JsonUtility.FromJson<WorkspacePreset>(JsonUtility.ToJson(new WorkspacePreset{name=name,description=description,creator=creator,theme=d.theme,global=d.globalStyle,panels=d.panels,rules=d.iconRules}));
  }
  internal static void Apply(WorkspacePreset original){
   if(original==null||original.global==null)return;var p=JsonUtility.FromJson<WorkspacePreset>(JsonUtility.ToJson(original));var d=Store.Data;d.theme=p.theme??new Theme();d.globalStyle=p.global;d.panels=p.panels??new List<PanelStyle>();d.iconRules=p.rules??new List<IconRule>();d.workspaceStyling=true;d.enabled=true;Store.Save();
  }
 }
}

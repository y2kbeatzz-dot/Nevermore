using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
namespace Nevermore {
 [Serializable] internal class Mark {
  public string id="",icon="Skull",note="",color="";
  public bool favorite; public float size=16,opacity=1;public bool glow=false;
 }
 [Serializable] internal class Preferences {
  public bool enabled=true, hierarchy=true, project=true, nativeSkin=false, uiToolkitSkin=false;
  public bool missingScripts=true, lowMemory=false;
  public int schema=2, animationFPS=12;
  public bool workspaceStyling=true, scopedIMGUI=true, reducedMotion=false, pauseInactive=true, pausePlay=true;
  public PanelStyle globalStyle=PanelStyle.FromTheme(new Theme());
  public List<PanelStyle> panels=new List<PanelStyle>();
  public List<IconRule> iconRules=new List<IconRule>();
  public List<WorkspacePreset> presets=new List<WorkspacePreset>();
  public List<string> favoriteIcons=new List<string>();
  public string wallpaper="",wallFit="Crop";
  public float wallpaperOpacity=.24f, wallpaperZoom=1f,wallX=.5f,wallY=.5f;
  public Theme theme=new Theme();
  public List<Theme> customs=new List<Theme>();
  public List<Mark> marks=new List<Mark>();
 }
 [InitializeOnLoad] internal static class Store {
  internal static readonly string Root=Path.GetFullPath("Library/Nevermore");
  internal static readonly string PathName=Path.Combine(Root,"preferences.json");
  internal static readonly string SafeModePath=Path.Combine(Root,"SAFE_MODE");
  internal static Preferences Data {get;private set;}
  internal static event Action Changed;
  static double saveAt;static bool dirty;
  static Store(){ Load();EditorApplication.update+=Flush;AssemblyReloadEvents.beforeAssemblyReload+=PersistPending;EditorApplication.quitting+=PersistPending; }
  static void Flush(){if(dirty&&EditorApplication.timeSinceStartup>=saveAt)PersistPending();}
  static void PersistPending(){if(dirty){dirty=false;Write();}}
  internal static void Live(){dirty=true;saveAt=EditorApplication.timeSinceStartup+.45;Changed?.Invoke();EditorApplication.RepaintHierarchyWindow();EditorApplication.RepaintProjectWindow();}
  static void Load(){
   try{
    string json=File.Exists(PathName)?File.ReadAllText(PathName):null;Data=json!=null?JsonUtility.FromJson<Preferences>(json):new Preferences();
    if(Data==null)Data=new Preferences();
    if(Data.theme==null)Data.theme=new Theme();
    if(Data.customs==null)Data.customs=new List<Theme>();
    if(Data.marks==null)Data.marks=new List<Mark>();
    if(Data.schema<2||(json!=null&&!json.Contains("\"schema\""))){Data.schema=2;Data.workspaceStyling=Data.enabled;Data.scopedIMGUI=true;Data.nativeSkin=false;Data.uiToolkitSkin=false;Data.globalStyle=PanelStyle.FromTheme(Data.theme);Data.animationFPS=12;foreach(var mark in Data.marks){mark.size=16;mark.opacity=1;}}
    if(Data.globalStyle==null)Data.globalStyle=PanelStyle.FromTheme(Data.theme);
    if(File.Exists(SafeModePath)){Data.enabled=false;Data.workspaceStyling=false;}
    if(Data.panels==null)Data.panels=new List<PanelStyle>();if(Data.iconRules==null)Data.iconRules=new List<IconRule>();if(Data.presets==null)Data.presets=new List<WorkspacePreset>();if(Data.favoriteIcons==null)Data.favoriteIcons=new List<string>();
   }catch(Exception e){Debug.LogWarning("Nevermore preferences could not be read: "+e.Message);Data=new Preferences{enabled=false};}
  }
  internal static void Save(){dirty=false;Write();Changed?.Invoke();EditorApplication.RepaintHierarchyWindow();EditorApplication.RepaintProjectWindow();}
  static void Write(){
   try{Directory.CreateDirectory(Root);var temp=PathName+".tmp"; File.WriteAllText(temp,JsonUtility.ToJson(Data,true)); if(File.Exists(PathName))File.Copy(PathName,PathName+".bak",true);File.Copy(temp,PathName,true);File.Delete(temp);}
   catch(Exception e){Debug.LogWarning("Nevermore could not save preferences: "+e.Message);}
  }
  internal static void Restore(){ Data=new Preferences{enabled=false};Save(); }
  internal static bool Recover(){
   try{if(!File.Exists(PathName+".bak"))return false;File.Copy(PathName+".bak",PathName,true);Load();Data.nativeSkin=false;Data.uiToolkitSkin=false;Data.workspaceStyling=false;Save();return true;}catch(Exception e){Debug.LogWarning(e.Message);return false;}
  }
  internal static string ObjectKey(UnityEngine.Object obj){
   if(!obj)return "";
   if(EditorUtility.IsPersistent(obj)){var guid=AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(obj));return string.IsNullOrEmpty(guid)?"":"asset:"+guid;}
   if(obj is GameObject go && string.IsNullOrEmpty(go.scene.path))return "";
   var global=GlobalObjectId.GetGlobalObjectIdSlow(obj);
   return global.targetObjectId==0?"":"scene:"+global.ToString();
  }
  internal static Mark Find(string id)=>string.IsNullOrEmpty(id)?null:Data.marks.Find(x=>x.id==id);
  internal static void SetMark(Mark mark){
   if(string.IsNullOrEmpty(mark.id))return;
   Data.marks.RemoveAll(x=>x.id==mark.id);Data.marks.Add(mark);Save();
  }
 }
}

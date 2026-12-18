using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
namespace Nevermore {
 [Serializable] internal class Mark {
  public string id="",icon="Skull",note="",color="";
  public bool favorite;
 }
 [Serializable] internal class Preferences {
  public bool enabled=true, hierarchy=true, project=true, nativeSkin=false, uiToolkitSkin=false;
  public bool missingScripts=true, lowMemory=false;
  public string wallpaper="",wallFit="Crop";
  public float wallpaperOpacity=.24f, wallpaperZoom=1f,wallX=.5f,wallY=.5f;
  public Theme theme=new Theme();
  public List<Theme> customs=new List<Theme>();
  public List<Mark> marks=new List<Mark>();
 }
 [InitializeOnLoad] internal static class Store {
  internal static readonly string Root=Path.GetFullPath("Library/Nevermore");
  internal static readonly string PathName=Path.Combine(Root,"preferences.json");
  internal static Preferences Data {get;private set;}
  internal static event Action Changed;
  static Store(){ Load(); }
  static void Load(){
   try{
    Data=File.Exists(PathName)?JsonUtility.FromJson<Preferences>(File.ReadAllText(PathName)):new Preferences();
    if(Data==null)Data=new Preferences();
    if(Data.theme==null)Data.theme=new Theme();
    if(Data.customs==null)Data.customs=new List<Theme>();
    if(Data.marks==null)Data.marks=new List<Mark>();
   }catch(Exception e){Debug.LogWarning("Nevermore preferences could not be read: "+e.Message);Data=new Preferences{enabled=false};}
  }
  internal static void Save(){
   try{Directory.CreateDirectory(Root);var temp=PathName+".tmp"; File.WriteAllText(temp,JsonUtility.ToJson(Data,true)); if(File.Exists(PathName))File.Copy(PathName,PathName+".bak",true);File.Copy(temp,PathName,true);File.Delete(temp);}
   catch(Exception e){Debug.LogWarning("Nevermore could not save preferences: "+e.Message);}
   Changed?.Invoke(); EditorApplication.RepaintHierarchyWindow();EditorApplication.RepaintProjectWindow();
  }
  internal static void Restore(){ Data=new Preferences{enabled=false};Save(); }
  internal static bool Recover(){
   try{if(!File.Exists(PathName+".bak"))return false;File.Copy(PathName+".bak",PathName,true);Load();Data.nativeSkin=false;Data.uiToolkitSkin=false;Save();return true;}catch(Exception e){Debug.LogWarning(e.Message);return false;}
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

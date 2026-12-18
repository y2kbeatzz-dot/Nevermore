using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
namespace Nevermore {
 [InitializeOnLoad] internal static class EditorStyling {
  sealed class Snapshot {
   public GUIStyleState state;public Color text;public Texture2D background;
   public Snapshot(GUIStyleState s){state=s;text=s.textColor;background=s.background;}
   public void Restore(){state.textColor=text;state.background=background;}
  }
  static readonly List<Snapshot> Saved=new List<Snapshot>();
  static readonly List<Texture2D> Textures=new List<Texture2D>();
  static readonly HashSet<GUIStyleState> Seen=new HashSet<GUIStyleState>();
  static readonly Dictionary<int,string> Objects=new Dictionary<int,string>();
  static readonly Dictionary<string,string> AssetMotifs=new Dictionary<string,string>();
  static readonly HashSet<int> Missing=new HashSet<int>();
  static EditorStyling(){
   EditorApplication.hierarchyWindowItemOnGUI+=Hierarchy;
   EditorApplication.projectWindowItemOnGUI+=Project;
   EditorApplication.hierarchyChanged+=Rebuild;
   EditorApplication.projectChanged+=()=>AssetMotifs.Clear();
   Store.Changed+=Refresh;
   AssemblyReloadEvents.beforeAssemblyReload+=RestoreSkin;
   EditorApplication.quitting+=RestoreSkin;
   EditorApplication.delayCall+=Refresh;
  }
  static void Rebuild(){
   Objects.Clear(); Missing.Clear();
   foreach(var mark in Store.Data.marks){
    if(!mark.id.StartsWith("scene:"))continue;
    if(GlobalObjectId.TryParse(mark.id.Substring(6),out var id)){
     var obj=GlobalObjectId.GlobalObjectIdentifierToObjectSlow(id);
     if(obj)Objects[obj.GetInstanceID()]=mark.id;
    }
   }
   if(Store.Data.enabled&&Store.Data.missingScripts&&!Store.Data.lowMemory){
    foreach(var go in Resources.FindObjectsOfTypeAll<GameObject>()){
     if(!go||!go.scene.IsValid()||!go.scene.isLoaded||EditorUtility.IsPersistent(go))continue;
     if(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(go)>0)Missing.Add(go.GetInstanceID());
    }
   }
  }
  static void Refresh(){
   RestoreSkin();IconArt.Clear();Rebuild();
   if(Store.Data.enabled&&Store.Data.nativeSkin) {
    try{ApplySkin();}catch(Exception e){RestoreSkin();Debug.LogWarning("Nevermore experimental skin disabled: "+e.Message);}
   }
   UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
  }
  static Texture2D Solid(Color color){
   var t=new Texture2D(1,1){hideFlags=HideFlags.HideAndDontSave};t.SetPixel(0,0,color);t.Apply();Textures.Add(t);return t;
  }
  static void ApplySkin(){
   Theme theme=Store.Data.theme;
   var panel=Solid(theme.Panel);var hover=Solid(Color.Lerp(theme.Panel,theme.Accent,.24f));var active=Solid(Color.Lerp(theme.Panel,theme.Accent,.43f));
   foreach(var skinType in new[]{EditorSkin.Inspector,EditorSkin.Scene}){
    GUISkin skin=EditorGUIUtility.GetBuiltinSkin(skinType);if(!skin)continue;
    TintStyle(skin.label,theme,null,null,null);TintStyle(skin.button,theme,panel,hover,active);
    TintStyle(skin.box,theme,null,null,null);TintStyle(skin.toggle,theme,null,null,null);
    TintStyle(skin.textField,theme,panel,hover,active);
    foreach(string name in new[]{"ToolbarButton","ToolbarDropDown","ToolbarPopup","miniButton","miniButtonLeft","miniButtonMid","miniButtonRight","Button","TE NodeBox","IN TitleText","BoldLabel","Label","Foldout","WhiteLabel","PR Label","PR DisabledLabel"}){
     var s=skin.FindStyle(name);if(s==null)continue;
     bool button=name.IndexOf("button",StringComparison.OrdinalIgnoreCase)>=0||name.StartsWith("Toolbar");
     TintStyle(s,theme,button?panel:null,button?hover:null,button?active:null);
    }
   }
  }
  static void TintStyle(GUIStyle style,Theme theme,Texture2D normal,Texture2D hover,Texture2D active){
   if(style==null)return;
   Set(style.normal,theme.Text,normal);Set(style.hover,theme.Text,hover);Set(style.active,theme.Text,active);Set(style.focused,theme.Text,active);
   Set(style.onNormal,theme.Text,active);Set(style.onHover,theme.Text,hover);Set(style.onActive,theme.Text,active);Set(style.onFocused,theme.Text,active);
  }
  static void Set(GUIStyleState state,Color text,Texture2D bg){
   if(state==null||!Seen.Add(state))return;
   Saved.Add(new Snapshot(state));state.textColor=text;if(bg)state.background=bg;
  }
  internal static void RestoreSkin(){
   for(int i=Saved.Count-1;i>=0;i--)Saved[i].Restore();Saved.Clear();Seen.Clear();
   foreach(var t in Textures)if(t)UnityEngine.Object.DestroyImmediate(t);Textures.Clear();
  }
  static void Hierarchy(int instanceId,Rect rect){
   var prefs=Store.Data;if(!prefs.enabled||!prefs.hierarchy||Event.current.type!=EventType.Repaint)return;
   Objects.TryGetValue(instanceId,out string id);var mark=Store.Find(id);
   bool missing=Missing.Contains(instanceId);if(mark==null&&!missing)return;
   var color=mark==null?new Color(1,.56f,.45f):Theme.Read(mark.color,prefs.theme.Accent);
   EditorGUI.DrawRect(new Rect(rect.x,rect.y+2,2,Mathf.Max(0,rect.height-4)),color);
   float right=rect.xMax-2;
   if(missing){right-=17;DrawBadge(new Rect(right,rect.y,16,rect.height),"Warning",new Color(1,.55f,.38f),"Missing script");}
   if(mark!=null){right-=17;DrawBadge(new Rect(right,rect.y,16,rect.height),mark.icon,color,mark.note);
    if(mark.favorite){right-=17;DrawBadge(new Rect(right,rect.y,16,rect.height),"Star",new Color(1,.82f,.42f),mark.note);}
   }
  }
  static void Project(string guid,Rect rect){
   var prefs=Store.Data;if(!prefs.enabled||!prefs.project||Event.current.type!=EventType.Repaint)return;
   var mark=Store.Find("asset:"+guid);
   if(!AssetMotifs.TryGetValue(guid,out string motif)){
    string path=AssetDatabase.GUIDToAssetPath(guid); if(string.IsNullOrEmpty(path))return;
    motif=AssetDatabase.IsValidFolder(path)?"Folder":Classify(System.IO.Path.GetExtension(path).ToLowerInvariant());AssetMotifs[guid]=motif;
   }
   if(mark!=null)motif=mark.icon;
   float size=rect.height>22?18:Mathf.Min(16,rect.height);
   var target=new Rect(rect.xMax-size-2,rect.height>22?rect.y+1:rect.y,size,size);
   DrawBadge(target,motif,mark==null?prefs.theme.Accent:Theme.Read(mark.color,prefs.theme.Accent),mark?.note??motif);
  }
  static string Classify(string ext){
   switch(ext){case ".cs":case ".asmdef":return "Script";case ".prefab":return "Prefab";case ".unity":return "Scene";case ".mat":case ".shader":case ".shadergraph":return "Material";case ".mp3":case ".wav":case ".ogg":return "Audio";case ".png":case ".jpg":case ".jpeg":case ".tga":case ".psd":case ".exr":return "Texture";case ".anim":case ".controller":return "Animation";case ".fbx":case ".obj":case ".blend":return "Prefab";default:return "Component";}
  }
  static void DrawBadge(Rect rect,string motif,Color color,string tip){
   if(rect.width<=0||rect.height<=0)return;
   var bg=Store.Data.theme.Background;bg.a=.91f;EditorGUI.DrawRect(rect,bg);
   GUI.DrawTexture(rect,IconArt.Get(motif,color),ScaleMode.ScaleToFit,true);
   GUI.Label(rect,new GUIContent("",tip??""));
  }
 }
 internal static class Commands {
  [MenuItem("Tools/Nevermore/Theme Studio",false,0)] static void Open()=>Studio.Open();
  [MenuItem("Tools/Nevermore/Quick Theme/Black Rose",false,20)] static void Rose()=>Choose(1);
  [MenuItem("Tools/Nevermore/Quick Theme/Blood Moon",false,21)] static void Blood()=>Choose(2);
  [MenuItem("Tools/Nevermore/Quick Theme/Emo Heartbreak",false,22)] static void Emo()=>Choose(3);
  [MenuItem("Tools/Nevermore/Quick Theme/Pastel Goth",false,23)] static void Pastel()=>Choose(18);
  [MenuItem("Tools/Nevermore/Quick Theme/Russian Winter",false,24)] static void Winter()=>Choose(5);
  [MenuItem("Tools/Nevermore/Quick Theme/OLED Black",false,25)] static void Oled()=>Choose(26);
  static void Choose(int index){Store.Data.theme=Themes.All[index].Clone();Store.Data.enabled=true;Store.Save();}
  [MenuItem("Tools/Nevermore/Emergency Disable Styling",false,100)] static void Disable(){Store.Data.enabled=false;Store.Data.nativeSkin=false;Store.Data.uiToolkitSkin=false;Store.Save();EditorStyling.RestoreSkin();}
  [MenuItem("Tools/Nevermore/Mark Selected Object",false,40)] static void Mark()=>Studio.OpenMarks();
  [MenuItem("GameObject/Nevermore/Mark in Theme Studio",false,49)] static void MarkGameObject()=>Studio.OpenMarks();
  [MenuItem("Assets/Nevermore/Mark in Theme Studio",false,49)] static void MarkAsset()=>Studio.OpenMarks();
 }
}

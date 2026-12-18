using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEditor.IMGUI.Controls;
using UnityEngine;

namespace Nevermore {
 // In-memory editor presentation only. Never calls SetIconForObject or alters asset/scene metadata.
 [InitializeOnLoad] internal static class NativeIcons {
  const BindingFlags Flags=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Static;
  static readonly Dictionary<TreeViewItem,RowBinding> Rows=new Dictionary<TreeViewItem,RowBinding>();
  static readonly Dictionary<EditorWindow,TabBinding> Tabs=new Dictionary<EditorWindow,TabBinding>();
  static readonly HashSet<TreeViewItem> SeenRows=new HashSet<TreeViewItem>();
  static readonly HashSet<EditorWindow> SeenTabs=new HashSet<EditorWindow>();
  static readonly HashSet<string> Selected=new HashSet<string>();
  static readonly List<KeyValuePair<EventInfo,Delegate>> Hooks=new List<KeyValuePair<EventInfo,Delegate>>();
  static double next; static bool attempted,drawErrorReported;
  internal static string Details=>"Native hierarchy icons: "+Rows.Count+" • Tab icons: "+Tabs.Count+" • Project original-slot draw hooks: "+Hooks.Count+"/2";
  static NativeIcons(){
   EditorApplication.update+=Tick;
   Store.Changed+=Restore;
   Selection.selectionChanged+=UpdateSelection;
   AssemblyReloadEvents.beforeAssemblyReload+=Cleanup;
   EditorApplication.quitting+=Cleanup;
  }
  static bool Active=>UiToolkitStyling.Compatible&&Store.Data.enabled&&!BuildPipeline.isBuildingPlayer&&(!Store.Data.pausePlay||!EditorApplication.isPlayingOrWillChangePlaymode);
  static object Member(object instance,string name){
   if(instance==null)return null;
   for(Type t=instance.GetType();t!=null;t=t.BaseType){
    var field=t.GetField(name,Flags|BindingFlags.DeclaredOnly);if(field!=null)return field.GetValue(instance);
    var prop=t.GetProperty(name,Flags|BindingFlags.DeclaredOnly);if(prop!=null&&prop.GetIndexParameters().Length==0)return prop.GetValue(instance,null);
   }return null;
  }
  static MethodInfo Method(object instance,string name){
   if(instance==null)return null;
   for(Type t=instance.GetType();t!=null;t=t.BaseType){var m=t.GetMethod(name,Flags|BindingFlags.DeclaredOnly);if(m!=null)return m;}
   return null;
  }
  static void UpdateSelection(){Selected.Clear();foreach(string guid in Selection.assetGUIDs)Selected.Add(guid);}
  static void Hook(string typeName,string methodName){
   try{
    var t=typeof(EditorWindow).Assembly.GetType(typeName);
    var evt=t?.GetEvent("postAssetIconDrawCallback",Flags);
    var method=typeof(NativeIcons).GetMethod(methodName,Flags);
    var add=evt?.GetAddMethod(true);if(add==null||method==null)return;
    var handler=Delegate.CreateDelegate(evt.EventHandlerType,method);
    add.Invoke(null,new object[]{handler});Hooks.Add(new KeyValuePair<EventInfo,Delegate>(evt,handler));
   }catch(Exception ex){Debug.LogWarning("Nevermore Project icon hook: "+ex.Message);}
  }
  static void EnsureHooks(){
   if(attempted)return;attempted=true;UpdateSelection();
   Hook("UnityEditor.AssetsTreeViewGUI","ProjectTreeIcon");
   Hook("UnityEditor.ObjectListArea","ProjectGridIcon");
  }
  static void Tick(){
   if(!Active){if(Rows.Count+Tabs.Count>0)Restore();return;}
   double now=EditorApplication.timeSinceStartup;if(now<next)return;next=now+.45;
   EnsureHooks();SeenRows.Clear();SeenTabs.Clear();
   foreach(var w in Resources.FindObjectsOfTypeAll<EditorWindow>()){
    if(!w)continue;string kind=Workspace.WindowKind(w.GetType());if(kind==null)continue;
    var p=Workspace.For(kind);if(p==null||!p.enabled)continue;
    try{
     BindTab(w,kind,p);
     if(kind=="Hierarchy"&&Store.Data.hierarchy&&p.iconPlacement!="Badges"&&p.iconPlacement!="Off"){
      var host=Member(w,"m_Parent");
      if(host!=null&&ReferenceEquals(Member(host,"actualView"),w))BindHierarchy(w);
     }
    }catch(Exception){/* A private editor surface can change; leave it native. */}
   }
   bool changed=false;
   foreach(var row in new List<TreeViewItem>(Rows.Keys))if(!SeenRows.Contains(row)){Rows[row].Restore();Rows.Remove(row);changed=true;}
   foreach(var w in new List<EditorWindow>(Tabs.Keys))if(!SeenTabs.Contains(w)){Tabs[w].Restore();Tabs.Remove(w);changed=true;}
   if(changed)UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
  }
  static string TabDefault(string kind){
   switch(kind){case "Hierarchy":return "Skull";case "Inspector":return "Crystal";case "Project":return "Black Rose";case "Console":return "Coffin";case "Scene":return "Crescent Moon";case "Game Controls":return "Broken Heart";case "Animator":return "Butterfly";case "Animation":return "Star";case "VRChat SDK":return "Bat";case "Package Manager":return "Gothic Bow";default:return "Ornament";}
  }
  static void BindTab(EditorWindow w,string kind,PanelStyle p){
   string configured=Workspace.TabIconFor(kind);if(configured=="Unity")return;
   string motif=string.IsNullOrEmpty(configured)||configured=="Default"?TabDefault(kind):configured;
   var texture=IconArt.Get(motif,Theme.Read(p.icon,Color.white));if(!texture)return;
   var current=w.titleContent;if(current==null)return;
   if(!Tabs.TryGetValue(w,out var saved)||current.image!=saved.Applied){
    saved=new TabBinding(w,current.image);Tabs[w]=saved;
   }
   SeenTabs.Add(w);
   if(current.image!=texture){
    w.titleContent=new GUIContent(current){image=texture};saved.Applied=texture;w.Repaint();
   }else saved.Applied=texture;
  }
  static void BindHierarchy(EditorWindow w){
   var tree=Member(Member(w,"m_SceneHierarchy"),"m_TreeView");
   var data=Member(tree,"data");var gui=Member(tree,"gui");
   var list=Method(data,"GetRows")?.Invoke(data,null) as IList;
   if(list==null||list.Count==0)return;
   int first=0,last=Math.Min(list.Count-1,255);
   try{
    var visible=Method(gui,"GetFirstAndLastRowVisible");
    if(visible!=null){
     object[] args={0,0};visible.Invoke(gui,args);
     int a=(int)args[0],b=(int)args[1];
     if(a>=0&&b>=a){first=Mathf.Clamp(a-8,0,list.Count-1);last=Mathf.Clamp(b+8,first,Math.Min(list.Count-1,first+511));}
    }
   }catch{}
   bool changed=false;
   for(int i=first;i<=last;i++){
    if(!(list[i] is TreeViewItem item))continue;
    if(Member(item,"lazyInitializationDone") is bool ready&&!ready)continue;
    bool scene=Member(item,"isSceneHeader") is bool header&&header;
    var texture=EditorStyling.HierarchyTexture(item.id,scene);if(!texture)continue;
    if(!Rows.TryGetValue(item,out var saved)||item.icon!=saved.Applied){
     if(saved!=null)saved.Restore();saved=new RowBinding(item);Rows[item]=saved;
    }
    SeenRows.Add(item);
    if(item.icon!=texture||saved.Selected!=texture){saved.Apply(texture);changed=true;}
   }
   if(changed)w.Repaint();
  }
  // Project callbacks run AFTER Unity paints its native icon.
  // Folders deliberately keep the native shell and its open/closed/empty state.
  // Non-folder assets retain the existing optional original-slot replacement.
  static void ProjectTreeIcon(Rect rect,string guid){DrawProjectIcon(rect,guid,true,false);}
  static void ProjectGridIcon(Rect rect,string guid,bool listMode){DrawProjectIcon(rect,guid,listMode,!listMode);}
  static void DrawProjectIcon(Rect rect,string guid,bool small,bool grid){
   if(!Active||Event.current==null||Event.current.type!=EventType.Repaint||rect.width<2||rect.height<2)return;
   var old=GUI.color;
   try{
    var texture=EditorStyling.ProjectTexture(guid,grid,out bool folder);if(!texture)return;
    var p=Workspace.For("Project");
    float side=small?Mathf.Min(16,Mathf.Min(rect.width,rect.height)):Mathf.Min(rect.width,rect.height);
    var slot=new Rect(rect.center.x-side/2,rect.center.y-side/2,side,side);
    // No full-slot background/cover for folders: the chosen symbol belongs on the front.
    if(folder){DrawFolderEmblem(slot,texture,p);return;}
    var fill=Theme.Read(Selected.Contains(guid)?p.selection:p.background,Color.black);fill.a=1;
    GUI.color=Color.white;
    EditorGUI.DrawRect(slot,fill);
    var icon=slot;if(!small){float inset=Mathf.Clamp(side*.07f,1,5);icon=new Rect(slot.x+inset,slot.y+inset,slot.width-inset*2,slot.height-inset*2);}
    GUI.DrawTexture(icon,texture,ScaleMode.ScaleToFit,true);
   }catch(Exception ex){
    if(ex.GetType().Name=="ExitGUIException")throw;
    if(!drawErrorReported){drawErrorReported=true;Debug.LogWarning("Nevermore Project icon drawing skipped: "+ex.Message);}
   }finally{GUI.color=old;}
  }
  static void DrawFolderEmblem(Rect slot,Texture2D motif,PanelStyle p){
   float fraction=Mathf.Clamp(p.folderEmblemSize>0?p.folderEmblemSize:.48f,.32f,.62f);
   float size=slot.width*fraction;
   // Centre on the folder's front, below the tab, in both grid and 16pt tree/list slots.
   var emblem=new Rect(slot.center.x-size/2,slot.y+slot.height*.59f-size/2,size,size);
   float outline=Mathf.Clamp(slot.width*.018f,.5f,1.8f);
   var shadow=new Rect(emblem.x-outline,emblem.y-outline,emblem.width+outline*2,emblem.height+outline*2);
   // A thin contrasting silhouette keeps pale accent motifs legible on a light Unity folder.
   GUI.color=new Color(0,0,0,.85f);
   GUI.DrawTexture(shadow,motif,ScaleMode.ScaleToFit,true);
   GUI.color=Color.white;
   GUI.DrawTexture(emblem,motif,ScaleMode.ScaleToFit,true);
  }
  internal static void Restore(){
   bool changed=Rows.Count+Tabs.Count>0;
   foreach(var binding in Rows.Values)binding.Restore();Rows.Clear();
   foreach(var binding in Tabs.Values)binding.Restore();Tabs.Clear();
   SeenRows.Clear();SeenTabs.Clear();next=0;
   if(changed)UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
  }
  static void Cleanup(){
   Restore();foreach(var pair in Hooks)try{pair.Key.GetRemoveMethod(true)?.Invoke(null,new object[]{pair.Value});}catch{}
   Hooks.Clear();attempted=false;
  }
  sealed class RowBinding {
   readonly TreeViewItem item;readonly Texture2D original,originalSelected;readonly PropertyInfo selectedProperty;
   internal Texture2D Applied;
   internal Texture2D Selected{get {try{return selectedProperty?.GetValue(item,null) as Texture2D;}catch{return null;}}}
   internal RowBinding(TreeViewItem item){
    this.item=item;original=item.icon;
    selectedProperty=item.GetType().GetProperty("selectedIcon",Flags);
    originalSelected=Selected;
   }
   internal void Apply(Texture2D tex){item.icon=tex;Applied=tex;try{if(selectedProperty?.CanWrite==true)selectedProperty.SetValue(item,tex,null);}catch{}}
   internal void Restore(){
    try{if(item.icon==Applied)item.icon=original;}catch{}
    try{if(selectedProperty?.CanWrite==true&&Selected==Applied)selectedProperty.SetValue(item,originalSelected,null);}catch{}
   }
  }
  sealed class TabBinding {
   readonly EditorWindow w;readonly Texture original;
   internal Texture Applied;
   internal TabBinding(EditorWindow window,Texture original){w=window;this.original=original;}
   internal void Restore(){try{if(w&&w.titleContent!=null&&w.titleContent.image==Applied)w.titleContent=new GUIContent(w.titleContent){image=original};}catch{}}
  }
 }
}

using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;
namespace Nevermore {
 // Opt-in adapter for editor windows' public retained-mode visual trees.
 // No reflection, internal API patching, SDK modification, or OS menu replacement.
 [InitializeOnLoad] internal static class UiToolkitStyling {
  sealed class Snapshot {
   internal readonly VisualElement Element;
   readonly StyleColor background,color,border;
   internal Snapshot(VisualElement e){Element=e;background=e.style.backgroundColor;color=e.style.color;border=e.style.borderBottomColor;}
   internal void Restore(){Element.style.backgroundColor=background;Element.style.color=color;Element.style.borderBottomColor=border;}
  }
  static readonly Dictionary<VisualElement,Snapshot> Saved=new Dictionary<VisualElement,Snapshot>();
  static readonly HashSet<string> Windows=new HashSet<string>{
   "InspectorWindow","ProjectBrowser","SceneHierarchyWindow","ConsoleWindow","SceneView","AnimationWindow","AnimatorControllerTool","LightingWindow"
  };
  static double next;
  static UiToolkitStyling(){
   Store.Changed+=Refresh;AssemblyReloadEvents.beforeAssemblyReload+=Restore;
   EditorApplication.quitting+=Restore;EditorApplication.update+=Tick;
  }
  static void Refresh(){Restore();next=0;}
  static void Tick(){
   if(!Store.Data.enabled||!Store.Data.uiToolkitSkin)return;
   if(EditorApplication.timeSinceStartup<next)return;next=EditorApplication.timeSinceStartup+2.0;
   try{
    var gone=new List<VisualElement>();
    foreach(var item in Saved)if(item.Key.panel==null){item.Value.Restore();gone.Add(item.Key);}
    foreach(var e in gone)Saved.Remove(e);
    var theme=Store.Data.theme;
    foreach(var window in Resources.FindObjectsOfTypeAll<EditorWindow>()){
     if(!window||!Windows.Contains(window.GetType().Name))continue;
     var root=window.rootVisualElement;if(root==null||root.panel==null)continue;
     Apply(root,theme.Background,theme.Text,theme.Accent);
     if(Store.Data.lowMemory)continue;
     // Only toolbar controls and toolbar containers, not an entire arbitrary visual tree.
     foreach(var toolbar in root.Query<Toolbar>().ToList()){
      Apply(toolbar,theme.Panel,theme.Text,theme.Accent);
      foreach(var button in toolbar.Query<Button>().ToList())Apply(button,theme.Panel,theme.Text,theme.Accent);
      foreach(var menu in toolbar.Query<ToolbarMenu>().ToList())Apply(menu,theme.Panel,theme.Text,theme.Accent);
     }
     foreach(var button in root.Query<ToolbarButton>().ToList())Apply(button,theme.Panel,theme.Text,theme.Accent);
    }
   }catch(Exception error){
    Restore();Store.Data.uiToolkitSkin=false;
    Debug.LogWarning("Nevermore UI Toolkit styling stopped: "+error.Message);
   }
  }
  static void Apply(VisualElement e,Color background,Color color,Color border){
   if(!Saved.ContainsKey(e))Saved[e]=new Snapshot(e);
   e.style.backgroundColor=background;e.style.color=color;e.style.borderBottomColor=border;
  }
  static void Restore(){
   foreach(var item in Saved.Values){try{item.Restore();}catch{}}
   Saved.Clear();
  }
 }
}

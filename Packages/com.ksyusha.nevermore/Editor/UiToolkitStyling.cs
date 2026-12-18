using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
namespace Nevermore {
 [InitializeOnLoad] internal static class UiToolkitStyling {
  sealed class Saved {
   internal VisualElement root; internal StyleBackground image; internal StyleColor color,tint; internal StyleEnum<ScaleMode> scale;
   internal Saved(VisualElement e){root=e;image=e.style.backgroundImage;color=e.style.backgroundColor;tint=e.style.unityBackgroundImageTintColor;scale=e.style.unityBackgroundScaleMode;}
   internal void Restore(){root.style.backgroundImage=image;root.style.backgroundColor=color;root.style.unityBackgroundImageTintColor=tint;root.style.unityBackgroundScaleMode=scale;}
  }
  static readonly Dictionary<EditorWindow,Saved> windows=new Dictionary<EditorWindow,Saved>();
  static double next;
  internal static bool Compatible=>Application.unityVersion.StartsWith("2022.3.",StringComparison.Ordinal);
  internal static string Status{get;private set;}="Native background texture adapter; no overlays or draw handler replacement.";
  static UiToolkitStyling(){Store.Changed+=Restore;AssemblyReloadEvents.beforeAssemblyReload+=Restore;EditorApplication.quitting+=Restore;EditorApplication.update+=Tick;}
  internal static string Details()=>Status+"\nNative root backgrounds attached: "+windows.Count+"\nOpaque IMGUI panels may hide the wallpaper; no foreground fallback.";
  static void Tick(){
   if(!Compatible||!Store.Data.enabled||!Store.Data.workspaceStyling||BuildPipeline.isBuildingPlayer||(Store.Data.pausePlay&&EditorApplication.isPlayingOrWillChangePlaymode)){if(windows.Count>0)Restore();return;}
   double now=EditorApplication.timeSinceStartup;if(now<next)return;next=now+1.0/Mathf.Clamp(Store.Data.animationFPS,1,15);
   var alive=new HashSet<EditorWindow>();
   foreach(var w in Resources.FindObjectsOfTypeAll<EditorWindow>()){
    if(!w)continue;var kind=Workspace.WindowKind(w.GetType());if(kind==null||kind=="Scene"||kind=="Game Controls")continue;
    var p=Workspace.For(kind);var root=w.rootVisualElement;if(p==null||!p.enabled||root==null||root.panel==null)continue;
    alive.Add(w);
    try{
     if(!windows.TryGetValue(w,out var saved)||saved.root!=root){if(saved!=null)saved.Restore();windows[w]=saved=new Saved(root);}
     bool animate=!Store.Data.lowMemory&&!Store.Data.reducedMotion&&(!Store.Data.pauseInactive||EditorWindow.focusedWindow==w||EditorWindow.mouseOverWindow==w);
     var frame=MediaAssets.Frame(p,now,animate);
     root.style.backgroundColor=Theme.Read(p.background,Color.black);
     root.style.backgroundImage=frame?new StyleBackground(frame):saved.image;
     root.style.unityBackgroundImageTintColor=frame?new StyleColor(new Color(1,1,1,Mathf.Clamp01(p.wallOpacity))):saved.tint;
     root.style.unityBackgroundScaleMode=p.fit=="Fit"?ScaleMode.ScaleToFit:p.fit=="Stretch"?ScaleMode.StretchToFill:ScaleMode.ScaleAndCrop;
    }catch(Exception e){Status="Native background error: "+e.Message;if(windows.TryGetValue(w,out var saved)){saved.Restore();windows.Remove(w);}}
   }
   var dead=new List<EditorWindow>();foreach(var pair in windows)if(!alive.Contains(pair.Key)){pair.Value.Restore();dead.Add(pair.Key);}foreach(var w in dead)windows.Remove(w);
  }
  internal static void Restore(){foreach(var saved in windows.Values)saved.Restore();windows.Clear();ScopedIMGUI.Clear();next=0;UnityEditorInternal.InternalEditorUtility.RepaintAllViews();}
 }
}

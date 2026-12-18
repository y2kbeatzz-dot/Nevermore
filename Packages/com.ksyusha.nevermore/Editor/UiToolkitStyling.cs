using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;
namespace Nevermore {
 [InitializeOnLoad] internal static class UiToolkitStyling {
  static GUIStyle style;
  static Texture2D original, applied;
  static Texture2D[] scaled;
  static double next;
  internal static bool Compatible=>Application.unityVersion.StartsWith("2022.3.",StringComparison.Ordinal);
  internal static string Status{get;private set;}="Project asset grid native background adapter. Hierarchy and other panels unchanged.";
  static UiToolkitStyling(){Store.Changed+=Restore;AssemblyReloadEvents.beforeAssemblyReload+=Restore;EditorApplication.quitting+=Restore;EditorApplication.update+=Tick;}
  internal static string Details()=>Status+"\nNo root backgrounds, foreground overlays or IMGUI callback replacements.";
  static void Tick(){
   if(!Compatible||!Store.Data.enabled||!Store.Data.workspaceStyling||BuildPipeline.isBuildingPlayer||(Store.Data.pausePlay&&EditorApplication.isPlayingOrWillChangePlaymode)){if(style!=null)Restore();return;}
   double now=EditorApplication.timeSinceStartup;if(now<next)return;next=now+1.0/Mathf.Clamp(Store.Data.animationFPS,1,15);
   var p=Workspace.For("Project");if(p==null||!p.enabled){if(style!=null)Restore();return;}
   try{
    if(style==null){
     var type=typeof(EditorWindow).Assembly.GetType("UnityEditor.ObjectListArea");
     var nested=type?.GetNestedType("Styles",BindingFlags.Public|BindingFlags.NonPublic);
     var candidate=nested?.GetField("iconAreaBg",BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic)?.GetValue(null) as GUIStyle;
     if(candidate==null||candidate.name!="ProjectBrowserIconAreaBg"){Status="Native asset grid style unavailable; unchanged.";return;}
     original=candidate.normal.background;scaled=candidate.normal.scaledBackgrounds;style=candidate;
    }
    bool animate=!Store.Data.lowMemory&&!Store.Data.reducedMotion;
    var frame=MediaAssets.Frame(p,now,animate);
    var color=Theme.Read(p.background,Color.black);
    var target=RenderTexture.GetTemporary(512,512,0,RenderTextureFormat.ARGB32);
    var previous=RenderTexture.active;
    try{
     RenderTexture.active=target;GL.Clear(true,true,color);
     if(frame){
      GL.PushMatrix();try{GL.LoadPixelMatrix(0,512,512,0);var tint=new Color(1,1,1,Mathf.Clamp01(p.wallOpacity));Graphics.DrawTexture(new Rect(0,0,512,512),frame,new Rect(0,0,1,1),0,0,0,0,tint);}finally{GL.PopMatrix();}
     }
     if(!applied)applied=new Texture2D(512,512,TextureFormat.RGBA32,false){hideFlags=HideFlags.HideAndDontSave};
     applied.ReadPixels(new Rect(0,0,512,512),0,0);applied.Apply(false,false);
    }finally{RenderTexture.active=previous;RenderTexture.ReleaseTemporary(target);}
    style.normal.background=applied;style.normal.scaledBackgrounds=Array.Empty<Texture2D>();
    EditorApplication.RepaintProjectWindow();
   }catch(Exception e){Restore();Status="Native grid background unavailable: "+e.Message;next=now+10;}
  }
  internal static void Restore(){if(style!=null){style.normal.background=original;style.normal.scaledBackgrounds=scaled;style=null;}if(applied)UnityEngine.Object.DestroyImmediate(applied);applied=null;next=0;EditorApplication.RepaintProjectWindow();}
 }
}

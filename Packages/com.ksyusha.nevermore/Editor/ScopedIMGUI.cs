using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;
namespace Nevermore {
 // Unity 2022.3 only: temporary per-window style changes in the actual IMGUI render callback.
 // Always restores styles even if the built-in window throws or calls ExitGUI.
 internal static class ScopedIMGUI {
  sealed class Saved {
   readonly GUIStyleState s;readonly Color text;readonly Texture2D background;readonly Texture2D[] scaled;
   internal Saved(GUIStyleState state){s=state;text=state.textColor;background=state.background;scaled=state.scaledBackgrounds;}
   internal void Restore(){s.textColor=text;s.background=background;s.scaledBackgrounds=scaled;}
  }
  static readonly Dictionary<string,Texture2D> Textures=new Dictionary<string,Texture2D>();
  static readonly Dictionary<GUIStyle,string> Shared=new Dictionary<GUIStyle,string>();
  static bool collected;static int nesting;
  static readonly string[] NativeBackgrounds={"hostview","inspectorbig","inspector big","inspectorbackground","inspector background","ol box","cn box","pr background","projectbrowser background","project browser background","treeview background","console background","animation background","scrollview background"};
  static Color Read(string s,Color fallback)=>Theme.Read(s,fallback);
  static Texture2D Solid(Color c){string key=ColorUtility.ToHtmlStringRGBA(c);if(Textures.TryGetValue(key,out var t)&&t)return t;t=new Texture2D(1,1,TextureFormat.RGBA32,false){hideFlags=HideFlags.HideAndDontSave};t.SetPixel(0,0,c);t.Apply(false,true);Textures[key]=t;return t;}
  internal static void Clear(){foreach(var texture in Textures.Values)if(texture)UnityEngine.Object.DestroyImmediate(texture);Textures.Clear();Shared.Clear();collected=false;}
  static void Add(GUIStyle style,string name){if(style!=null&&!Shared.ContainsKey(style))Shared.Add(style,name.ToLowerInvariant());}
  static void Collect(){
   if(collected)return;collected=true;
   foreach(var property in typeof(EditorStyles).GetProperties(BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static)){
    if(property.PropertyType!=typeof(GUIStyle)||property.GetIndexParameters().Length!=0)continue;
    try{Add(property.GetValue(null,null) as GUIStyle,property.Name);}catch{}
   }
   foreach(var skinType in new[]{EditorSkin.Inspector,EditorSkin.Scene}){
    try{var skin=EditorGUIUtility.GetBuiltinSkin(skinType);if(!skin)continue;Add(skin.label,"label");Add(skin.button,"button");Add(skin.box,"box");Add(skin.toggle,"toggle");Add(skin.textField,"textField");foreach(var style in skin.customStyles)Add(style,style.name);}catch{}
   }
   // Known private HostView style in Unity's 2022.3 editor source. Checked and optional.
   try{
    var host=typeof(EditorWindow).Assembly.GetType("UnityEditor.HostView");var styles=host?.GetNestedType("Styles",BindingFlags.Public|BindingFlags.NonPublic);
    var background=styles?.GetField("background",BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static)?.GetValue(null) as GUIStyle;Add(background,"hostview");
    foreach(string typeName in new[]{"UnityEditor.GameObjectTreeViewGUI","UnityEditor.AssetsTreeViewGUI","UnityEditor.ProjectBrowser","UnityEditor.ObjectListArea","UnityEditor.SceneHierarchy","UnityEditor.ConsoleWindow"}){
     var type=typeof(EditorWindow).Assembly.GetType(typeName);if(type==null)continue;foreach(var nested in type.GetNestedTypes(BindingFlags.Public|BindingFlags.NonPublic)){if(!nested.Name.Contains("Style"))continue;foreach(var field in nested.GetFields(BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic)){if(field.FieldType!=typeof(GUIStyle))continue;try{var style=field.GetValue(null) as GUIStyle;if(style!=null)Add(style,style.name+" "+field.Name);}catch{}}}
    }
   }catch{}
  }
  static bool Matches(string value,string[] names){foreach(var name in names)if(value.Contains(name))return true;return false;}
  internal static void Draw(Action original,PanelStyle p,string kind,EditorWindow window){
   if(original==null)return;
   if(nesting>0||p==null||!Store.Data.enabled||!Store.Data.workspaceStyling||!p.enabled||!UiToolkitStyling.Compatible||Event.current==null){original();return;}
   if(Event.current.type==EventType.MouseMove)PanelEffects.Pointer(window,Event.current.mousePosition);
   if(Event.current.type!=EventType.Repaint){original();return;}
   var saved=new List<Saved>(128);nesting++;
   bool safeChrome=kind=="Scene"||kind=="Game Controls";
   bool animate=!Store.Data.lowMemory&&!Store.Data.reducedMotion&&(!Store.Data.pauseInactive||EditorWindow.focusedWindow==window||EditorWindow.mouseOverWindow==window);
   try{
    // Draw the backdrop before the original window GUI, not over text or click targets.
    if(!safeChrome)try{DrawBackdrop(p,new Rect(0,0,window.position.width,window.position.height),window,animate);}catch(Exception error){Debug.LogWarning("Nevermore backdrop: "+error.Message);}
    try{
     Collect();
     foreach(var pair in Shared){
      var style=pair.Key;string name=pair.Value;bool background=!safeChrome&&Matches(name,NativeBackgrounds);
      bool tool=name.Contains("toolbar"),tab=name.Contains("tab"),button=name.Contains("button")||name.Contains("minibutton"),input=name.Contains("textfield")||name.Contains("search")||name.Contains("text field"),scroll=name.Contains("scrollbar"),header=name.Contains("header")||name.Contains("titlebar")||name.Contains("titletext");
      bool label=name.Contains("label")||name.Contains("foldout")||name.Contains("toggle")||name.Contains("text");
      if(!background&&!tool&&!tab&&!button&&!input&&!scroll&&!header&&!label)continue;
      PanelStyle colors=tool?Workspace.For("Toolbar"):p;Color fallback=Read(colors.background,Color.black),text=Read(colors.text,Color.white);
      var fill=background?Solid(Color.clear):tool||header?Solid(Read(colors.header,fallback)):button?Solid(Read(colors.button,fallback)):input?Solid(Read(colors.search,fallback)):scroll?Solid(Read(colors.scrollbar,fallback)):tab?Solid(Read(colors.inactiveTab,fallback)):null;
      var hover=background?fill:fill?Solid(Read(colors.hover,fallback)):null;var active=background?fill:fill?Solid(Read(tab?colors.activeTab:colors.selection,fallback)):null;
      Patch(saved,style.normal,text,fill);Patch(saved,style.hover,text,hover);Patch(saved,style.active,text,active);Patch(saved,style.focused,text,active);Patch(saved,style.onNormal,text,active);Patch(saved,style.onHover,text,hover);Patch(saved,style.onActive,text,active);Patch(saved,style.onFocused,text,active);
     }
    }catch(Exception error){Debug.LogWarning("Nevermore IMGUI style scope: "+error.Message);}
    original();
   }finally{for(int i=saved.Count-1;i>=0;i--)try{saved[i].Restore();}catch{}nesting--;}
  }
  static void Patch(List<Saved> list,GUIStyleState s,Color text,Texture2D background){if(s==null)return;list.Add(new Saved(s));s.textColor=text;if(background){s.background=background;s.scaledBackgrounds=Array.Empty<Texture2D>();}}
  static void DrawBackdrop(PanelStyle p,Rect bounds,EditorWindow window,bool animate){
   Color bg=Read(p.background,Color.black);EditorGUI.DrawRect(bounds,bg);
   if(p.gradientOpacity>0){Color gradient=Read(p.gradient,bg);for(int i=0;i<24;i++)EditorGUI.DrawRect(new Rect(bounds.x,bounds.y+bounds.height*i/24f,bounds.width,bounds.height/24f+1),Color.Lerp(bg,gradient,i/23f*p.gradientOpacity));}
   var wallpaper=MediaAssets.Frame(p,EditorApplication.timeSinceStartup,animate);
   if(wallpaper){float zoom=Mathf.Clamp(p.wallZoom,1,3);Rect r=new Rect(bounds.x+(1-zoom)*bounds.width*p.wallX,bounds.y+(1-zoom)*bounds.height*p.wallY,bounds.width*zoom,bounds.height*zoom);var old=GUI.color;var matrix=GUI.matrix;try{GUIUtility.RotateAroundPivot(p.rotation,bounds.center);GUI.color=new Color(1,1,1,Mathf.Clamp01(p.wallOpacity));GUI.DrawTexture(r,wallpaper,p.fit=="Fit"?ScaleMode.ScaleToFit:p.fit=="Stretch"?ScaleMode.StretchToFill:ScaleMode.ScaleAndCrop,true);}finally{GUI.color=old;GUI.matrix=matrix;}}
   if(p.effectsEnabled&&animate)PanelEffects.DrawIMGUI(bounds,p,window);
  }
 }
}

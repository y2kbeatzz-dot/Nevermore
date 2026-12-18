using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace Nevermore {
 // Native ProjectBrowser grid and list caption styles from Unity 2022.3.
 // Text and optional high-contrast caption backing are reversible, not duplicate label overlays.
 internal static class ProjectLabels {
  const BindingFlags Flags=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static|BindingFlags.Instance;
  static readonly Dictionary<GUIStyle,Saved> originals=new Dictionary<GUIStyle,Saved>();
  static Texture2D plate;
  static Color plateColor;
  static bool seen;
  internal static int Count=>originals.Count;
  internal static void BeginScan(){seen=false;}
  internal static void EndScan(){if(!seen)Restore();}
  static GUIStyle Style(string owner,string field){
   try{
    var t=typeof(EditorWindow).Assembly.GetType(owner);
    return t?.GetNestedType("Styles",Flags)?.GetField(field,Flags)?.GetValue(null) as GUIStyle;
   }catch{return null;}
  }
  static float Linear(float n)=>n<=.04045f?n/12.92f:Mathf.Pow((n+.055f)/1.055f,2.4f);
  static float Luminance(Color c)=>.2126f*Linear(c.r)+.7152f*Linear(c.g)+.0722f*Linear(c.b);
  static float Contrast(Color a,Color b){float x=Luminance(a),y=Luminance(b);return (Mathf.Max(x,y)+.05f)/(Mathf.Min(x,y)+.05f);}
  static Color Readable(Color desired,Color bg){
   desired.a=1;if(Contrast(desired,bg)>=4.5f)return desired;
   return Contrast(Color.white,bg)>=Contrast(Color.black,bg)?Color.white:Color.black;
  }
  static Texture2D Plate(Color c){
   c.a=1;
   if(plate&&plateColor==c)return plate;
   if(!plate)plate=new Texture2D(16,16,TextureFormat.RGBA32,false){name="Nevermore project caption backing",hideFlags=HideFlags.HideAndDontSave,filterMode=FilterMode.Point};
   var pixels=new Color32[256];for(int i=0;i<pixels.Length;i++)pixels[i]=c;
   plate.SetPixels32(pixels);plate.Apply(false,false);plateColor=c;return plate;
  }
  internal static void Bind(PanelStyle p){
   if(seen||p==null||p.projectLabelMode=="Unity")return;
   seen=true;
   bool auto=p.projectLabelMode!="Theme Text";
   Color bg=Theme.Read(p.background,Color.black),desired=Theme.Read(p.text,Color.white);desired.a=1;
   Color normal=auto?Readable(desired,bg):desired;
   Color selected=auto?Readable(desired,new Color(.22f,.40f,.62f)):desired;
   // Make grid names legible even when light and dark wallpaper pixels alternate.
   Texture2D backing=null;
   if(auto&&p.wallpaperEnabled){Color c=bg;if(Contrast(normal,c)<4.5f)c=Luminance(normal)>.5f?Color.black:Color.white;backing=Plate(c);}
   Tint(Style("UnityEditor.ObjectListArea","resultsGridLabel"),normal,selected,backing);
   Tint(Style("UnityEditor.ObjectListArea","resultsLabel"),normal,selected,null);
   Tint(Style("UnityEditor.ObjectListArea","groupHeaderLabel"),normal,selected,null);
   Tint(Style("UnityEditor.ObjectListArea","groupHeaderLabelCount"),normal,selected,null);
   Tint(Style("UnityEditor.ObjectListArea","groupFoldout"),normal,selected,null);
   try{
    var browser=typeof(EditorWindow).Assembly.GetType("UnityEditor.ProjectBrowser");
    var styles=browser?.GetField("s_Styles",Flags)?.GetValue(null);
    if(styles!=null)Tint(styles.GetType().GetField("selectedPathLabel",Flags)?.GetValue(styles) as GUIStyle,normal,selected,null);
   }catch{}
  }
  static GUIStyleState[] States(GUIStyle s)=>new[]{s.normal,s.hover,s.active,s.focused,s.onNormal,s.onHover,s.onActive,s.onFocused};
  static void Tint(GUIStyle style,Color normal,Color selected,Texture2D backing){
   if(style==null)return;
   if(!originals.ContainsKey(style))originals[style]=new Saved(style);
   var states=States(style);
   for(int i=0;i<states.Length;i++)states[i].textColor=i<4?normal:selected;
   if(backing){
    // Preserve Unity's selected/active background visuals.
    for(int i=0;i<2;i++){states[i].background=backing;states[i].scaledBackgrounds=Array.Empty<Texture2D>();}
   }
  }
  internal static void Restore(){
   foreach(var entry in originals.Values)entry.Restore();
   originals.Clear();seen=false;
   if(plate)UnityEngine.Object.DestroyImmediate(plate);plate=null;
  }
  sealed class Saved {
   readonly GUIStyleState[] states;
   readonly Color[] text;
   readonly Texture2D[] backgrounds;
   readonly Texture2D[][] scaled;
   internal Saved(GUIStyle s){
    states=States(s);text=new Color[states.Length];backgrounds=new Texture2D[states.Length];scaled=new Texture2D[states.Length][];
    for(int i=0;i<states.Length;i++){text[i]=states[i].textColor;backgrounds[i]=states[i].background;scaled[i]=states[i].scaledBackgrounds;}
   }
   internal void Restore(){for(int i=0;i<states.Length;i++)try{states[i].textColor=text[i];states[i].background=backgrounds[i];states[i].scaledBackgrounds=scaled[i]??Array.Empty<Texture2D>();}catch{}}
  }
 }
}
